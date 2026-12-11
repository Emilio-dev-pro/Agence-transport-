// Propriétaire : Membre 1
// Table Recu : preuve du paiement, un seul par paiement (PaiementId UNIQUE).
// Numero = REC-AAAA-NNNN. Jamais modifié après émission. Le PDF est stocké
// dans la base pour être réimprimé depuis n'importe quel PC.

namespace AgenceBus.Core.Models;

public class Recu
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;
    public int PaiementId { get; set; }

    // Caissier de paiement qui a émis le reçu
    public int UtilisateurId { get; set; }

    public DateTime DateEmission { get; set; }
    public byte[]? ContenuPdf { get; set; }

    public Paiement Paiement { get; set; } = null!;
    public Utilisateur Utilisateur { get; set; } = null!;
}
