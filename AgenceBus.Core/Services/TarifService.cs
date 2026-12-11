// Propriétaire : Membre 2
// Tarifs TTC : un prix par trajet et par type de bus (Economy, Comfort,
// Premium), UNIQUE (TrajetId, TypeBus). Modification réservée à
// l'administrateur.
//
// Le prix est COPIÉ dans le voyage à sa création (VoyageService appelle
// ObtenirPrix) : changer ou supprimer un tarif ne touche pas les voyages déjà
// créés, ni les réservations et factures existantes.

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class TarifService
{
    // Plus grand montant que DECIMAL(12,2) accepte
    private const decimal PrixMaximum = 9_999_999_999.99m;
    private const string ContrainteTarifUnique = "UQ_Tarif_TrajetType";

    private readonly AppDbContext _db;

    public TarifService(AppDbContext db)
    {
        _db = db;
    }

    // ------------------------------------------------------------------
    // Consultation
    // ------------------------------------------------------------------

    /// <summary>
    /// Prix TTC du trajet pour ce type de bus, ou null s'il n'y a pas de tarif.
    /// </summary>
    public async Task<decimal?> ObtenirPrix(int trajetId, TypeBus typeBus)
        => await _db.Tarifs
            .Where(t => t.TrajetId == trajetId && t.TypeBus == typeBus)
            .Select(t => (decimal?)t.Prix)
            .FirstOrDefaultAsync();

    /// <summary>Tarifs (avec le trajet et ses villes), d'un trajet ou de tous.</summary>
    public async Task<List<Tarif>> ListerTarifs(int? trajetId = null)
    {
        IQueryable<Tarif> requete = _db.Tarifs
            .AsNoTracking()
            .Include(t => t.Trajet).ThenInclude(tr => tr.VilleDepart)
            .Include(t => t.Trajet).ThenInclude(tr => tr.VilleArrivee);

        if (trajetId != null)
            requete = requete.Where(t => t.TrajetId == trajetId);

        return await requete
            .OrderBy(t => t.Trajet.VilleDepart.Nom)
            .ThenBy(t => t.Trajet.VilleArrivee.Nom)
            .ThenBy(t => t.TrajetId)
            .ThenBy(t => t.TypeBus)
            .ToListAsync();
    }

    /// <summary>
    /// Les trois prix d'un trajet pour le formulaire : une entrée par type de
    /// bus, null si le tarif n'existe pas.
    /// </summary>
    public async Task<Dictionary<TypeBus, decimal?>> ObtenirGrille(int trajetId)
    {
        var existants = await _db.Tarifs
            .Where(t => t.TrajetId == trajetId)
            .ToDictionaryAsync(t => t.TypeBus, t => t.Prix);

        return Enum.GetValues<TypeBus>()
            .ToDictionary(type => type,
                          type => existants.TryGetValue(type, out decimal prix) ? prix : (decimal?)null);
    }

    // ------------------------------------------------------------------
    // Modification
    // ------------------------------------------------------------------

    /// <summary>Crée ou modifie le tarif (trajet, type de bus).</summary>
    public async Task<Tarif> DefinirTarif(int trajetId, TypeBus typeBus, decimal prix, int utilisateurId)
    {
        Dictionary<TypeBus, decimal?> grille = new() { [typeBus] = prix };
        await DefinirGrille(trajetId, grille, utilisateurId);

        return await _db.Tarifs.AsNoTracking()
            .FirstAsync(t => t.TrajetId == trajetId && t.TypeBus == typeBus);
    }

    /// <summary>
    /// Enregistre plusieurs prix d'un trajet en une fois (formulaire avec un
    /// champ par type de bus). Un prix null supprime le tarif de ce type ; un
    /// type absent du dictionnaire n'est pas modifié. Tout ou rien.
    /// </summary>
    public async Task DefinirGrille(int trajetId, IReadOnlyDictionary<TypeBus, decimal?> prix, int utilisateurId)
    {
        ArgumentNullException.ThrowIfNull(prix);
        foreach (var (type, montant) in prix)
            VerifierPrix(type, montant);

        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            // Deux administrateurs sur la même grille passent l'un après l'autre
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM Trajet WHERE Id = {trajetId} FOR UPDATE");

            Trajet trajet = await _db.Trajets
                .Include(t => t.VilleDepart)
                .Include(t => t.VilleArrivee)
                .FirstOrDefaultAsync(t => t.Id == trajetId)
                ?? throw new InvalidOperationException("Trajet introuvable.");

            var existants = await _db.Tarifs
                .Where(t => t.TrajetId == trajetId)
                .ToDictionaryAsync(t => t.TypeBus);

            var changements = new List<string>();
            foreach (var (type, montant) in prix.OrderBy(p => p.Key))
            {
                existants.TryGetValue(type, out Tarif? tarif);

                if (montant == null)
                {
                    if (tarif == null)
                        continue;
                    _db.Tarifs.Remove(tarif);
                    changements.Add($"{type} : {tarif.Prix:N0} -> supprimé");
                }
                else if (tarif == null)
                {
                    _db.Tarifs.Add(new Tarif { TrajetId = trajetId, TypeBus = type, Prix = montant.Value });
                    changements.Add($"{type} : {montant.Value:N0}");
                }
                else if (tarif.Prix != montant.Value)
                {
                    changements.Add($"{type} : {tarif.Prix:N0} -> {montant.Value:N0}");
                    tarif.Prix = montant.Value;
                }
            }

            if (changements.Count == 0)
                return;

            _db.JournalActivites.Add(new JournalActivite
            {
                UtilisateurId = admin.Id,
                Action = "Modification tarifs",
                Entite = nameof(Trajet),
                EntiteId = trajetId,
                DateAction = DateTime.Now,
                Details = $"{trajet.Libelle} - {string.Join(", ", changements)}"
            });

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex) when (ControleAcces.EstDoublon(ex, ContrainteTarifUnique))
        {
            throw new InvalidOperationException(
                "Un autre administrateur vient de modifier ces tarifs. Actualisez puis recommencez.", ex);
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    /// <summary>Supprime le tarif (trajet, type de bus) s'il existe.</summary>
    public async Task SupprimerTarif(int trajetId, TypeBus typeBus, int utilisateurId)
        => await DefinirGrille(trajetId, new Dictionary<TypeBus, decimal?> { [typeBus] = null }, utilisateurId);

    private static void VerifierPrix(TypeBus type, decimal? prix)
    {
        if (!Enum.IsDefined(type))
            throw new InvalidOperationException("Type de bus inconnu.");
        if (prix == null)
            return;
        if (prix.Value <= 0)
            throw new InvalidOperationException($"Le prix {type} doit être supérieur à 0.");
        if (prix.Value > PrixMaximum)
            throw new InvalidOperationException($"Le prix {type} est trop élevé.");
        if (decimal.Round(prix.Value, 2) != prix.Value)
            throw new InvalidOperationException($"Le prix {type} a plus de deux décimales.");
    }
}
