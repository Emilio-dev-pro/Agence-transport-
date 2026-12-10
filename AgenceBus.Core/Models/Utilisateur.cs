// Propriétaire : Membre 1
// Table Utilisateur : compte de connexion d'une personne du personnel.
// Le mot de passe n'est JAMAIS stocké en clair (hash BCrypt).

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Utilisateur
{
    public int Id { get; set; }
    public int PersonnelId { get; set; }
    public string NomUtilisateur { get; set; } = string.Empty;
    public string MotDePasseHash { get; set; } = string.Empty;
    public RoleUtilisateur Role { get; set; }
    public bool Actif { get; set; } = true;

    public Personnel Personnel { get; set; } = null!;
}
