// Propriétaire : Membre 1
// Table Personnel : fiche d'une personne de l'agence (admin, caissiers,
// chauffeurs). Jamais supprimée quand elle a servi : on passe Actif à false.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Personnel
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public PostePersonnel Poste { get; set; }
    public DateTime DateEmbauche { get; set; }
    public bool Actif { get; set; } = true;

    // Compte de connexion (null pour un chauffeur ou une personne sans compte)
    public Utilisateur? Utilisateur { get; set; }

    // Fiche chauffeur (seulement si Poste = Chauffeur)
    public Chauffeur? Chauffeur { get; set; }

    // Non stocké : pratique pour l'affichage et les PDF
    public string NomComplet => $"{Prenom} {Nom}";
}
