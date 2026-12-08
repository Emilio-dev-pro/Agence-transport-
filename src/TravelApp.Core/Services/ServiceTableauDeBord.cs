using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Les chiffres et listes affichés sur le tableau de bord.
public class DonneesTableauDeBord
{
    public int ReservationsDuJour { get; set; }
    public decimal RecettesDuJour { get; set; }
    public int VoyagesActifs { get; set; }
    public decimal SoldesEnAttente { get; set; }
    public int BilletsDuJour { get; set; }
    public int ColisDuJour { get; set; }

    public List<Voyage> ProchainsVoyages { get; set; } = new();
    public List<Reservation> DernieresReservations { get; set; } = new();
}

// Calcule les statistiques réelles à partir de la base.
public class ServiceTableauDeBord
{
    private readonly ContexteTravel _contexte;

    public ServiceTableauDeBord(ContexteTravel contexte)
    {
        _contexte = contexte;
    }

    public async Task<DonneesTableauDeBord> ChargerAsync()
    {
        var maintenant = DateTime.Now;
        var debutJour = maintenant.Date;
        var finJour = debutJour.AddDays(1);

        var reservationsDuJour = await _contexte.Reservations
            .AsNoTracking()
            .CountAsync(r => r.DateReservation >= debutJour &&
                             r.DateReservation < finJour);

        var paiementsDuJour = await _contexte.Paiements
            .AsNoTracking()
            .Where(p => p.DatePaiement >= debutJour && p.DatePaiement < finJour)
            .ToListAsync();

        var recettesDuJour = paiementsDuJour.Sum(p =>
            p.Type == Constantes.Remboursement ? -p.Montant : p.Montant);

        var billetsDuJour = await _contexte.Billets
            .AsNoTracking()
            .Where(b => b.DateEmission >= debutJour && b.DateEmission < finJour &&
                        b.Statut != Constantes.BilletAnnule)
            .ToListAsync();

        var colisDuJour = await _contexte.Colis
            .AsNoTracking()
            .Where(c => c.DateEnregistrement >= debutJour &&
                        c.DateEnregistrement < finJour)
            .ToListAsync();

        recettesDuJour += billetsDuJour.Sum(b => b.Prix) + colisDuJour.Sum(c => c.Tarif);

        var voyagesActifs = await _contexte.Voyages
            .AsNoTracking()
            .CountAsync(v => v.Statut == Constantes.VoyagePublie &&
                             v.DateDepart >= maintenant);

        // Soldes restant à encaisser sur les réservations non annulées.
        var reservationsEnCours = await _contexte.Reservations
            .AsNoTracking()
            .Include(r => r.Paiements)
            .Where(r => r.Statut != Constantes.ReservationAnnulee)
            .ToListAsync();

        var soldesEnAttente = reservationsEnCours.Sum(r => r.Solde);

        var prochainsVoyages = await _contexte.Voyages
            .AsNoTracking()
            .Include(v => v.VilleDepart)
            .Include(v => v.VilleArrivee)
            .Where(v => v.Statut == Constantes.VoyagePublie &&
                        v.DateDepart >= maintenant)
            .OrderBy(v => v.DateDepart)
            .Take(5)
            .ToListAsync();

        var dernieresReservations = await _contexte.Reservations
            .AsNoTracking()
            .Include(r => r.Client)
            .Include(r => r.Voyage).ThenInclude(v => v.VilleDepart)
            .Include(r => r.Voyage).ThenInclude(v => v.VilleArrivee)
            .OrderByDescending(r => r.DateReservation)
            .Take(5)
            .ToListAsync();

        return new DonneesTableauDeBord
        {
            ReservationsDuJour = reservationsDuJour,
            RecettesDuJour = recettesDuJour,
            BilletsDuJour = billetsDuJour.Count,
            ColisDuJour = colisDuJour.Count,
            VoyagesActifs = voyagesActifs,
            SoldesEnAttente = soldesEnAttente,
            ProchainsVoyages = prochainsVoyages,
            DernieresReservations = dernieresReservations,
        };
    }
}
