// Propriétaire : Membre 1
// Table Chauffeur : informations de conduite d'une personne du personnel.
// Le chauffeur n'a pas de compte de connexion. "En voyage" n'est pas stocké :
// il se déduit des voyages EnCours.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Chauffeur
{
    public int Id { get; set; }
    public int PersonnelId { get; set; }
    public string NumeroPermis { get; set; } = string.Empty;
    public DateTime DateExpirationPermis { get; set; }
    public StatutChauffeur Statut { get; set; } = StatutChauffeur.Actif;

    public Personnel Personnel { get; set; } = null!;
    public ICollection<Voyage> Voyages { get; set; } = new List<Voyage>();
}
