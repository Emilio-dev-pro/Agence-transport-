// Propriétaire : Membre 1
// Table Paiement : paiement COMPLET d'une réservation (pas de paiement
// partiel). Un seul paiement par réservation (ReservationId UNIQUE).
// ReferenceTransaction est obligatoire pour Mobile Money, null pour Espèces.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Paiement
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int FactureId { get; set; }

    // Caissier de paiement qui a encaissé
    public int UtilisateurId { get; set; }

    public decimal Montant { get; set; }
    public ModePaiement Mode { get; set; }
    public string? ReferenceTransaction { get; set; }
    public DateTime DatePaiement { get; set; }

    public Reservation Reservation { get; set; } = null!;
    public Facture Facture { get; set; } = null!;
    public Utilisateur Utilisateur { get; set; } = null!;
    public Recu? Recu { get; set; }
}
