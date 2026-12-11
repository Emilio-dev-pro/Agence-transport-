// Propriétaire : Membre 1 (contrat) — implémenté par DocumentService (membre 2)
//
// ReservationService et PaiementService créent eux-mêmes la facture et le
// reçu (numéro, montants, statut) dans LEUR transaction, puis demandent ici
// le PDF, qui est enregistré dans ContenuPdf avant le Commit.
//
// DocumentService doit utiliser le MÊME AppDbContext que le service appelant
// (passé à son constructeur) pour lire les données liées : la facture ou le
// reçu n'existe pas encore pour les autres connexions tant que la transaction
// n'est pas validée. Ne pas appeler SaveChanges ni ouvrir de transaction.
//
// Branchement (membre 3) :
//     var db = new AppDbContext();
//     var documents = new DocumentService(db);
//     var reservations = new ReservationService(db, documents);
// Sans DocumentService (null), tout fonctionne mais ContenuPdf reste vide.

using AgenceBus.Core.Models;

namespace AgenceBus.Core.Services;

public interface IDocumentService
{
    /// <summary>PDF de la facture (numéro, montants et réservation déjà renseignés).</summary>
    Task<byte[]> GenererFacture(Facture facture);

    /// <summary>PDF du reçu (paiement, facture et réservation déjà renseignés).</summary>
    Task<byte[]> GenererRecu(Recu recu);
}
