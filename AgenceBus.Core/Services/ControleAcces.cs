// Propriétaire : Membre 1
// Outils communs aux services de réservation et de paiement :
//   - vérification du rôle DANS LA BASE (pas seulement dans l'interface) ;
//   - reconnaissance des erreurs MySQL de doublon (contraintes UNIQUE).

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Session;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace AgenceBus.Core.Services;

internal static class ControleAcces
{
    /// <summary>
    /// Charge l'utilisateur et vérifie qu'il est actif et a l'un des rôles.
    /// Lève UnauthorizedAccessException sinon.
    /// </summary>
    public static async Task<Utilisateur> VerifierRole(
        AppDbContext db, int utilisateurId, params RoleUtilisateur[] roles)
    {
        // Fiche du personnel chargée : "Émise par" / "Encaissé par" des PDF
        Utilisateur? utilisateur = await db.Utilisateurs
            .Include(u => u.Personnel)
            .FirstOrDefaultAsync(u => u.Id == utilisateurId);

        if (utilisateur == null || !utilisateur.Actif)
            throw new UnauthorizedAccessException(
                "Compte introuvable ou désactivé. Reconnectez-vous.");

        if (!roles.Contains(utilisateur.Role))
            throw new UnauthorizedAccessException(
                "Action réservée à : " +
                string.Join(", ", roles.Select(SessionManager.LibelleRole)) + ".");

        return utilisateur;
    }

    /// <summary>Vrai si l'erreur vient d'un doublon sur la contrainte nommée.</summary>
    public static bool EstDoublon(DbUpdateException ex, string nomContrainte)
        => ex.InnerException is MySqlException { Number: 1062 } mysql
           && mysql.Message.Contains(nomContrainte, StringComparison.OrdinalIgnoreCase);

    /// <summary>Vide le suivi des entités (avant une écriture, ou après un échec).</summary>
    public static void Oublier(AppDbContext db) => db.ChangeTracker.Clear();
}
