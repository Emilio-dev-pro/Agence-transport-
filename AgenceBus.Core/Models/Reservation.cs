// Propriétaire : Membre 1
// Table Reservation : UN voyage, UN client, un ou plusieurs passagers.
// Reference = RES-AAAA-NNNN. MontantTotal = PrixUnitaire du voyage x
// NbPassagers. DateExpiration = limite de paiement (2 h avant le départ, ou
// 30 min après la création si on réserve à la dernière minute).

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Reservation
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int VoyageId { get; set; }
    public int NbPassagers { get; set; }
    public decimal MontantTotal { get; set; }
    public StatutReservation Statut { get; set; } = StatutReservation.EnAttentePaiement;

    // Caissier de réservation qui a créé la réservation
    public int UtilisateurId { get; set; }

    public DateTime DateCreation { get; set; }
    public DateTime DateExpiration { get; set; }

    public Client Client { get; set; } = null!;
    public Voyage Voyage { get; set; } = null!;
    public Utilisateur Utilisateur { get; set; } = null!;
    public ICollection<Passager> Passagers { get; set; } = new List<Passager>();

    // Créée avec la réservation (même transaction)
    public Facture? Facture { get; set; }

    // Null tant que la réservation n'est pas payée
    public Paiement? Paiement { get; set; }
}
