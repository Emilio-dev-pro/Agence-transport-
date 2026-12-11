// Propriétaire : Membre 1
// Encaissement (caissier de paiement) : paiement COMPLET uniquement, un seul
// paiement et un seul reçu par réservation, tout dans une transaction.
// La ligne de la réservation est verrouillée : un paiement, une annulation et
// une expiration simultanés passent l'un après l'autre.

using AgenceBus.Core.Data;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class PaiementService
{
    private const string ContraintePaiementUnique = "UQ_Paiement_ReservationId";

    private readonly AppDbContext _db;
    private readonly IDocumentService? _documents;
    private readonly NumberingService _numeros;

    public PaiementService(AppDbContext db, IDocumentService? documents = null)
    {
        _db = db;
        _documents = documents;
        _numeros = new NumberingService(db);
    }

    /// <summary>
    /// Enregistre le paiement complet de la réservation et génère le reçu.
    /// <paramref name="montantRecu"/> (facultatif) : montant saisi par le
    /// caissier, qui doit être égal au total de la facture.
    /// </summary>
    public async Task<PaiementResult> EnregistrerPaiement(int reservationId, ModePaiement mode,
        string? referenceTransaction, int utilisateurId, decimal? montantRecu = null)
    {
        string? reference = string.IsNullOrWhiteSpace(referenceTransaction)
            ? null
            : referenceTransaction.Trim();
        if (mode == ModePaiement.MobileMoney && reference == null)
            throw new InvalidOperationException(
                "La référence de la transaction Mobile Money est obligatoire.");
        if (mode == ModePaiement.Especes)
            reference = null;

        ControleAcces.Oublier(_db); // relire l'état réel de la base
        Utilisateur caissier = await ControleAcces.VerifierRole(
            _db, utilisateurId, RoleUtilisateur.CaissierPaiement);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM Reservation WHERE Id = {reservationId} FOR UPDATE");

            // Tout ce dont le reçu a besoin, chargé dans le même contexte
            Reservation reservation = await _db.Reservations
                .Include(r => r.Client)
                .Include(r => r.Passagers)
                .Include(r => r.Facture)
                .Include(r => r.Voyage).ThenInclude(v => v.Bus)
                .Include(r => r.Voyage).ThenInclude(v => v.Trajet).ThenInclude(t => t.VilleDepart)
                .Include(r => r.Voyage).ThenInclude(v => v.Trajet).ThenInclude(t => t.VilleArrivee)
                .FirstOrDefaultAsync(r => r.Id == reservationId)
                ?? throw new InvalidOperationException("Réservation introuvable.");

            DateTime maintenant = DateTime.Now;
            VerifierPayable(reservation, maintenant);
            Facture facture = reservation.Facture!;

            if (montantRecu != null && montantRecu.Value != facture.MontantTTC)
                throw new InvalidOperationException(
                    $"Paiement complet uniquement : le montant doit être exactement " +
                    $"{facture.MontantTTC:N0} (reçu : {montantRecu.Value:N0}).");

            var paiement = new Paiement
            {
                Reservation = reservation,
                Facture = facture,
                Utilisateur = caissier,
                Montant = facture.MontantTTC,
                Mode = mode,
                ReferenceTransaction = reference,
                DatePaiement = maintenant
            };
            _db.Paiements.Add(paiement);
            reservation.Statut = StatutReservation.Payee;
            await _db.SaveChangesAsync();

            var recu = new Recu
            {
                Numero = await _numeros.ProchainNumero(TypeCompteur.Recu),
                Paiement = paiement,
                Utilisateur = caissier,
                DateEmission = maintenant
            };
            _db.Recus.Add(recu);
            await _db.SaveChangesAsync();

            if (_documents != null)
            {
                recu.ContenuPdf = await _documents.GenererRecu(recu);
                await _db.SaveChangesAsync();
            }

            _db.JournalActivites.Add(new JournalActivite
            {
                UtilisateurId = caissier.Id,
                Action = "Paiement",
                Entite = nameof(Paiement),
                EntiteId = paiement.Id,
                DateAction = maintenant,
                Details = $"{reservation.Reference} - {paiement.Montant:N0} - {mode}" +
                          (reference == null ? "" : $" ({reference})") +
                          $" - facture {facture.Numero} - reçu {recu.Numero}"
            });
            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            return new PaiementResult
            {
                PaiementId = paiement.Id,
                ReservationId = reservation.Id,
                ReferenceReservation = reservation.Reference,
                NumeroFacture = facture.Numero,
                RecuId = recu.Id,
                NumeroRecu = recu.Numero,
                Montant = paiement.Montant,
                Mode = mode,
                ReferenceTransaction = reference,
                DatePaiement = maintenant,
                RecuPdf = recu.ContenuPdf
            };
        }
        catch (DbUpdateException ex) when (ControleAcces.EstDoublon(ex, ContraintePaiementUnique))
        {
            ControleAcces.Oublier(_db);
            throw new InvalidOperationException("Cette réservation vient d'être payée.", ex);
        }
        catch
        {
            ControleAcces.Oublier(_db);
            throw;
        }
    }

    private static void VerifierPayable(Reservation reservation, DateTime maintenant)
    {
        switch (reservation.Statut)
        {
            case StatutReservation.Payee:
                throw new InvalidOperationException("Cette réservation est déjà payée.");
            case StatutReservation.Annulee:
                throw new InvalidOperationException(
                    "Cette réservation est annulée : paiement impossible.");
            case StatutReservation.Expiree:
                throw new InvalidOperationException(
                    "Cette réservation a expiré : le client doit refaire une réservation.");
        }

        // Le minuteur d'expiration passe toutes les minutes : on ne l'attend pas.
        if (reservation.DateExpiration <= maintenant)
            throw new InvalidOperationException(
                $"Le délai de paiement est dépassé (limite : " +
                $"{reservation.DateExpiration:dd/MM/yyyy HH:mm}) : la réservation a expiré.");

        Voyage voyage = reservation.Voyage;
        if (voyage.Statut != StatutVoyage.Planifie || voyage.DateHeureDepart <= maintenant)
            throw new InvalidOperationException(
                "Le voyage est déjà parti ou a été annulé : paiement impossible.");

        if (reservation.Facture == null || reservation.Facture.Statut != StatutFacture.Emise)
            throw new InvalidOperationException(
                "Aucune facture valide pour cette réservation : paiement impossible.");
    }
}
