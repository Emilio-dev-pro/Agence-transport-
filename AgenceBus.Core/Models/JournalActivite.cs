// Propriétaire : Membre 1
// Table JournalActivite : qui a fait quoi, quand. Écrite par
// JournalService.Enregistrer (membre 4) après chaque action importante.
// UtilisateurId est null pour les actions automatiques (ex. expiration des
// réservations par le minuteur).

namespace AgenceBus.Core.Models;

public class JournalActivite
{
    public int Id { get; set; }
    public int? UtilisateurId { get; set; }

    // Ex. "Creation", "Annulation", "Paiement", "Connexion"
    public string Action { get; set; } = string.Empty;

    // Nom de la table concernée, ex. "Reservation"
    public string Entite { get; set; } = string.Empty;

    public int? EntiteId { get; set; }
    public DateTime DateAction { get; set; }
    public string? Details { get; set; }

    public Utilisateur? Utilisateur { get; set; }
}
