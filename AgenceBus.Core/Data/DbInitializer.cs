// Propriétaire : Membre 1
// Appelé une fois au démarrage de l'application (App.xaml.cs, membre 3),
// avant l'écran de connexion :
//     bool comptesCrees = await DbInitializer.InitialiserAsync();
//
// 1. Vérifie que le serveur MySQL répond et que schema.sql a été exécuté ;
//    sinon, lève une InvalidOperationException au message clair (à afficher).
// 2. Crée la ligne de paramètres de l'agence (Id = 1) si elle n'existe pas.
// 3. S'il n'existe AUCUN utilisateur : crée l'administrateur par défaut et les
//    deux caissiers de démonstration (mots de passe hachés avec BCrypt).
//    À changer tout de suite après la première connexion.
//
// Sans danger si plusieurs PC démarrent en même temps : celui qui arrive en
// second voit que les lignes existent déjà et ne fait rien.

using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace AgenceBus.Core.Data;

public static class DbInitializer
{
    // Comptes créés au premier démarrage (base vide). Affichés dans le
    // README / manuel : les mots de passe doivent être changés ensuite.
    public const string AdminNomUtilisateur = "admin";
    public const string AdminMotDePasse = "Admin@2026";
    public const string Caissier1NomUtilisateur = "caissier1";
    public const string Caissier1MotDePasse = "Caisse1@2026";
    public const string Caissier2NomUtilisateur = "caissier2";
    public const string Caissier2MotDePasse = "Caisse2@2026";

    public const int IdParametres = 1;

    // Codes d'erreur MySQL utiles
    private const int ErreurDoublon = 1062;          // ER_DUP_ENTRY
    private const int ErreurAccesRefuse = 1045;      // ER_ACCESS_DENIED_ERROR
    private const int ErreurBaseInconnue = 1049;     // ER_BAD_DB_ERROR
    private const int ErreurTableAbsente = 1146;     // ER_NO_SUCH_TABLE
    private const int ErreurDroitsTable = 1142;      // ER_TABLEACCESS_DENIED_ERROR

    /// <summary>
    /// Prépare la base au démarrage. Renvoie true si les comptes par défaut
    /// viennent d'être créés (l'interface peut alors afficher les
    /// identifiants de première connexion).
    /// </summary>
    public static async Task<bool> InitialiserAsync(CancellationToken annulation = default)
    {
        try
        {
            await using var db = new AppDbContext();

            await CreerParametresSiAbsentsAsync(db, annulation);
            return await CreerComptesParDefautSiAucunAsync(db, annulation);
        }
        catch (Exception ex) when (TrouverErreurMySql(ex) is MySqlException mysql)
        {
            throw new InvalidOperationException(TraduireErreur(mysql), ex);
        }
    }

    private static async Task CreerParametresSiAbsentsAsync(
        AppDbContext db, CancellationToken annulation)
    {
        if (await db.ParametresAgence.AnyAsync(p => p.Id == IdParametres, annulation))
            return;

        // Valeurs temporaires : l'administrateur les complète dans l'écran
        // Paramètres (seed.sql peut aussi les fournir).
        db.ParametresAgence.Add(new ParametreAgence
        {
            Id = IdParametres,
            NomAgence = "Agence Voyage",
            Adresse = "Keyce - Titi Garage",
            Email = "keyce@agencevoyage"
        });

        await EnregistrerSaufDoublonAsync(db, annulation);
    }

    private static async Task<bool> CreerComptesParDefautSiAucunAsync(
        AppDbContext db, CancellationToken annulation)
    {
        if (await db.Utilisateurs.AnyAsync(annulation))
            return false;

        // Tout ou rien : si un autre PC crée les comptes au même moment, la
        // contrainte UNIQUE sur NomUtilisateur fait échouer l'un des deux, qui
        // annule tout (pas de fiche Personnel orpheline).
        await using var transaction = await db.Database.BeginTransactionAsync(annulation);

        Utilisateur admin = NouveauCompte(db, "Administrateur", "Principal",
            PostePersonnel.Admin, RoleUtilisateur.Admin,
            AdminNomUtilisateur, AdminMotDePasse);
        NouveauCompte(db, "Caissier", "Réservation",
            PostePersonnel.CaissierReservation, RoleUtilisateur.CaissierReservation,
            Caissier1NomUtilisateur, Caissier1MotDePasse);
        NouveauCompte(db, "Caissier", "Paiement",
            PostePersonnel.CaissierPaiement, RoleUtilisateur.CaissierPaiement,
            Caissier2NomUtilisateur, Caissier2MotDePasse);

        if (!await EnregistrerSaufDoublonAsync(db, annulation))
            return false;

        db.JournalActivites.Add(new JournalActivite
        {
            UtilisateurId = null, // action automatique
            Action = "Initialisation",
            Entite = nameof(Utilisateur),
            EntiteId = admin.Id,
            DateAction = DateTime.Now,
            Details = "Premier démarrage : création du compte administrateur " +
                      "et des deux caissiers de démonstration."
        });
        await db.SaveChangesAsync(annulation);

        await transaction.CommitAsync(annulation);
        return true;
    }

    private static Utilisateur NouveauCompte(AppDbContext db, string prenom, string nom,
        PostePersonnel poste, RoleUtilisateur role, string nomUtilisateur, string motDePasse)
    {
        var compte = new Utilisateur
        {
            Personnel = new Personnel
            {
                Nom = nom,
                Prenom = prenom,
                Telephone = string.Empty,
                Poste = poste,
                DateEmbauche = DateTime.Today
            },
            NomUtilisateur = nomUtilisateur,
            MotDePasseHash = BCrypt.Net.BCrypt.HashPassword(motDePasse),
            Role = role
        };
        db.Utilisateurs.Add(compte);
        return compte;
    }

    // Enregistre ; si un autre PC a déjà inséré les mêmes lignes (doublon),
    // oublie nos ajouts et renvoie false au lieu d'échouer.
    private static async Task<bool> EnregistrerSaufDoublonAsync(
        AppDbContext db, CancellationToken annulation)
    {
        try
        {
            await db.SaveChangesAsync(annulation);
            return true;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is MySqlException { Number: ErreurDoublon })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static MySqlException? TrouverErreurMySql(Exception? ex)
    {
        for (; ex != null; ex = ex.InnerException)
        {
            if (ex is MySqlException mysql)
                return mysql;
        }
        return null;
    }

    private static string TraduireErreur(MySqlException ex)
    {
        DatabaseSettings settings = AppDbContext.Settings;

        return ex.Number switch
        {
            ErreurAccesRefuse =>
                "Connexion refusée par MySQL : vérifiez User= et Password= dans " +
                $"{DatabaseSettings.NomFichier}.",
            ErreurBaseInconnue =>
                $"La base \"{settings.NomBase}\" n'existe pas sur le serveur " +
                $"{settings.Serveur}. Voir database/INSTALL_MYSQL.txt.",
            ErreurTableAbsente =>
                $"Les tables sont absentes de la base \"{settings.NomBase}\" : " +
                "exécutez database/schema.sql (voir database/INSTALL_MYSQL.txt).",
            ErreurDroitsTable =>
                "Votre utilisateur MySQL n'a pas les droits sur la base " +
                $"\"{settings.NomBase}\". Voir database/INSTALL_MYSQL.txt (GRANT).",
            (int)MySqlErrorCode.UnableToConnectToHost =>
                $"Serveur de données introuvable ({settings.Serveur}), vérifiez " +
                "le réseau et que MySQL est démarré sur le PC hôte.",
            _ => $"Erreur MySQL {ex.Number} : {ex.Message}"
        };
    }
}
