// Propriétaire : Membre 2
// Statistiques : tableau de bord, recettes par jour / trajet / caissier,
// clôture de caisse journalière.
//
// Les recettes sont les PAIEMENTS encaissés (date du paiement). Un paiement
// reste compté même si l'administrateur annule ensuite la réservation : le
// remboursement éventuel se fait hors de l'application.

using AgenceBus.Core.Data;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class RapportService
{
    private const int NbProchainsDeparts = 5;

    private readonly AppDbContext _db;
    private readonly VoyageService _voyages;

    public RapportService(AppDbContext db)
    {
        _db = db;
        _voyages = new VoyageService(db);
    }

    // ------------------------------------------------------------------
    // Tableau de bord
    // ------------------------------------------------------------------

    public async Task<DashboardStatsDto> ObtenirTableauDeBord(DateTime? jour = null)
    {
        DateTime debutJour = (jour ?? DateTime.Today).Date;
        DateTime finJour = debutJour.AddDays(1);
        DateTime debutMois = new(debutJour.Year, debutJour.Month, 1);
        DateTime finMois = debutMois.AddMonths(1);

        var stats = new DashboardStatsDto { Jour = debutJour };

        stats.VoyagesDuJour = (await _voyages.ListerVoyages(new VoyageFilter
            {
                DepartDu = debutJour,
                DepartAu = debutJour
            }))
            .OrderBy(v => v.DateHeureDepart).ToList();
        var actifs = stats.VoyagesDuJour.Where(v => v.Statut != StatutVoyage.Annule).ToList();
        stats.TauxOccupationMoyenJour = actifs.Count == 0
            ? 0
            : Math.Round(actifs.Average(v => v.TauxOccupation), 1);
        stats.NbVoyagesEnCours = await _db.Voyages.CountAsync(v => v.Statut == StatutVoyage.EnCours);

        stats.ProchainsDeparts = (await _voyages.ListerVoyages(new VoyageFilter
            {
                Statut = StatutVoyage.Planifie,
                DepartDu = DateTime.Today,
                Limite = 500
            }))
            .Where(v => v.DateHeureDepart > DateTime.Now)
            .OrderBy(v => v.DateHeureDepart)
            .Take(NbProchainsDeparts)
            .ToList();

        stats.NbReservationsJour = await _db.Reservations
            .CountAsync(r => r.DateCreation >= debutJour && r.DateCreation < finJour);
        var enAttente = _db.Reservations.Where(r => r.Statut == StatutReservation.EnAttentePaiement);
        stats.NbReservationsEnAttente = await enAttente.CountAsync();
        stats.MontantEnAttente = await enAttente.SumAsync(r => (decimal?)r.MontantTotal) ?? 0;

        var paiementsJour = _db.Paiements.Where(p => p.DatePaiement >= debutJour && p.DatePaiement < finJour);
        stats.NbPaiementsJour = await paiementsJour.CountAsync();
        stats.RecettesJour = await paiementsJour.SumAsync(p => (decimal?)p.Montant) ?? 0;
        stats.RecettesMois = await _db.Paiements
            .Where(p => p.DatePaiement >= debutMois && p.DatePaiement < finMois)
            .SumAsync(p => (decimal?)p.Montant) ?? 0;

        List<PaiementLu> paiementsMois = await LirePaiements(debutMois, finMois, null);
        stats.RecettesMoisParTrajet = Regrouper(paiementsMois, RegroupementRecettes.Trajet);
        stats.RecettesMoisParCaissier = Regrouper(paiementsMois, RegroupementRecettes.Caissier);
        return stats;
    }

    // ------------------------------------------------------------------
    // Recettes
    // ------------------------------------------------------------------

    /// <summary>
    /// Recettes du <paramref name="du"/> au <paramref name="au"/> (jours
    /// inclus), regroupées par jour, trajet ou caissier. Par jour : un jour
    /// sans paiement apparaît avec 0.
    /// </summary>
    public async Task<List<RecetteLigneDto>> ObtenirRecettes(DateTime du, DateTime au, RegroupementRecettes regroupement)
    {
        DateTime debut = du.Date;
        DateTime finExclue = au.Date.AddDays(1);
        if (finExclue <= debut)
            throw new InvalidOperationException("La date de fin doit être après la date de début.");

        List<RecetteLigneDto> lignes = Regrouper(await LirePaiements(debut, finExclue, null), regroupement);
        if (regroupement != RegroupementRecettes.Jour)
            return lignes;

        var parJour = lignes.ToDictionary(l => l.Cle);
        var complet = new List<RecetteLigneDto>();
        for (DateTime d = debut; d < finExclue; d = d.AddDays(1))
        {
            string cle = d.ToString("yyyy-MM-dd");
            complet.Add(parJour.TryGetValue(cle, out RecetteLigneDto? l)
                ? l
                : new RecetteLigneDto { Cle = cle, Libelle = d.ToString("dd/MM/yyyy") });
        }
        return complet;
    }

    // ------------------------------------------------------------------
    // Clôture de caisse
    // ------------------------------------------------------------------

    /// <summary>Paiements encaissés par ce caissier ce jour-là, avec les totaux par mode.</summary>
    public async Task<ClotureCaisseDto> ObtenirClotureCaisse(int utilisateurId, DateTime date)
    {
        var caissier = await _db.Utilisateurs.AsNoTracking()
            .Where(u => u.Id == utilisateurId)
            .Select(u => new { u.Personnel.Prenom, u.Personnel.Nom, u.NomUtilisateur })
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("Caissier introuvable.");

        DateTime debut = date.Date;
        List<PaiementLu> paiements = await LirePaiements(debut, debut.AddDays(1), utilisateurId);

        return new ClotureCaisseDto
        {
            Date = debut,
            UtilisateurId = utilisateurId,
            Caissier = NomCaissier(caissier.Prenom, caissier.Nom, caissier.NomUtilisateur),
            Lignes = paiements.OrderBy(p => p.Date).Select(p => new ClotureLigneDto
            {
                Heure = p.Date,
                NumeroRecu = p.NumeroRecu ?? string.Empty,
                ReferenceReservation = p.Reference,
                NumeroFacture = p.NumeroFacture,
                Client = p.Client,
                Mode = p.Mode,
                ReferenceTransaction = p.ReferenceTransaction,
                Montant = p.Montant
            }).ToList()
        };
    }

    /// <summary>Clôtures de tous les caissiers qui ont encaissé ce jour-là (administrateur).</summary>
    public async Task<List<ClotureCaisseDto>> ObtenirCloturesDuJour(DateTime date)
    {
        DateTime debut = date.Date;
        List<int> caissiers = await _db.Paiements
            .Where(p => p.DatePaiement >= debut && p.DatePaiement < debut.AddDays(1))
            .Select(p => p.UtilisateurId)
            .Distinct()
            .ToListAsync();

        var clotures = new List<ClotureCaisseDto>();
        foreach (int id in caissiers)
            clotures.Add(await ObtenirClotureCaisse(id, debut));
        return clotures.OrderBy(c => c.Caissier).ToList();
    }

    // ------------------------------------------------------------------
    // Outils
    // ------------------------------------------------------------------

    private sealed record PaiementLu(
        DateTime Date, decimal Montant, ModePaiement Mode, string? ReferenceTransaction,
        string Reference, string NumeroFacture, string? NumeroRecu, string Client,
        int TrajetId, string Trajet, int CaissierId, string Caissier);

    private async Task<List<PaiementLu>> LirePaiements(DateTime debut, DateTime finExclue, int? caissierId)
    {
        var requete = _db.Paiements.AsNoTracking()
            .Where(p => p.DatePaiement >= debut && p.DatePaiement < finExclue);
        if (caissierId != null)
            requete = requete.Where(p => p.UtilisateurId == caissierId);

        var lignes = await requete
            .Select(p => new
            {
                p.DatePaiement,
                p.Montant,
                p.Mode,
                p.ReferenceTransaction,
                p.Reservation.Reference,
                NumeroFacture = p.Facture.Numero,
                NumeroRecu = p.Recu != null ? p.Recu.Numero : null,
                Client = p.Reservation.Client.NomComplet,
                p.Reservation.Voyage.TrajetId,
                Depart = p.Reservation.Voyage.Trajet.VilleDepart.Nom,
                Arrivee = p.Reservation.Voyage.Trajet.VilleArrivee.Nom,
                p.UtilisateurId,
                p.Utilisateur.Personnel.Prenom,
                p.Utilisateur.Personnel.Nom,
                p.Utilisateur.NomUtilisateur
            })
            .ToListAsync();

        return lignes.Select(l => new PaiementLu(
            l.DatePaiement, l.Montant, l.Mode, l.ReferenceTransaction, l.Reference,
            l.NumeroFacture, l.NumeroRecu, l.Client, l.TrajetId, $"{l.Depart} -> {l.Arrivee}",
            l.UtilisateurId, NomCaissier(l.Prenom, l.Nom, l.NomUtilisateur))).ToList();
    }

    private static List<RecetteLigneDto> Regrouper(List<PaiementLu> paiements, RegroupementRecettes regroupement)
    {
        IEnumerable<IGrouping<(string Cle, string Libelle), PaiementLu>> groupes = regroupement switch
        {
            RegroupementRecettes.Jour => paiements.GroupBy(p => (p.Date.ToString("yyyy-MM-dd"), p.Date.ToString("dd/MM/yyyy"))),
            RegroupementRecettes.Trajet => paiements.GroupBy(p => (p.TrajetId.ToString(), p.Trajet)),
            RegroupementRecettes.Caissier => paiements.GroupBy(p => (p.CaissierId.ToString(), p.Caissier)),
            _ => throw new ArgumentOutOfRangeException(nameof(regroupement))
        };

        var lignes = groupes.Select(g => new RecetteLigneDto
        {
            Cle = g.Key.Cle,
            Libelle = g.Key.Libelle,
            NbPaiements = g.Count(),
            TotalEspeces = g.Where(p => p.Mode == ModePaiement.Especes).Sum(p => p.Montant),
            TotalMobileMoney = g.Where(p => p.Mode == ModePaiement.MobileMoney).Sum(p => p.Montant),
            Total = g.Sum(p => p.Montant)
        });

        return regroupement == RegroupementRecettes.Jour
            ? lignes.OrderBy(l => l.Cle).ToList()
            : lignes.OrderByDescending(l => l.Total).ThenBy(l => l.Libelle).ToList();
    }

    private static string NomCaissier(string prenom, string nom, string nomUtilisateur)
    {
        string complet = $"{prenom} {nom}".Trim();
        return complet.Length > 0 ? complet : nomUtilisateur;
    }
}
