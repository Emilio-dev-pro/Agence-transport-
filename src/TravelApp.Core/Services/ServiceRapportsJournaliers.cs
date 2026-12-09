using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Toutes les opérations d'une journée, prêtes pour le rapport PDF.
public record RapportJournalier(
    DateTime Jour,
    decimal Recettes,
    decimal Depenses,
    decimal Solde,
    int NombreReservations,
    IReadOnlyList<Billet> Billets,
    IReadOnlyList<Colis> Colis,
    IReadOnlyList<Paiement> Paiements,
    IReadOnlyList<Depense> DepensesListe);

// Fabrique le rapport journalier : ce qui est entré et sorti pendant une
// journée. Il ne demande aucun compte connecté : le rapport automatique de
// minuit peut donc l'utiliser.
public class ServiceRapportsJournaliers
{
    private readonly ContexteTravel _contexte;

    public ServiceRapportsJournaliers(ContexteTravel contexte)
    {
        _contexte = contexte;
    }

    public async Task<RapportJournalier> ConstruireAsync(DateTime jour)
    {
        var debut = jour.Date;
        var fin = debut.AddDays(1);

        var billets = await _contexte.Billets
            .AsNoTracking()
            .Include(b => b.Voyage).ThenInclude(v => v.VilleDepart)
            .Include(b => b.Voyage).ThenInclude(v => v.VilleArrivee)
            .Include(b => b.Voyage).ThenInclude(v => v.Vehicule)
            .Where(b => b.DateEmission >= debut && b.DateEmission < fin)
            .OrderBy(b => b.DateEmission)
            .ToListAsync();

        var colis = await _contexte.Colis
            .AsNoTracking()
            .Include(c => c.VilleDepart)
            .Include(c => c.VilleArrivee)
            .Where(c => c.DateEnregistrement >= debut && c.DateEnregistrement < fin)
            .OrderBy(c => c.DateEnregistrement)
            .ToListAsync();

        var paiements = await _contexte.Paiements
            .AsNoTracking()
            .Include(p => p.Reservation).ThenInclude(r => r.Client)
            .Where(p => p.DatePaiement >= debut && p.DatePaiement < fin)
            .OrderBy(p => p.DatePaiement)
            .ToListAsync();

        var depenses = await _contexte.Depenses
            .AsNoTracking()
            .Where(d => d.DateDepense >= debut && d.DateDepense < fin)
            .OrderBy(d => d.DateDepense)
            .ToListAsync();

        var reservations = await _contexte.Reservations
            .AsNoTracking()
            .CountAsync(r => r.DateReservation >= debut && r.DateReservation < fin);

        var recettes = paiements.Sum(p =>
            p.Type == Constantes.Remboursement ? -p.Montant : p.Montant);

        recettes += billets
            .Where(b => b.Statut != Constantes.BilletAnnule)
            .Sum(b => b.Prix);

        recettes += colis.Sum(c => c.Tarif);

        var totalDepenses = depenses.Sum(d => d.Montant);

        return new RapportJournalier(
            debut,
            recettes,
            totalDepenses,
            recettes - totalDepenses,
            reservations,
            billets,
            colis,
            paiements,
            depenses);
    }

    // Prépare le PDF du rapport journalier, sans l'ouvrir.
    public async Task<byte[]> PdfAsync(DateTime jour)
    {
        var rapport = await ConstruireAsync(jour);
        var nomAgence = await NomAgenceAsync();

        return DocumentsPdf.RapportJournalier(rapport, nomAgence);
    }

    private async Task<string> NomAgenceAsync()
    {
        var parametre = await _contexte.Parametres
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Cle == Constantes.ParametreNomAgence);

        return string.IsNullOrWhiteSpace(parametre?.Valeur)
            ? "Voyage Pro"
            : parametre!.Valeur;
    }
}
