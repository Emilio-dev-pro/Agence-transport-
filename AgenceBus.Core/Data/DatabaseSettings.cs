// Propriétaire : Membre 1
// Lit la chaîne de connexion MySQL dans appsettings.local.json (propre à
// chaque membre, ignoré par Git) :
//     { "ConnectionStrings": { "AgenceBus": "Server=...;Database=...;..." } }
// Le fichier est cherché à côté de l'exécutable (il y est copié à la
// compilation). En cas de problème, une InvalidOperationException avec un
// message en français clair est levée : l'interface l'affiche telle quelle.

using System.Text.Json;
using MySqlConnector;

namespace AgenceBus.Core.Data;

public class DatabaseSettings
{
    public const string NomFichier = "appsettings.local.json";
    public const string NomChaineConnexion = "AgenceBus";

    public string ChaineConnexion { get; }

    // Nom de la base (agence_bus ou agence_bus_test) et serveur, pour
    // l'affichage (ex. barre d'état) : jamais le mot de passe.
    public string NomBase { get; }
    public string Serveur { get; }

    private DatabaseSettings(string chaineConnexion, string nomBase, string serveur)
    {
        ChaineConnexion = chaineConnexion;
        NomBase = nomBase;
        Serveur = serveur;
    }

    /// <summary>
    /// Charge appsettings.local.json depuis <paramref name="dossier"/>
    /// (par défaut : le dossier de l'exécutable).
    /// </summary>
    public static DatabaseSettings Charger(string? dossier = null)
    {
        dossier ??= AppContext.BaseDirectory;
        string chemin = Path.Combine(dossier, NomFichier);

        if (!File.Exists(chemin))
        {
            throw new InvalidOperationException(
                $"Fichier de configuration introuvable : {chemin}\n" +
                $"Copiez appsettings.example.json en {NomFichier} dans le " +
                "dossier AgenceBus.App, mettez-y votre utilisateur et votre " +
                "mot de passe MySQL, puis recompilez.");
        }

        string? chaine;
        try
        {
            using JsonDocument document = JsonDocument.Parse(
                File.ReadAllText(chemin),
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip
                });

            chaine = document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("ConnectionStrings", out JsonElement section)
                && section.ValueKind == JsonValueKind.Object
                && section.TryGetProperty(NomChaineConnexion, out JsonElement valeur)
                && valeur.ValueKind == JsonValueKind.String
                    ? valeur.GetString()
                    : null;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"{NomFichier} n'est pas un JSON valide (ligne {ex.LineNumber + 1}). " +
                "Vérifiez les guillemets, les virgules et les accolades.", ex);
        }

        if (string.IsNullOrWhiteSpace(chaine))
        {
            throw new InvalidOperationException(
                $"{NomFichier} ne contient pas \"ConnectionStrings\" > " +
                $"\"{NomChaineConnexion}\". Reprenez le modèle " +
                "appsettings.example.json.");
        }

        return Valider(chaine);
    }

    // Vérifie la chaîne tout de suite, pour un message clair au démarrage
    // plutôt qu'une erreur obscure à la première requête.
    private static DatabaseSettings Valider(string chaine)
    {
        MySqlConnectionStringBuilder builder;
        try
        {
            builder = new MySqlConnectionStringBuilder(chaine);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(
                $"La chaîne de connexion de {NomFichier} est mal écrite : " +
                $"{ex.Message}", ex);
        }

        if (string.IsNullOrWhiteSpace(builder.Server))
            throw new InvalidOperationException(
                $"Chaîne de connexion incomplète dans {NomFichier} : il manque Server=.");
        if (string.IsNullOrWhiteSpace(builder.Database))
            throw new InvalidOperationException(
                $"Chaîne de connexion incomplète dans {NomFichier} : il manque Database=.");
        if (string.IsNullOrWhiteSpace(builder.UserID))
            throw new InvalidOperationException(
                $"Chaîne de connexion incomplète dans {NomFichier} : il manque User=.");

        return new DatabaseSettings(chaine, builder.Database, builder.Server);
    }
}
