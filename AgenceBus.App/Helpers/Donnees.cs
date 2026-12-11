using System;
using System.Diagnostics;
using System.Threading.Tasks;
using AgenceBus.Core.Data;
using AgenceBus.Core.Services;
using AgenceBus.Core.Session;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace AgenceBus.App.Helpers
{
    /// <summary>
    /// Accès aux services : un AppDbContext NEUF par opération (les données
    /// sont toujours relues depuis la base commune, jamais périmées).
    /// </summary>
    public static class Donnees
    {
        public static async Task<T> Avec<T>(Func<AppDbContext, Task<T>> action)
        {
            await using var db = new AppDbContext();
            return await action(db);
        }

        public static async Task Avec(Func<AppDbContext, Task> action)
        {
            await using var db = new AppDbContext();
            await action(db);
        }

        /// <summary>Id de l'utilisateur connecté (passé aux services, qui revérifient son rôle).</summary>
        public static int Moi => SessionManager.UtilisateurId;
    }

    /// <summary>Traduit une exception en message clair pour l'écran.</summary>
    public static class Erreurs
    {
        public static string Traduire(Exception ex)
        {
            for (Exception? e = ex; e != null; e = e.InnerException)
            {
                if (e is MySqlException mysql)
                {
                    return mysql.ErrorCode switch
                    {
                        MySqlErrorCode.UnableToConnectToHost =>
                            "Serveur de données introuvable, vérifiez le réseau (MySQL est-il démarré ?).",
                        MySqlErrorCode.AccessDenied =>
                            "Accès à MySQL refusé : vérifiez l'utilisateur et le mot de passe dans appsettings.local.json.",
                        MySqlErrorCode.UnknownDatabase =>
                            "La base de données n'existe pas : exécutez database/schema.sql puis database/seed.sql.",
                        MySqlErrorCode.DuplicateKeyEntry =>
                            "Cette valeur existe déjà (doublon) : " + mysql.Message,
                        _ => "Erreur de la base de données : " + mysql.Message
                    };
                }
            }

            Exception racine = ex is DbUpdateException { InnerException: not null } dbu ? dbu.InnerException! : ex;
            return racine switch
            {
                InvalidOperationException or UnauthorizedAccessException or ArgumentException => racine.Message,
                TimeoutException => "Le serveur de données ne répond pas, vérifiez le réseau.",
                _ => "Erreur inattendue : " + racine.Message
            };
        }
    }

    /// <summary>Ouverture des PDF dans le lecteur de Windows.</summary>
    public static class Pdf
    {
        // Tests automatisés uniquement (positionné par réflexion) : PDF enregistré mais pas ouvert
        private static bool _sansOuverture;

        /// <summary>Dernier PDF enregistré (chemin), pour information.</summary>
        public static string? DernierFichier { get; private set; }

        public static void Ouvrir(byte[]? octets, string nomFichier)
        {
            if (octets == null || octets.Length == 0)
            {
                Dialogues.Erreur("Le document PDF est vide.");
                return;
            }
            string chemin = DocumentService.EnregistrerTemporaire(octets, nomFichier);
            DernierFichier = chemin;
            if (_sansOuverture)
                return;
            try
            {
                Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true });
            }
            catch (Exception)
            {
                Dialogues.Info($"Aucun lecteur PDF n'a pu ouvrir le document.\nIl est enregistré ici :\n{chemin}");
            }
        }
    }
}
