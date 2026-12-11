// Propriétaire : Membre 1
// Utilisateur connecté sur CE PC (une seule session à la fois).
//
// Utilisation (membre 3) :
//   - après UtilisateurService.Authentifier(...) réussi : SessionManager.Ouvrir(u)
//   - bouton Déconnexion : SessionManager.Fermer()
//   - menus selon le rôle : SessionManager.AUnRole(RoleUtilisateur.Admin)
//   - appels de services : ...(..., SessionManager.UtilisateurId)
//
// Les services vérifient eux-mêmes le rôle dans la base : SessionManager sert
// à l'affichage et à savoir QUI agit, pas à la sécurité.

using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;

namespace AgenceBus.Core.Session;

public static class SessionManager
{
    private static Utilisateur? _utilisateur;

    /// <summary>Utilisateur connecté, ou null.</summary>
    public static Utilisateur? UtilisateurCourant => _utilisateur;

    public static bool EstConnecte => _utilisateur != null;

    /// <summary>Id de l'utilisateur connecté (erreur si personne).</summary>
    public static int UtilisateurId => Exiger().Id;

    /// <summary>Rôle de l'utilisateur connecté (erreur si personne).</summary>
    public static RoleUtilisateur Role => Exiger().Role;

    /// <summary>"Prénom Nom" si la fiche du personnel est chargée, sinon le nom d'utilisateur.</summary>
    public static string NomAffiche { get; private set; } = string.Empty;

    /// <summary>Libellé du rôle en français, pour la barre d'état.</summary>
    public static string RoleAffiche => _utilisateur == null ? string.Empty : LibelleRole(_utilisateur.Role);

    public static DateTime? DebutSession { get; private set; }

    /// <summary>Déclenché à l'ouverture et à la fermeture de session.</summary>
    public static event EventHandler? SessionChangee;

    public static void Ouvrir(Utilisateur utilisateur)
    {
        ArgumentNullException.ThrowIfNull(utilisateur);
        if (!utilisateur.Actif)
            throw new InvalidOperationException("Ce compte est désactivé.");

        _utilisateur = utilisateur;
        Personnel? personnel = utilisateur.Personnel;
        NomAffiche = personnel != null && !string.IsNullOrWhiteSpace(personnel.NomComplet.Trim())
            ? personnel.NomComplet
            : utilisateur.NomUtilisateur;
        DebutSession = DateTime.Now;
        SessionChangee?.Invoke(null, EventArgs.Empty);
    }

    public static void Fermer()
    {
        if (_utilisateur == null)
            return;

        _utilisateur = null;
        NomAffiche = string.Empty;
        DebutSession = null;
        SessionChangee?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Vrai si l'utilisateur connecté a l'un des rôles donnés.</summary>
    public static bool AUnRole(params RoleUtilisateur[] roles)
        => _utilisateur != null && roles.Contains(_utilisateur.Role);

    /// <summary>Lève UnauthorizedAccessException si le rôle ne convient pas.</summary>
    public static void ExigerRole(params RoleUtilisateur[] roles)
    {
        if (!AUnRole(roles))
            throw new UnauthorizedAccessException(
                "Action réservée à : " + string.Join(", ", roles.Select(LibelleRole)) + ".");
    }

    public static string LibelleRole(RoleUtilisateur role) => role switch
    {
        RoleUtilisateur.Admin => "Administrateur",
        RoleUtilisateur.CaissierReservation => "Caissier réservation",
        RoleUtilisateur.CaissierPaiement => "Caissier paiement",
        _ => role.ToString()
    };

    private static Utilisateur Exiger()
        => _utilisateur ?? throw new InvalidOperationException(
            "Aucun utilisateur connecté. Reconnectez-vous.");
}
