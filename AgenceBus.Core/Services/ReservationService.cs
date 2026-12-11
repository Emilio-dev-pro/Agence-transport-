// Propriétaire : Membre 1
// Le cœur de la vente : création (tout ou rien), annulation, recherche.
//
// Protection contre la double vente d'un siège :
//   1. la création verrouille la ligne du voyage (SELECT ... FOR UPDATE) :
//      deux caissiers qui vendent sur le même voyage passent l'un après
//      l'autre, et le second voit les sièges pris par le premier ;
//   2. filet de sécurité dans la base : UNIQUE (VoyageId, SiegeOccupe).
// Les erreurs de règle de gestion sont des InvalidOperationException (droits :
// UnauthorizedAccessException) dont le message, en français, s'affiche tel quel.
// Avant chaque écriture, les entités suivies par le contexte sont oubliées :
// on travaille sur l'état réel de la base (un autre PC a pu le changer) et on
// n'enregistre jamais par erreur une modification laissée par un écran.

using AgenceBus.Core.Data;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class ReservationService
{
    public const string MessageSiegePris =
        "Ce siège vient d'être réservé, choisissez-en un autre";

    private const string ContrainteSiege = "UQ_Passager_VoyageSiege";

    private readonly AppDbContext _db;
    private readonly IDocumentService? _documents;
    private readonly NumberingService _numeros;

    public ReservationService(AppDbContext db, IDocumentService? documents = null)
    {
        _db = db;
        _documents = documents;
        _numeros = new NumberingService(db);
    }

    // ------------------------------------------------------------------
    // Création
    // ------------------------------------------------------------------

    public async Task<ReservationResult> CreerReservation(ReservationRequest demande, int utilisateurId)
    {
        ValiderDemande(demande);
        ControleAcces.Oublier(_db); // relire l'état réel de la base
        Utilisateur caissier = await ControleAcces.VerifierRole(
            _db, utilisateurId, RoleUtilisateur.CaissierReservation);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            // Une seule vente à la fois sur ce voyage (verrou jusqu'au Commit)
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM Voyage WHERE Id = {demande.VoyageId} FOR UPDATE");

            Voyage voyage = await _db.Voyages
                .Include(v => v.Bus)
                .Include(v => v.Trajet).ThenInclude(t => t.VilleDepart)
                .Include(v => v.Trajet).ThenInclude(t => t.VilleArrivee)
                .FirstOrDefaultAsync(v => v.Id == demande.VoyageId)
                ?? throw new InvalidOperationException("Voyage introuvable.");

            DateTime maintenant = DateTime.Now;
            VerifierVoyageOuvert(voyage, maintenant);

            List<int> sieges = demande.Passagers.Select(p => p.NumeroSiege).ToList();
            await VerifierSieges(voyage, sieges);

            ParametreAgence parametres = await _db.ParametresAgence.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == DbInitializer.IdParametres)
                ?? new ParametreAgence();

            Client client = await TrouverOuCreerClient(demande);

            var reservation = new Reservation
            {
                Reference = await _numeros.ProchainNumero(TypeCompteur.Reservation),
                Client = client,
                Voyage = voyage,
                NbPassagers = demande.Passagers.Count,
                MontantTotal = voyage.PrixUnitaire * demande.Passagers.Count,
                Statut = StatutReservation.EnAttentePaiement,
                Utilisateur = caissier,
                DateCreation = maintenant,
                DateExpiration = CalculerExpiration(voyage.DateHeureDepart, maintenant, parametres),
                Passagers = demande.Passagers.Select(p => new Passager
                {
                    VoyageId = voyage.Id,
                    NomComplet = p.NomComplet.Trim(),
                    Telephone = p.Telephone.Trim(),
                    NumeroCNI = p.NumeroCNI.Trim(),
                    NumeroSiege = p.NumeroSiege,
                    SiegeOccupe = p.NumeroSiege
                }).ToList()
            };
            _db.Reservations.Add(reservation);
            await _db.SaveChangesAsync();

            Facture facture = await CreerFacture(reservation, caissier, parametres.TauxTaxe, maintenant);

            _db.JournalActivites.Add(new JournalActivite
            {
                UtilisateurId = caissier.Id,
                Action = "Création réservation",
                Entite = nameof(Reservation),
                EntiteId = reservation.Id,
                DateAction = maintenant,
                Details = $"{reservation.Reference} - {voyage.Trajet.Libelle} du " +
                          $"{voyage.DateHeureDepart:dd/MM/yyyy HH:mm} - sièges " +
                          $"{string.Join(", ", sieges.Order())} - " +
                          $"{reservation.MontantTotal:N0} {parametres.Devise} - facture {facture.Numero}"
            });
            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return new ReservationResult
            {
                ReservationId = reservation.Id,
                Reference = reservation.Reference,
                FactureId = facture.Id,
                NumeroFacture = facture.Numero,
                MontantTotal = reservation.MontantTotal,
                DateExpiration = reservation.DateExpiration,
                Statut = reservation.Statut,
                FacturePdf = facture.ContenuPdf
            };
        }
        catch (DbUpdateException ex) when (ControleAcces.EstDoublon(ex, ContrainteSiege))
        {
            ControleAcces.Oublier(_db);
            throw new InvalidOperationException(MessageSiegePris, ex);
        }
        catch
        {
            ControleAcces.Oublier(_db);
            throw;
        }
    }

    private static void ValiderDemande(ReservationRequest demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        if (string.IsNullOrWhiteSpace(demande.ClientNomComplet))
            throw new InvalidOperationException("Le nom du client est obligatoire.");
        if (string.IsNullOrWhiteSpace(demande.ClientTelephone))
            throw new InvalidOperationException("Le téléphone du client est obligatoire.");
        if (string.IsNullOrWhiteSpace(demande.ClientNumeroCNI))
            throw new InvalidOperationException("Le numéro de CNI du client est obligatoire.");
        if (demande.Passagers == null || demande.Passagers.Count == 0)
            throw new InvalidOperationException("Ajoutez au moins un passager (choisissez un siège).");

        foreach (PassagerRequest p in demande.Passagers)
        {
            if (string.IsNullOrWhiteSpace(p.NomComplet))
                throw new InvalidOperationException(
                    $"Le nom du passager du siège {p.NumeroSiege} est obligatoire.");
        }

        var doublons = demande.Passagers.GroupBy(p => p.NumeroSiege)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (doublons.Count > 0)
            throw new InvalidOperationException(
                $"Le siège {string.Join(", ", doublons)} est attribué à plusieurs passagers.");
    }

    private static void VerifierVoyageOuvert(Voyage voyage, DateTime maintenant)
    {
        if (voyage.Statut != StatutVoyage.Planifie)
            throw new InvalidOperationException(
                $"Ce voyage n'est plus ouvert à la réservation (statut : {voyage.Statut}).");
        if (voyage.DateHeureDepart <= maintenant)
            throw new InvalidOperationException(
                "Ce voyage est déjà parti : réservation impossible.");
    }

    private async Task VerifierSieges(Voyage voyage, List<int> sieges)
    {
        var inexistants = sieges.Where(s => s < 1 || s > voyage.Bus.Capacite).ToList();
        if (inexistants.Count > 0)
            throw new InvalidOperationException(
                $"Siège {string.Join(", ", inexistants)} inexistant : le bus a " +
                $"{voyage.Bus.Capacite} places.");

        var pris = await _db.Passagers
            .Where(p => p.VoyageId == voyage.Id && p.SiegeOccupe != null
                        && sieges.Contains(p.SiegeOccupe.Value))
            .Select(p => p.SiegeOccupe!.Value)
            .OrderBy(s => s)
            .ToListAsync();
        if (pris.Count > 0)
            throw new InvalidOperationException(pris.Count == 1
                ? $"{MessageSiegePris} (siège {pris[0]})."
                : $"Les sièges {string.Join(", ", pris)} viennent d'être réservés, " +
                  "choisissez-en d'autres.");
    }

    // Un client déjà connu (même CNI) est réutilisé, avec son nom et son
    // téléphone mis à jour ; sinon il est créé.
    private async Task<Client> TrouverOuCreerClient(ReservationRequest demande)
    {
        string cni = demande.ClientNumeroCNI.Trim();
        Client? client = await _db.Clients.FirstOrDefaultAsync(c => c.NumeroCNI == cni);
        if (client == null)
        {
            client = new Client { NumeroCNI = cni };
            _db.Clients.Add(client);
        }
        client.NomComplet = demande.ClientNomComplet.Trim();
        client.Telephone = demande.ClientTelephone.Trim();
        return client;
    }

    /// <summary>
    /// Limite de paiement : X heures avant le départ (paramètre, 2 h) ; si la
    /// réservation est faite plus tard, Y minutes après la création (30 min).
    /// Jamais après le départ.
    /// </summary>
    public static DateTime CalculerExpiration(DateTime depart, DateTime creation, ParametreAgence parametres)
    {
        DateTime avantDepart = depart.AddHours(-parametres.DelaiExpirationAvantDepartHeures);
        DateTime dernierMinute = creation.AddMinutes(parametres.DelaiDernierMinuteMinutes);
        DateTime limite = avantDepart > dernierMinute ? avantDepart : dernierMinute;
        return limite < depart ? limite : depart;
    }

    // Les tarifs sont TTC : HT et taxe en sont déduits selon le taux.
    private async Task<Facture> CreerFacture(Reservation reservation, Utilisateur caissier,
        decimal tauxTaxe, DateTime maintenant)
    {
        decimal ttc = reservation.MontantTotal;
        decimal ht = Math.Round(ttc / (1 + tauxTaxe / 100m), 2, MidpointRounding.AwayFromZero);

        var facture = new Facture
        {
            Numero = await _numeros.ProchainNumero(TypeCompteur.Facture),
            Reservation = reservation,
            Utilisateur = caissier,
            DateEmission = maintenant,
            MontantHT = ht,
            TauxTaxe = tauxTaxe,
            MontantTaxe = ttc - ht,
            MontantTTC = ttc,
            Statut = StatutFacture.Emise
        };
        _db.Factures.Add(facture);
        await _db.SaveChangesAsync();

        if (_documents != null)
        {
            facture.ContenuPdf = await _documents.GenererFacture(facture);
            await _db.SaveChangesAsync();
        }
        return facture;
    }

    // ------------------------------------------------------------------
    // Annulation
    // ------------------------------------------------------------------

    /// <summary>
    /// Annule la réservation, libère ses sièges et annule sa facture.
    /// Non payée : admin ou caissier de réservation. Payée : admin seulement.
    /// </summary>
    public async Task AnnulerReservation(int reservationId, int utilisateurId, string? motif = null)
    {
        ControleAcces.Oublier(_db); // relire l'état réel de la base
        Utilisateur utilisateur = await ControleAcces.VerifierRole(_db, utilisateurId,
            RoleUtilisateur.Admin, RoleUtilisateur.CaissierReservation);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            // Bloque un paiement ou une expiration simultanés
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM Reservation WHERE Id = {reservationId} FOR UPDATE");

            Reservation reservation = await _db.Reservations
                .Include(r => r.Passagers)
                .Include(r => r.Facture)
                .FirstOrDefaultAsync(r => r.Id == reservationId)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            switch (reservation.Statut)
            {
                case StatutReservation.Annulee:
                    throw new InvalidOperationException("Cette réservation est déjà annulée.");
                case StatutReservation.Expiree:
                    throw new InvalidOperationException(
                        "Cette réservation a expiré : ses sièges sont déjà libérés.");
                case StatutReservation.Payee when utilisateur.Role != RoleUtilisateur.Admin:
                    throw new UnauthorizedAccessException(
                        "Seul l'administrateur peut annuler une réservation payée.");
            }

            StatutReservation ancienStatut = reservation.Statut;
            reservation.Statut = StatutReservation.Annulee;
            foreach (Passager passager in reservation.Passagers)
                passager.SiegeOccupe = null;
            if (reservation.Facture != null)
                reservation.Facture.Statut = StatutFacture.Annulee;

            _db.JournalActivites.Add(new JournalActivite
            {
                UtilisateurId = utilisateur.Id,
                Action = "Annulation réservation",
                Entite = nameof(Reservation),
                EntiteId = reservation.Id,
                DateAction = DateTime.Now,
                Details = $"{reservation.Reference} (était {ancienStatut}) - sièges libérés : " +
                          string.Join(", ", reservation.Passagers.Select(p => p.NumeroSiege).Order()) +
                          (string.IsNullOrWhiteSpace(motif) ? "" : $" - motif : {motif.Trim()}")
            });

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            ControleAcces.Oublier(_db);
            throw;
        }
    }

    // ------------------------------------------------------------------
    // Consultation
    // ------------------------------------------------------------------

    /// <summary>Recherche multi-critères, la plus récente en premier.</summary>
    public async Task<List<ReservationListItemDto>> RechercherReservations(ReservationCritere? critere = null)
    {
        critere ??= new ReservationCritere();
        IQueryable<Reservation> requete = _db.Reservations.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(critere.Reference))
        {
            string x = critere.Reference.Trim();
            requete = requete.Where(r => r.Reference.Contains(x));
        }
        if (!string.IsNullOrWhiteSpace(critere.NumeroFacture))
        {
            string x = critere.NumeroFacture.Trim();
            requete = requete.Where(r => r.Facture != null && r.Facture.Numero.Contains(x));
        }
        if (!string.IsNullOrWhiteSpace(critere.Telephone))
        {
            string x = critere.Telephone.Trim();
            requete = requete.Where(r => r.Client.Telephone.Contains(x)
                                         || r.Passagers.Any(p => p.Telephone.Contains(x)));
        }
        if (!string.IsNullOrWhiteSpace(critere.Nom))
        {
            string x = critere.Nom.Trim();
            requete = requete.Where(r => r.Client.NomComplet.Contains(x)
                                         || r.Passagers.Any(p => p.NomComplet.Contains(x)));
        }
        if (!string.IsNullOrWhiteSpace(critere.Texte))
        {
            string x = critere.Texte.Trim();
            requete = requete.Where(r => r.Reference.Contains(x)
                                         || (r.Facture != null && r.Facture.Numero.Contains(x))
                                         || r.Client.NomComplet.Contains(x)
                                         || r.Client.Telephone.Contains(x)
                                         || r.Passagers.Any(p => p.NomComplet.Contains(x) || p.Telephone.Contains(x)));
        }
        if (critere.CreeeParUtilisateurId != null)
            requete = requete.Where(r => r.UtilisateurId == critere.CreeeParUtilisateurId);
        if (critere.VoyageId != null)
            requete = requete.Where(r => r.VoyageId == critere.VoyageId);
        if (critere.Statut != null)
            requete = requete.Where(r => r.Statut == critere.Statut);
        if (critere.CreeeDu != null)
        {
            DateTime debut = critere.CreeeDu.Value.Date;
            requete = requete.Where(r => r.DateCreation >= debut);
        }
        if (critere.CreeeAu != null)
        {
            DateTime finExclue = critere.CreeeAu.Value.Date.AddDays(1);
            requete = requete.Where(r => r.DateCreation < finExclue);
        }

        var lignes = await requete
            .OrderByDescending(r => r.DateCreation).ThenByDescending(r => r.Id)
            .Take(critere.Limite > 0 ? critere.Limite : 500)
            .Select(r => new
            {
                r.Id,
                r.Reference,
                NumeroFacture = r.Facture != null ? r.Facture.Numero : null,
                FactureId = r.Facture != null ? (int?)r.Facture.Id : null,
                RecuId = r.Paiement != null && r.Paiement.Recu != null ? (int?)r.Paiement.Recu.Id : null,
                NumeroRecu = r.Paiement != null && r.Paiement.Recu != null ? r.Paiement.Recu.Numero : null,
                ClientNom = r.Client.NomComplet,
                ClientTelephone = r.Client.Telephone,
                r.VoyageId,
                Depart = r.Voyage.Trajet.VilleDepart.Nom,
                Arrivee = r.Voyage.Trajet.VilleArrivee.Nom,
                DateDepart = r.Voyage.DateHeureDepart,
                r.NbPassagers,
                Sieges = r.Passagers.Select(p => p.NumeroSiege).ToList(),
                r.MontantTotal,
                r.Statut,
                r.DateCreation,
                r.DateExpiration,
                CaissierPrenom = r.Utilisateur.Personnel.Prenom,
                CaissierNom = r.Utilisateur.Personnel.Nom
            })
            .ToListAsync();

        return lignes.Select(l => new ReservationListItemDto
        {
            Id = l.Id,
            Reference = l.Reference,
            NumeroFacture = l.NumeroFacture,
            ClientNom = l.ClientNom,
            ClientTelephone = l.ClientTelephone,
            VoyageId = l.VoyageId,
            Trajet = $"{l.Depart} -> {l.Arrivee}",
            DateDepart = l.DateDepart,
            NbPassagers = l.NbPassagers,
            Sieges = string.Join(", ", l.Sieges.Order()),
            MontantTotal = l.MontantTotal,
            Statut = l.Statut,
            DateCreation = l.DateCreation,
            DateExpiration = l.DateExpiration,
            Caissier = $"{l.CaissierPrenom} {l.CaissierNom}".Trim(),
            FactureId = l.FactureId,
            RecuId = l.RecuId,
            NumeroRecu = l.NumeroRecu
        }).ToList();
    }

    /// <summary>
    /// Réservation complète pour l'écran de détail (client, voyage, passagers,
    /// facture, paiement, reçu), ou null. Lecture seule.
    /// </summary>
    public async Task<Reservation?> ObtenirReservation(int reservationId)
    {
        return await _db.Reservations
            .AsNoTracking()
            .AsSplitQuery()
            .Include(r => r.Client)
            .Include(r => r.Voyage).ThenInclude(v => v.Trajet).ThenInclude(t => t.VilleDepart)
            .Include(r => r.Voyage).ThenInclude(v => v.Trajet).ThenInclude(t => t.VilleArrivee)
            .Include(r => r.Voyage).ThenInclude(v => v.Bus)
            .Include(r => r.Voyage).ThenInclude(v => v.Chauffeur).ThenInclude(c => c.Personnel)
            .Include(r => r.Passagers.OrderBy(p => p.NumeroSiege))
            .Include(r => r.Facture)
            .Include(r => r.Paiement).ThenInclude(p => p!.Recu)
            .Include(r => r.Utilisateur).ThenInclude(u => u.Personnel)
            .FirstOrDefaultAsync(r => r.Id == reservationId);
    }
}
