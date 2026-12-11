// Propriétaire : Membre 2
// Trajets (ville de départ -> ville d'arrivée, distance, durée) et leurs
// arrêts intermédiaires, dans l'ordre. Réservé à l'administrateur.
//
// Règles :
//   - villes de départ et d'arrivée différentes, distance et durée > 0 ;
//   - un arrêt n'est ni la ville de départ ni celle d'arrivée, n'apparaît
//     qu'une fois, et ses distance / minutes depuis le départ augmentent
//     d'un arrêt à l'autre en restant inférieures à celles du trajet ;
//   - les villes d'un trajet déjà utilisé par un voyage ne changent plus ;
//   - un trajet utilisé n'est jamais supprimé : on le désactive.
// Les arrêts sont remplacés en bloc (suppression puis réinsertion dans une
// transaction) : l'ordre est unique par trajet (UNIQUE TrajetId, Ordre).

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

/// <summary>Un arrêt saisi dans le formulaire (l'ordre est celui de la liste).</summary>
public class ArretSaisie
{
    public int VilleId { get; set; }
    public decimal DistanceDepuisDepartKm { get; set; }
    public int MinutesDepuisDepart { get; set; }
}

public class TrajetService
{
    private readonly AppDbContext _db;

    public TrajetService(AppDbContext db)
    {
        _db = db;
    }

    // ------------------------------------------------------------------
    // Consultation
    // ------------------------------------------------------------------

    /// <summary>
    /// Trajets avec villes, arrêts (dans l'ordre) et tarifs. Recherche sur le
    /// nom d'une ville (départ, arrivée ou arrêt).
    /// </summary>
    public async Task<List<Trajet>> ListerTrajets(string? recherche = null, bool inclureInactifs = true)
    {
        IQueryable<Trajet> requete = RequeteComplete();

        if (!inclureInactifs)
            requete = requete.Where(t => t.Actif);

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string x = recherche.Trim();
            requete = requete.Where(t => t.VilleDepart.Nom.Contains(x)
                                         || t.VilleArrivee.Nom.Contains(x)
                                         || t.Arrets.Any(a => a.Ville.Nom.Contains(x)));
        }

        return await requete
            .OrderBy(t => t.VilleDepart.Nom).ThenBy(t => t.VilleArrivee.Nom).ThenBy(t => t.Id)
            .ToListAsync();
    }

    public async Task<Trajet?> ObtenirTrajet(int trajetId)
        => await RequeteComplete().FirstOrDefaultAsync(t => t.Id == trajetId);

    /// <summary>Nombre de voyages programmés sur ce trajet (tous statuts).</summary>
    public async Task<int> CompterVoyages(int trajetId)
        => await _db.Voyages.CountAsync(v => v.TrajetId == trajetId);

    private IQueryable<Trajet> RequeteComplete()
        => _db.Trajets
            .AsNoTracking()
            .AsSplitQuery()
            .Include(t => t.VilleDepart)
            .Include(t => t.VilleArrivee)
            .Include(t => t.Arrets.OrderBy(a => a.Ordre)).ThenInclude(a => a.Ville)
            .Include(t => t.Tarifs.OrderBy(ta => ta.TypeBus));

    // ------------------------------------------------------------------
    // Création et modification
    // ------------------------------------------------------------------

    public async Task<Trajet> CreerTrajet(int villeDepartId, int villeArriveeId,
        decimal distanceKm, int dureeMinutes, IReadOnlyList<ArretSaisie>? arrets, int utilisateurId)
    {
        arrets ??= Array.Empty<ArretSaisie>();
        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);

        await VerifierTrajet(villeDepartId, villeArriveeId, distanceKm, dureeMinutes, arrets);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var trajet = new Trajet
            {
                VilleDepartId = villeDepartId,
                VilleArriveeId = villeArriveeId,
                DistanceKm = distanceKm,
                DureeMinutes = dureeMinutes,
                Actif = true,
                Arrets = CreerArrets(arrets)
            };
            _db.Trajets.Add(trajet);
            await _db.SaveChangesAsync();

            await Journaliser(admin, "Création trajet", trajet.Id,
                await Decrire(villeDepartId, villeArriveeId, distanceKm, dureeMinutes, arrets.Count));

            await transaction.CommitAsync();
            return (await ObtenirTrajet(trajet.Id))!;
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    /// <summary>
    /// Modifie le trajet et remplace ses arrêts par <paramref name="arrets"/>.
    /// Les villes ne peuvent changer que si aucun voyage n'utilise le trajet.
    /// Les voyages déjà créés gardent leur heure d'arrivée prévue.
    /// </summary>
    public async Task<Trajet> ModifierTrajet(int trajetId, int villeDepartId, int villeArriveeId,
        decimal distanceKm, int dureeMinutes, IReadOnlyList<ArretSaisie>? arrets, int utilisateurId)
    {
        arrets ??= Array.Empty<ArretSaisie>();
        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            Trajet trajet = await _db.Trajets
                .Include(t => t.Arrets)
                .FirstOrDefaultAsync(t => t.Id == trajetId)
                ?? throw new InvalidOperationException("Trajet introuvable.");

            bool villesChangent = trajet.VilleDepartId != villeDepartId
                                  || trajet.VilleArriveeId != villeArriveeId;
            if (villesChangent && await _db.Voyages.AnyAsync(v => v.TrajetId == trajetId))
                throw new InvalidOperationException(
                    "Ce trajet est déjà utilisé par des voyages : ses villes de départ et " +
                    "d'arrivée ne peuvent plus changer. Créez un nouveau trajet.");

            await VerifierTrajet(villeDepartId, villeArriveeId, distanceKm, dureeMinutes, arrets);

            trajet.VilleDepartId = villeDepartId;
            trajet.VilleArriveeId = villeArriveeId;
            trajet.DistanceKm = distanceKm;
            trajet.DureeMinutes = dureeMinutes;

            // Remplacement des arrêts : d'abord supprimer (l'ordre est unique)
            _db.ArretsTrajet.RemoveRange(trajet.Arrets);
            await _db.SaveChangesAsync();
            foreach (ArretTrajet arret in CreerArrets(arrets))
                trajet.Arrets.Add(arret);
            await _db.SaveChangesAsync();

            await Journaliser(admin, "Modification trajet", trajet.Id,
                await Decrire(villeDepartId, villeArriveeId, distanceKm, dureeMinutes, arrets.Count));

            await transaction.CommitAsync();
            return (await ObtenirTrajet(trajet.Id))!;
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    /// <summary>Active ou désactive un trajet (un trajet inactif n'est plus proposé pour un nouveau voyage).</summary>
    public async Task ChangerEtat(int trajetId, bool actif, int utilisateurId)
    {
        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);
        try
        {
            Trajet trajet = await _db.Trajets.FirstOrDefaultAsync(t => t.Id == trajetId)
                ?? throw new InvalidOperationException("Trajet introuvable.");
            if (trajet.Actif == actif)
                return;

            trajet.Actif = actif;
            await Journaliser(admin, actif ? "Activation trajet" : "Désactivation trajet", trajet.Id, null);
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    /// <summary>
    /// Supprime un trajet jamais utilisé (avec ses arrêts et tarifs). Un trajet
    /// utilisé par un voyage ne peut être que désactivé.
    /// </summary>
    public async Task SupprimerTrajet(int trajetId, int utilisateurId)
    {
        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            Trajet trajet = await _db.Trajets
                .Include(t => t.Arrets)
                .Include(t => t.Tarifs)
                .Include(t => t.VilleDepart)
                .Include(t => t.VilleArrivee)
                .FirstOrDefaultAsync(t => t.Id == trajetId)
                ?? throw new InvalidOperationException("Trajet introuvable.");

            if (await _db.Voyages.AnyAsync(v => v.TrajetId == trajetId))
                throw new InvalidOperationException(
                    "Ce trajet est utilisé par des voyages : il ne peut pas être supprimé. " +
                    "Désactivez-le à la place.");

            string libelle = trajet.Libelle;
            _db.ArretsTrajet.RemoveRange(trajet.Arrets);
            _db.Tarifs.RemoveRange(trajet.Tarifs);
            _db.Trajets.Remove(trajet);
            await _db.SaveChangesAsync();

            await Journaliser(admin, "Suppression trajet", trajetId, libelle);
            await transaction.CommitAsync();
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    // ------------------------------------------------------------------
    // Règles
    // ------------------------------------------------------------------

    private async Task VerifierTrajet(int villeDepartId, int villeArriveeId,
        decimal distanceKm, int dureeMinutes, IReadOnlyList<ArretSaisie> arrets)
    {
        if (villeDepartId == villeArriveeId)
            throw new InvalidOperationException("La ville d'arrivée doit être différente de la ville de départ.");
        if (distanceKm <= 0)
            throw new InvalidOperationException("La distance doit être supérieure à 0 km.");
        if (dureeMinutes <= 0)
            throw new InvalidOperationException("La durée doit être supérieure à 0 minute.");

        var villesUtiles = arrets.Select(a => a.VilleId)
            .Append(villeDepartId).Append(villeArriveeId).Distinct().ToList();
        var villesExistantes = await _db.Villes
            .Where(v => villesUtiles.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, v => v.Nom);

        if (!villesExistantes.ContainsKey(villeDepartId))
            throw new InvalidOperationException("Ville de départ introuvable.");
        if (!villesExistantes.ContainsKey(villeArriveeId))
            throw new InvalidOperationException("Ville d'arrivée introuvable.");

        decimal distancePrecedente = 0;
        int minutesPrecedentes = 0;
        var dejaVues = new HashSet<int>();

        for (int i = 0; i < arrets.Count; i++)
        {
            ArretSaisie a = arrets[i];
            string nom = villesExistantes.TryGetValue(a.VilleId, out string? n)
                ? n
                : throw new InvalidOperationException($"Ville de l'arrêt n° {i + 1} introuvable.");
            string arret = $"Arrêt n° {i + 1} ({nom})";

            if (a.VilleId == villeDepartId || a.VilleId == villeArriveeId)
                throw new InvalidOperationException(
                    $"{arret} : la ville de départ ou d'arrivée ne peut pas être un arrêt.");
            if (!dejaVues.Add(a.VilleId))
                throw new InvalidOperationException($"{arret} : cette ville est déjà un arrêt du trajet.");
            if (a.DistanceDepuisDepartKm <= distancePrecedente || a.DistanceDepuisDepartKm >= distanceKm)
                throw new InvalidOperationException(
                    $"{arret} : la distance depuis le départ doit être comprise entre " +
                    $"{distancePrecedente:0.##} et {distanceKm:0.##} km (exclus).");
            if (a.MinutesDepuisDepart <= minutesPrecedentes || a.MinutesDepuisDepart >= dureeMinutes)
                throw new InvalidOperationException(
                    $"{arret} : le temps depuis le départ doit être compris entre " +
                    $"{minutesPrecedentes} et {dureeMinutes} minutes (exclus).");

            distancePrecedente = a.DistanceDepuisDepartKm;
            minutesPrecedentes = a.MinutesDepuisDepart;
        }
    }

    private static List<ArretTrajet> CreerArrets(IReadOnlyList<ArretSaisie> arrets)
        => arrets.Select((a, i) => new ArretTrajet
        {
            VilleId = a.VilleId,
            Ordre = i + 1,
            DistanceDepuisDepartKm = a.DistanceDepuisDepartKm,
            MinutesDepuisDepart = a.MinutesDepuisDepart
        }).ToList();

    private async Task<string> Decrire(int villeDepartId, int villeArriveeId,
        decimal distanceKm, int dureeMinutes, int nbArrets)
    {
        var noms = await _db.Villes
            .Where(v => v.Id == villeDepartId || v.Id == villeArriveeId)
            .ToDictionaryAsync(v => v.Id, v => v.Nom);
        return $"{noms[villeDepartId]} -> {noms[villeArriveeId]}, {distanceKm:0.##} km, " +
               $"{dureeMinutes / 60}h{dureeMinutes % 60:00}, {nbArrets} arrêt(s)";
    }

    private async Task Journaliser(Utilisateur admin, string action, int trajetId, string? details)
    {
        _db.JournalActivites.Add(new JournalActivite
        {
            UtilisateurId = admin.Id,
            Action = action,
            Entite = nameof(Trajet),
            EntiteId = trajetId,
            DateAction = DateTime.Now,
            Details = details
        });
        await _db.SaveChangesAsync();
    }
}
