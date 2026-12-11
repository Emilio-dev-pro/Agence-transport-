// Propriétaire : Membre 2
// Voyages : un trajet, une date/heure de départ, un bus, un chauffeur.
//
// Règles (README, section 6 "VOYAGES") :
//   - arrivée prévue = départ + durée du trajet ; prix unitaire COPIÉ depuis
//     le tarif (trajet + type du bus) à la création ;
//   - un bus ne peut pas être sur deux voyages qui se chevauchent, avec une
//     marge entre deux voyages (paramètre, 2 h par défaut) ; même règle pour
//     un chauffeur ;
//   - bus "EnMaintenance" ou inactif interdit ; chauffeur "Indisponible",
//     inactif ou dont le permis expire avant ou le jour du voyage interdit ;
//   - changer de bus après des réservations : seulement vers un bus du même
//     type dont la capacité contient tous les sièges déjà vendus ;
//   - statuts : Planifie -> EnCours (Départ) -> Termine (Arrivée), ou Annule ;
//   - annuler un voyage annule toutes ses réservations (sièges libérés,
//     factures annulées ; remboursement géré hors de l'application).
// Les lignes du bus et du chauffeur sont verrouillées pendant l'enregistrement :
// deux administrateurs ne peuvent pas créer en même temps deux voyages en
// conflit.

using AgenceBus.Core.Data;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class VoyageService
{
    private readonly AppDbContext _db;
    private readonly TarifService _tarifs;

    public VoyageService(AppDbContext db)
    {
        _db = db;
        _tarifs = new TarifService(db);
    }

    // ------------------------------------------------------------------
    // Consultation
    // ------------------------------------------------------------------

    public async Task<List<VoyageListItemDto>> ListerVoyages(VoyageFilter? filtre = null)
    {
        filtre ??= new VoyageFilter();
        IQueryable<Voyage> requete = _db.Voyages.AsNoTracking();

        if (filtre.DepartDu != null)
        {
            DateTime debut = filtre.DepartDu.Value.Date;
            requete = requete.Where(v => v.DateHeureDepart >= debut);
        }
        if (filtre.DepartAu != null)
        {
            DateTime finExclue = filtre.DepartAu.Value.Date.AddDays(1);
            requete = requete.Where(v => v.DateHeureDepart < finExclue);
        }
        if (filtre.TrajetId != null)
            requete = requete.Where(v => v.TrajetId == filtre.TrajetId);
        if (filtre.VilleDepartId != null)
            requete = requete.Where(v => v.Trajet.VilleDepartId == filtre.VilleDepartId);
        if (filtre.VilleArriveeId != null)
            requete = requete.Where(v => v.Trajet.VilleArriveeId == filtre.VilleArriveeId);
        if (filtre.Statut != null)
            requete = requete.Where(v => v.Statut == filtre.Statut);
        if (filtre.TypeBus != null)
            requete = requete.Where(v => v.Bus.Type == filtre.TypeBus);
        if (filtre.BusId != null)
            requete = requete.Where(v => v.BusId == filtre.BusId);
        if (filtre.ChauffeurId != null)
            requete = requete.Where(v => v.ChauffeurId == filtre.ChauffeurId);
        if (!string.IsNullOrWhiteSpace(filtre.Recherche))
        {
            string x = filtre.Recherche.Trim();
            requete = requete.Where(v => v.Trajet.VilleDepart.Nom.Contains(x)
                                         || v.Trajet.VilleArrivee.Nom.Contains(x)
                                         || v.Bus.Immatriculation.Contains(x)
                                         || v.Chauffeur.Personnel.Nom.Contains(x)
                                         || v.Chauffeur.Personnel.Prenom.Contains(x));
        }
        if (filtre.SeulementReservables)
        {
            DateTime maintenant = DateTime.Now;
            requete = requete.Where(v => v.Statut == StatutVoyage.Planifie
                                         && v.DateHeureDepart > maintenant
                                         && v.Passagers.Count(p => p.SiegeOccupe != null) < v.Bus.Capacite);
        }

        // Les réservables : du plus proche au plus lointain ; sinon le plus récent d'abord
        requete = filtre.SeulementReservables
            ? requete.OrderBy(v => v.DateHeureDepart).ThenBy(v => v.Id)
            : requete.OrderByDescending(v => v.DateHeureDepart).ThenByDescending(v => v.Id);

        return await requete
            .Take(filtre.Limite > 0 ? filtre.Limite : 500)
            .Select(v => new VoyageListItemDto
            {
                Id = v.Id,
                TrajetId = v.TrajetId,
                Trajet = v.Trajet.VilleDepart.Nom + " -> " + v.Trajet.VilleArrivee.Nom,
                VilleDepart = v.Trajet.VilleDepart.Nom,
                VilleArrivee = v.Trajet.VilleArrivee.Nom,
                DateHeureDepart = v.DateHeureDepart,
                DateHeureArriveePrevue = v.DateHeureArriveePrevue,
                BusId = v.BusId,
                BusImmatriculation = v.Bus.Immatriculation,
                TypeBus = v.Bus.Type,
                Capacite = v.Bus.Capacite,
                ChauffeurId = v.ChauffeurId,
                ChauffeurNom = v.Chauffeur.Personnel.Prenom + " " + v.Chauffeur.Personnel.Nom,
                PrixUnitaire = v.PrixUnitaire,
                Statut = v.Statut,
                PlacesOccupees = v.Passagers.Count(p => p.SiegeOccupe != null)
            })
            .ToListAsync();
    }

    /// <summary>Voyage complet (trajet, arrêts, bus, chauffeur), ou null. Lecture seule.</summary>
    public async Task<Voyage?> ObtenirVoyage(int voyageId)
        => await _db.Voyages
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.Trajet).ThenInclude(t => t.VilleDepart)
            .Include(v => v.Trajet).ThenInclude(t => t.VilleArrivee)
            .Include(v => v.Trajet).ThenInclude(t => t.Arrets.OrderBy(a => a.Ordre)).ThenInclude(a => a.Ville)
            .Include(v => v.Bus)
            .Include(v => v.Chauffeur).ThenInclude(c => c.Personnel)
            .FirstOrDefaultAsync(v => v.Id == voyageId);

    /// <summary>Heure d'arrivée prévue : départ + durée du trajet.</summary>
    public async Task<DateTime> CalculerArrivee(int trajetId, DateTime depart)
    {
        int? duree = await _db.Trajets.Where(t => t.Id == trajetId)
            .Select(t => (int?)t.DureeMinutes).FirstOrDefaultAsync();
        return depart.AddMinutes(duree ?? throw new InvalidOperationException("Trajet introuvable."));
    }

    /// <summary>
    /// Bus utilisables entre ces deux dates : actifs, pas en maintenance, sans
    /// voyage qui chevauche (marge comprise). <paramref name="voyageIgnoreId"/> :
    /// le voyage en cours de modification.
    /// </summary>
    public async Task<List<Bus>> BusDisponibles(DateTime dateDepart, DateTime dateArrivee, int? voyageIgnoreId = null)
    {
        (DateTime debut, DateTime fin) = await FenetreAvecMarge(dateDepart, dateArrivee);
        return await _db.Bus
            .AsNoTracking()
            .Where(b => b.Actif && b.Statut == StatutBus.Disponible)
            .Where(b => !b.Voyages.Any(v => v.Id != voyageIgnoreId
                                            && v.Statut != StatutVoyage.Annule
                                            && v.DateHeureDepart < fin
                                            && v.DateHeureArriveePrevue > debut))
            .OrderBy(b => b.Type).ThenBy(b => b.Immatriculation)
            .ToListAsync();
    }

    /// <summary>
    /// Chauffeurs utilisables entre ces deux dates : actifs, permis valide après
    /// le jour d'arrivée, sans voyage qui chevauche (marge comprise).
    /// </summary>
    public async Task<List<Chauffeur>> ChauffeursDisponibles(DateTime dateDepart, DateTime dateArrivee, int? voyageIgnoreId = null)
    {
        (DateTime debut, DateTime fin) = await FenetreAvecMarge(dateDepart, dateArrivee);
        DateTime permisApres = dateArrivee.Date;
        return await _db.Chauffeurs
            .AsNoTracking()
            .Include(c => c.Personnel)
            .Where(c => c.Statut == StatutChauffeur.Actif && c.Personnel.Actif
                        && c.DateExpirationPermis > permisApres)
            .Where(c => !c.Voyages.Any(v => v.Id != voyageIgnoreId
                                            && v.Statut != StatutVoyage.Annule
                                            && v.DateHeureDepart < fin
                                            && v.DateHeureArriveePrevue > debut))
            .OrderBy(c => c.Personnel.Nom).ThenBy(c => c.Personnel.Prenom)
            .ToListAsync();
    }

    // ------------------------------------------------------------------
    // Création et modification
    // ------------------------------------------------------------------

    public async Task<Voyage> CreerVoyage(VoyageSaisie saisie, int utilisateurId)
    {
        ArgumentNullException.ThrowIfNull(saisie);
        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            await VerrouillerBusEtChauffeur(saisie.BusId, saisie.ChauffeurId);

            Trajet trajet = await ChargerTrajet(saisie.TrajetId, exigerActif: true);
            if (saisie.DateHeureDepart <= DateTime.Now)
                throw new InvalidOperationException("La date de départ doit être dans le futur.");

            DateTime arrivee = saisie.DateHeureDepart.AddMinutes(trajet.DureeMinutes);
            Bus bus = await VerifierBus(saisie.BusId, saisie.DateHeureDepart, arrivee, null);
            Chauffeur chauffeur = await VerifierChauffeur(saisie.ChauffeurId, saisie.DateHeureDepart, arrivee, null);
            decimal prix = await PrixDuTarif(trajet, bus.Type);

            var voyage = new Voyage
            {
                TrajetId = trajet.Id,
                BusId = bus.Id,
                ChauffeurId = chauffeur.Id,
                DateHeureDepart = saisie.DateHeureDepart,
                DateHeureArriveePrevue = arrivee,
                PrixUnitaire = prix,
                Statut = StatutVoyage.Planifie
            };
            _db.Voyages.Add(voyage);
            await _db.SaveChangesAsync();

            Journaliser(admin, "Création voyage", voyage.Id,
                $"{trajet.Libelle} le {voyage.DateHeureDepart:dd/MM/yyyy HH:mm} - bus {bus.Immatriculation} " +
                $"({bus.Type}, {bus.Capacite} places) - chauffeur {chauffeur.Personnel.NomComplet} - " +
                $"{prix:N0} par place");
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (await ObtenirVoyage(voyage.Id))!;
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    /// <summary>
    /// Modifie un voyage planifié. Avec des réservations actives, le trajet,
    /// le départ et le type de bus ne changent plus ; un nouveau bus doit avoir
    /// tous les sièges déjà vendus.
    /// </summary>
    public async Task<Voyage> ModifierVoyage(int voyageId, VoyageSaisie saisie, int utilisateurId)
    {
        ArgumentNullException.ThrowIfNull(saisie);
        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            // Bloque aussi les ventes sur ce voyage pendant la modification
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM Voyage WHERE Id = {voyageId} FOR UPDATE");
            await VerrouillerBusEtChauffeur(saisie.BusId, saisie.ChauffeurId);

            Voyage voyage = await _db.Voyages
                .Include(v => v.Bus)
                .FirstOrDefaultAsync(v => v.Id == voyageId)
                ?? throw new InvalidOperationException("Voyage introuvable.");
            if (voyage.Statut != StatutVoyage.Planifie)
                throw new InvalidOperationException(
                    $"Seul un voyage planifié peut être modifié (statut : {voyage.Statut}).");

            List<int> siegesVendus = await _db.Passagers
                .Where(p => p.VoyageId == voyageId && p.SiegeOccupe != null)
                .Select(p => p.SiegeOccupe!.Value)
                .ToListAsync();
            bool aDesReservations = siegesVendus.Count > 0;

            if (aDesReservations && saisie.TrajetId != voyage.TrajetId)
                throw new InvalidOperationException(
                    "Des places sont déjà vendues : le trajet ne peut plus changer. " +
                    "Annulez le voyage et créez-en un autre.");
            if (aDesReservations && saisie.DateHeureDepart != voyage.DateHeureDepart)
                throw new InvalidOperationException(
                    "Des places sont déjà vendues : l'heure de départ ne peut plus changer " +
                    "(les clients ont une facture et un délai de paiement).");
            if (saisie.DateHeureDepart != voyage.DateHeureDepart && saisie.DateHeureDepart <= DateTime.Now)
                throw new InvalidOperationException("La date de départ doit être dans le futur.");

            Trajet trajet = await ChargerTrajet(saisie.TrajetId,
                exigerActif: saisie.TrajetId != voyage.TrajetId);
            DateTime arrivee = saisie.DateHeureDepart.AddMinutes(trajet.DureeMinutes);
            if (aDesReservations)
                arrivee = voyage.DateHeureArriveePrevue; // trajet et départ inchangés

            Bus bus = await VerifierBus(saisie.BusId, saisie.DateHeureDepart, arrivee, voyageId);
            if (aDesReservations && bus.Id != voyage.BusId)
            {
                if (bus.Type != voyage.Bus.Type)
                    throw new InvalidOperationException(
                        $"Des places sont déjà vendues au prix {voyage.Bus.Type} : le nouveau bus " +
                        $"doit aussi être {voyage.Bus.Type}.");
                int plusGrandSiege = siegesVendus.Max();
                if (bus.Capacite < plusGrandSiege)
                    throw new InvalidOperationException(
                        $"Le bus {bus.Immatriculation} n'a que {bus.Capacite} places alors que le " +
                        $"siège {plusGrandSiege} est déjà vendu.");
            }
            Chauffeur chauffeur = await VerifierChauffeur(saisie.ChauffeurId, saisie.DateHeureDepart, arrivee, voyageId);

            // Sans réservation, le prix suit le tarif du trajet et du type de bus
            if (!aDesReservations)
                voyage.PrixUnitaire = await PrixDuTarif(trajet, bus.Type);

            var changements = new List<string>();
            if (voyage.TrajetId != trajet.Id) changements.Add($"trajet {trajet.Libelle}");
            if (voyage.DateHeureDepart != saisie.DateHeureDepart) changements.Add($"départ {saisie.DateHeureDepart:dd/MM/yyyy HH:mm}");
            if (voyage.BusId != bus.Id) changements.Add($"bus {bus.Immatriculation}");
            if (voyage.ChauffeurId != chauffeur.Id) changements.Add($"chauffeur {chauffeur.Personnel.NomComplet}");

            voyage.TrajetId = trajet.Id;
            voyage.DateHeureDepart = saisie.DateHeureDepart;
            voyage.DateHeureArriveePrevue = arrivee;
            voyage.BusId = bus.Id;
            voyage.Bus = bus;
            voyage.ChauffeurId = chauffeur.Id;

            if (changements.Count > 0)
                Journaliser(admin, "Modification voyage", voyage.Id, string.Join(", ", changements));
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (await ObtenirVoyage(voyage.Id))!;
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    // ------------------------------------------------------------------
    // Statuts : Départ, Arrivée, Annulation
    // ------------------------------------------------------------------

    /// <summary>
    /// Bouton Départ (Planifie -> EnCours) ou Arrivée (EnCours -> Termine).
    /// Pour annuler, utiliser AnnulerVoyage. Au départ, les réservations encore
    /// non payées expirent (sièges libérés, factures annulées).
    /// </summary>
    public async Task ChangerStatut(int voyageId, StatutVoyage nouveauStatut, int utilisateurId)
    {
        if (nouveauStatut == StatutVoyage.Annule)
        {
            await AnnulerVoyage(voyageId, utilisateurId);
            return;
        }

        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM Voyage WHERE Id = {voyageId} FOR UPDATE");
            Voyage voyage = await _db.Voyages
                .Include(v => v.Bus)
                .Include(v => v.Chauffeur).ThenInclude(c => c.Personnel)
                .FirstOrDefaultAsync(v => v.Id == voyageId)
                ?? throw new InvalidOperationException("Voyage introuvable.");

            StatutVoyage attendu = nouveauStatut switch
            {
                StatutVoyage.EnCours => StatutVoyage.Planifie,
                StatutVoyage.Termine => StatutVoyage.EnCours,
                _ => throw new InvalidOperationException("Changement de statut impossible.")
            };
            if (voyage.Statut != attendu)
                throw new InvalidOperationException(nouveauStatut == StatutVoyage.EnCours
                    ? $"Seul un voyage planifié peut partir (statut : {voyage.Statut})."
                    : $"Seul un voyage en cours peut arriver (statut : {voyage.Statut}).");

            string details = string.Empty;
            if (nouveauStatut == StatutVoyage.EnCours)
            {
                if (await _db.Voyages.AnyAsync(v => v.Id != voyageId && v.Statut == StatutVoyage.EnCours
                                                    && v.BusId == voyage.BusId))
                    throw new InvalidOperationException(
                        $"Le bus {voyage.Bus.Immatriculation} est encore sur un autre voyage en cours. " +
                        "Enregistrez d'abord son arrivée.");
                if (await _db.Voyages.AnyAsync(v => v.Id != voyageId && v.Statut == StatutVoyage.EnCours
                                                    && v.ChauffeurId == voyage.ChauffeurId))
                    throw new InvalidOperationException(
                        $"Le chauffeur {voyage.Chauffeur.Personnel.NomComplet} est encore sur un autre " +
                        "voyage en cours. Enregistrez d'abord son arrivée.");

                int expirees = await LibererReservations(voyageId,
                    new[] { StatutReservation.EnAttentePaiement }, StatutReservation.Expiree,
                    admin, "Expiration réservation", "non payée au départ du voyage");
                details = expirees == 0 ? "" : $"{expirees} réservation(s) non payée(s) expirée(s)";
            }

            voyage.Statut = nouveauStatut;
            Journaliser(admin, nouveauStatut == StatutVoyage.EnCours ? "Départ voyage" : "Arrivée voyage",
                voyage.Id, string.IsNullOrEmpty(details) ? null : details);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    /// <summary>
    /// Annule un voyage planifié et toutes ses réservations (payées ou non) :
    /// sièges libérés, factures annulées. Renvoie le nombre de réservations annulées.
    /// </summary>
    public async Task<int> AnnulerVoyage(int voyageId, int utilisateurId, string? motif = null)
    {
        ControleAcces.Oublier(_db);
        Utilisateur admin = await ControleAcces.VerifierRole(_db, utilisateurId, RoleUtilisateur.Admin);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM Voyage WHERE Id = {voyageId} FOR UPDATE");
            Voyage voyage = await _db.Voyages
                .FirstOrDefaultAsync(v => v.Id == voyageId)
                ?? throw new InvalidOperationException("Voyage introuvable.");
            if (voyage.Statut != StatutVoyage.Planifie)
                throw new InvalidOperationException(
                    $"Seul un voyage planifié peut être annulé (statut : {voyage.Statut}).");

            int annulees = await LibererReservations(voyageId,
                new[] { StatutReservation.EnAttentePaiement, StatutReservation.Payee },
                StatutReservation.Annulee, admin, "Annulation réservation", "voyage annulé");

            voyage.Statut = StatutVoyage.Annule;
            Journaliser(admin, "Annulation voyage", voyage.Id,
                $"{annulees} réservation(s) annulée(s)" +
                (string.IsNullOrWhiteSpace(motif) ? "" : $" - motif : {motif.Trim()}"));
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return annulees;
        }
        finally
        {
            ControleAcces.Oublier(_db);
        }
    }

    // ------------------------------------------------------------------
    // Outils
    // ------------------------------------------------------------------

    // Toujours dans le même ordre (bus puis chauffeur) pour éviter les interblocages
    private async Task VerrouillerBusEtChauffeur(int busId, int chauffeurId)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Bus WHERE Id = {busId} FOR UPDATE");
        await _db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Chauffeur WHERE Id = {chauffeurId} FOR UPDATE");
    }

    private async Task<Trajet> ChargerTrajet(int trajetId, bool exigerActif)
    {
        Trajet trajet = await _db.Trajets
            .Include(t => t.VilleDepart)
            .Include(t => t.VilleArrivee)
            .FirstOrDefaultAsync(t => t.Id == trajetId)
            ?? throw new InvalidOperationException("Trajet introuvable.");
        if (exigerActif && !trajet.Actif)
            throw new InvalidOperationException($"Le trajet {trajet.Libelle} est désactivé.");
        return trajet;
    }

    private async Task<decimal> PrixDuTarif(Trajet trajet, TypeBus type)
        => await _tarifs.ObtenirPrix(trajet.Id, type)
           ?? throw new InvalidOperationException(
               $"Aucun tarif {type} pour le trajet {trajet.Libelle} : définissez-le d'abord.");

    private async Task<(DateTime debut, DateTime fin)> FenetreAvecMarge(DateTime depart, DateTime arrivee)
    {
        int marge = await _db.ParametresAgence
            .Where(p => p.Id == DbInitializer.IdParametres)
            .Select(p => (int?)p.MargeEntreVoyagesHeures)
            .FirstOrDefaultAsync() ?? 2;
        return (depart.AddHours(-marge), arrivee.AddHours(marge));
    }

    private async Task<Bus> VerifierBus(int busId, DateTime depart, DateTime arrivee, int? voyageIgnoreId)
    {
        Bus bus = await _db.Bus.FirstOrDefaultAsync(b => b.Id == busId)
            ?? throw new InvalidOperationException("Bus introuvable.");
        if (!bus.Actif)
            throw new InvalidOperationException($"Le bus {bus.Immatriculation} est désactivé.");
        if (bus.Statut == StatutBus.EnMaintenance)
            throw new InvalidOperationException($"Le bus {bus.Immatriculation} est en maintenance.");

        (DateTime debut, DateTime fin) = await FenetreAvecMarge(depart, arrivee);
        var conflit = await _db.Voyages.AsNoTracking()
            .Where(v => v.BusId == busId && v.Id != voyageIgnoreId && v.Statut != StatutVoyage.Annule
                        && v.DateHeureDepart < fin && v.DateHeureArriveePrevue > debut)
            .OrderBy(v => v.DateHeureDepart)
            .Select(v => new { Trajet = v.Trajet.VilleDepart.Nom + " -> " + v.Trajet.VilleArrivee.Nom, v.DateHeureDepart, v.DateHeureArriveePrevue })
            .FirstOrDefaultAsync();
        if (conflit != null)
            throw new InvalidOperationException(
                $"Le bus {bus.Immatriculation} est déjà affecté au voyage {conflit.Trajet} du " +
                $"{conflit.DateHeureDepart:dd/MM/yyyy HH:mm} au {conflit.DateHeureArriveePrevue:dd/MM/yyyy HH:mm} " +
                $"(marge de {(depart - debut).TotalHours:0} h entre deux voyages).");
        return bus;
    }

    private async Task<Chauffeur> VerifierChauffeur(int chauffeurId, DateTime depart, DateTime arrivee, int? voyageIgnoreId)
    {
        Chauffeur chauffeur = await _db.Chauffeurs
            .Include(c => c.Personnel)
            .FirstOrDefaultAsync(c => c.Id == chauffeurId)
            ?? throw new InvalidOperationException("Chauffeur introuvable.");
        string nom = chauffeur.Personnel.NomComplet;
        if (!chauffeur.Personnel.Actif)
            throw new InvalidOperationException($"Le chauffeur {nom} ne fait plus partie du personnel actif.");
        if (chauffeur.Statut == StatutChauffeur.Indisponible)
            throw new InvalidOperationException($"Le chauffeur {nom} est indisponible.");
        if (chauffeur.DateExpirationPermis.Date <= arrivee.Date)
            throw new InvalidOperationException(
                $"Le permis du chauffeur {nom} expire le {chauffeur.DateExpirationPermis:dd/MM/yyyy}, " +
                "avant ou le jour du voyage.");

        (DateTime debut, DateTime fin) = await FenetreAvecMarge(depart, arrivee);
        var conflit = await _db.Voyages.AsNoTracking()
            .Where(v => v.ChauffeurId == chauffeurId && v.Id != voyageIgnoreId && v.Statut != StatutVoyage.Annule
                        && v.DateHeureDepart < fin && v.DateHeureArriveePrevue > debut)
            .OrderBy(v => v.DateHeureDepart)
            .Select(v => new { Trajet = v.Trajet.VilleDepart.Nom + " -> " + v.Trajet.VilleArrivee.Nom, v.DateHeureDepart, v.DateHeureArriveePrevue })
            .FirstOrDefaultAsync();
        if (conflit != null)
            throw new InvalidOperationException(
                $"Le chauffeur {nom} conduit déjà le voyage {conflit.Trajet} du " +
                $"{conflit.DateHeureDepart:dd/MM/yyyy HH:mm} au {conflit.DateHeureArriveePrevue:dd/MM/yyyy HH:mm} " +
                $"(marge de {(depart - debut).TotalHours:0} h entre deux voyages).");
        return chauffeur;
    }

    // Passe les réservations du voyage qui ont l'un des statuts donnés au
    // statut final : sièges libérés, factures annulées, une ligne de journal
    // par réservation.
    private async Task<int> LibererReservations(int voyageId, StatutReservation[] statuts,
        StatutReservation statutFinal, Utilisateur admin, string action, string raison)
    {
        List<Reservation> reservations = await _db.Reservations
            .Include(r => r.Passagers)
            .Include(r => r.Facture)
            .Where(r => r.VoyageId == voyageId && statuts.Contains(r.Statut))
            .ToListAsync();

        foreach (Reservation r in reservations)
        {
            StatutReservation ancien = r.Statut;
            r.Statut = statutFinal;
            foreach (Passager p in r.Passagers)
                p.SiegeOccupe = null;
            if (r.Facture != null)
                r.Facture.Statut = StatutFacture.Annulee;

            _db.JournalActivites.Add(new JournalActivite
            {
                UtilisateurId = admin.Id,
                Action = action,
                Entite = nameof(Reservation),
                EntiteId = r.Id,
                DateAction = DateTime.Now,
                Details = $"{r.Reference} (était {ancien}) - {raison}" +
                          (ancien == StatutReservation.Payee ? " - remboursement hors application" : "")
            });
        }
        return reservations.Count;
    }

    private void Journaliser(Utilisateur admin, string action, int voyageId, string? details)
        => _db.JournalActivites.Add(new JournalActivite
        {
            UtilisateurId = admin.Id,
            Action = action,
            Entite = nameof(Voyage),
            EntiteId = voyageId,
            DateAction = DateTime.Now,
            Details = details
        });
}
