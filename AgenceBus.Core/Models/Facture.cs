// Propriétaire : Membre 1
// Table Facture : émise par le caissier de réservation à la création de la
// réservation. Numero = FAC-AAAA-NNNN. Une facture émise n'est JAMAIS
// modifiée : en cas d'erreur, on annule la réservation (Statut = Annulee).
// Les tarifs sont TTC : MontantHT et MontantTaxe en sont déduits avec TauxTaxe.
// ContenuPdf : le PDF est stocké dans la base pour être réimprimé depuis
// n'importe quel PC (null le temps de le générer dans la transaction).

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Facture
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int ReservationId { get; set; }

    // Caissier de réservation qui a émis la facture
    public int UtilisateurId { get; set; }

    public DateTime DateEmission { get; set; }
    public decimal MontantHT { get; set; }
    public decimal TauxTaxe { get; set; }
    public decimal MontantTaxe { get; set; }
    public decimal MontantTTC { get; set; }
    public StatutFacture Statut { get; set; } = StatutFacture.Emise;
    public byte[]? ContenuPdf { get; set; }

    public Reservation Reservation { get; set; } = null!;
    public Utilisateur Utilisateur { get; set; } = null!;
}
