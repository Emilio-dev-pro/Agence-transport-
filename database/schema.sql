-- =============================================================================
-- Propriétaire : Membre 1
-- schema.sql : crée TOUTES les tables de l'application (section 7 du plan).
-- C'est la RÉFÉRENCE du schéma : EF Core sert uniquement à lire/écrire.
--
-- Utilisation : le script s'exécute dans la base SÉLECTIONNÉE, pour pouvoir
-- créer à l'identique "agence_bus" et "agence_bus_test" :
--     mysql -u root -p agence_bus      < schema.sql
--     mysql -u root -p agence_bus_test < schema.sql
-- (Dans MySQL Workbench : double-cliquer sur la base, puis exécuter.)
--
-- Le script ne supprime RIEN (CREATE TABLE IF NOT EXISTS). Pour repartir de
-- zéro sur la base de test, voir database/INSTALL_MYSQL.txt.
--
-- Conventions :
--   * InnoDB, utf8mb4 (accents et caractères spéciaux)
--   * montants en DECIMAL(12,2), dates en DATETIME
--   * les énumérations sont stockées en ENUM avec EXACTEMENT les noms des enums
--     C# (AgenceBus.Core/Enums) : les deux doivent toujours correspondre
--   * clés étrangères en RESTRICT : rien n'est supprimé quand il a servi, on
--     change son état (Actif, Statut)
-- =============================================================================

SET NAMES utf8mb4;


-- =============================================================================
-- PERSONNEL ET COMPTES
-- =============================================================================

-- Fiche de toute personne de l'agence (admin, caissiers, chauffeurs)
CREATE TABLE IF NOT EXISTS Personnel (
    Id            INT           NOT NULL AUTO_INCREMENT,
    Nom           VARCHAR(100)  NOT NULL,
    Prenom        VARCHAR(100)  NOT NULL,
    Telephone     VARCHAR(30)   NOT NULL,
    Poste         ENUM('Admin', 'CaissierReservation', 'CaissierPaiement',
                       'Chauffeur') NOT NULL,
    DateEmbauche  DATETIME      NOT NULL,
    Actif         TINYINT(1)    NOT NULL DEFAULT 1,
    PRIMARY KEY (Id)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Compte de connexion d'une personne du personnel (les chauffeurs n'en ont
-- pas). Un seul compte par personne. Mot de passe haché avec BCrypt.
CREATE TABLE IF NOT EXISTS Utilisateur (
    Id              INT           NOT NULL AUTO_INCREMENT,
    PersonnelId     INT           NOT NULL,
    NomUtilisateur  VARCHAR(50)   NOT NULL,
    MotDePasseHash  VARCHAR(100)  NOT NULL,
    Role            ENUM('Admin', 'CaissierReservation', 'CaissierPaiement')
                                  NOT NULL,
    Actif           TINYINT(1)    NOT NULL DEFAULT 1,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Utilisateur_NomUtilisateur (NomUtilisateur),
    UNIQUE KEY UQ_Utilisateur_PersonnelId (PersonnelId),
    CONSTRAINT FK_Utilisateur_Personnel FOREIGN KEY (PersonnelId)
        REFERENCES Personnel (Id) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Informations de conduite d'une personne du personnel. "En voyage" n'est pas
-- stocké : il se déduit des voyages EnCours.
CREATE TABLE IF NOT EXISTS Chauffeur (
    Id                    INT          NOT NULL AUTO_INCREMENT,
    PersonnelId           INT          NOT NULL,
    NumeroPermis          VARCHAR(50)  NOT NULL,
    DateExpirationPermis  DATETIME     NOT NULL,
    Statut                ENUM('Actif', 'Indisponible') NOT NULL
                                       DEFAULT 'Actif',
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Chauffeur_PersonnelId (PersonnelId),
    UNIQUE KEY UQ_Chauffeur_NumeroPermis (NumeroPermis),
    CONSTRAINT FK_Chauffeur_Personnel FOREIGN KEY (PersonnelId)
        REFERENCES Personnel (Id) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;
