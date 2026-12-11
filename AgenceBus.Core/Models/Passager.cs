// Propriétaire : Membre 1
// Table Passager : une personne qui voyage, avec SON siège.
//
// Protection contre la double vente d'un siège :
//   UNIQUE (VoyageId, SiegeOccupe) dans la base.
//   - Réservation active  : SiegeOccupe = NumeroSiege -> le siège est bloqué.
//   - Annulée ou expirée  : SiegeOccupe = NULL -> le siège est libéré
//     (MySQL accepte plusieurs NULL dans un index unique).
// NumeroSiege garde toujours le siège d'origine pour l'historique.
// VoyageId est recopié depuis la réservation pour que l'index soit possible.

namespace AgenceBus.Core.Models;

public class Passager
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int VoyageId { get; set; }
    public string NomComplet { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string NumeroCNI { get; set; } = string.Empty;
    public int NumeroSiege { get; set; }
    public int? SiegeOccupe { get; set; }

    public Reservation Reservation { get; set; } = null!;
    public Voyage Voyage { get; set; } = null!;
}
