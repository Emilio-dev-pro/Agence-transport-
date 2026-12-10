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


-- =============================================================================
-- GÉOGRAPHIE ET TARIFS
-- =============================================================================

-- PosX / PosY : position en pixels sur l'image Assets/carte.png
-- (0, 0 = ville pas encore placée sur la carte)
CREATE TABLE IF NOT EXISTS Ville (
    Id    INT           NOT NULL AUTO_INCREMENT,
    Nom   VARCHAR(100)  NOT NULL,
    PosX  INT           NOT NULL DEFAULT 0,
    PosY  INT           NOT NULL DEFAULT 0,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Ville_Nom (Nom)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Liaison Ville de départ -> Ville d'arrivée.
-- (Les clés vers Ville sont en ON UPDATE RESTRICT : MySQL interdit un CHECK
-- sur une colonne dont la clé étrangère a une action CASCADE.)
CREATE TABLE IF NOT EXISTS Trajet (
    Id              INT            NOT NULL AUTO_INCREMENT,
    VilleDepartId   INT            NOT NULL,
    VilleArriveeId  INT            NOT NULL,
    DistanceKm      DECIMAL(8,2)   NOT NULL,
    DureeMinutes    INT            NOT NULL,
    Actif           TINYINT(1)     NOT NULL DEFAULT 1,
    PRIMARY KEY (Id),
    CONSTRAINT FK_Trajet_VilleDepart FOREIGN KEY (VilleDepartId)
        REFERENCES Ville (Id) ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT FK_Trajet_VilleArrivee FOREIGN KEY (VilleArriveeId)
        REFERENCES Ville (Id) ON DELETE RESTRICT ON UPDATE RESTRICT,
    CONSTRAINT CK_Trajet_VillesDifferentes CHECK (VilleDepartId <> VilleArriveeId),
    CONSTRAINT CK_Trajet_DistancePositive  CHECK (DistanceKm > 0),
    CONSTRAINT CK_Trajet_DureePositive     CHECK (DureeMinutes > 0)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Arrêts intermédiaires d'un trajet, dans l'ordre (1, 2, 3...). Les villes de
-- départ et d'arrivée du trajet ne sont pas des arrêts.
CREATE TABLE IF NOT EXISTS ArretTrajet (
    Id                      INT           NOT NULL AUTO_INCREMENT,
    TrajetId                INT           NOT NULL,
    VilleId                 INT           NOT NULL,
    Ordre                   INT           NOT NULL,
    DistanceDepuisDepartKm  DECIMAL(8,2)  NOT NULL,
    MinutesDepuisDepart     INT           NOT NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_ArretTrajet_TrajetOrdre (TrajetId, Ordre),
    KEY IX_ArretTrajet_VilleId (VilleId),
    CONSTRAINT FK_ArretTrajet_Trajet FOREIGN KEY (TrajetId)
        REFERENCES Trajet (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_ArretTrajet_Ville FOREIGN KEY (VilleId)
        REFERENCES Ville (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT CK_ArretTrajet_OrdrePositif CHECK (Ordre > 0)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Prix TTC d'un trajet pour un type de bus : un seul tarif par couple
-- (trajet, type). Le prix est copié dans le voyage à sa création.
CREATE TABLE IF NOT EXISTS Tarif (
    Id        INT            NOT NULL AUTO_INCREMENT,
    TrajetId  INT            NOT NULL,
    TypeBus   ENUM('Economy', 'Comfort', 'Premium') NOT NULL,
    Prix      DECIMAL(12,2)  NOT NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Tarif_TrajetType (TrajetId, TypeBus),
    CONSTRAINT FK_Tarif_Trajet FOREIGN KEY (TrajetId)
        REFERENCES Trajet (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT CK_Tarif_PrixPositif CHECK (Prix > 0)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;


-- =============================================================================
-- FLOTTE ET VOYAGES
-- =============================================================================

-- Sièges numérotés de 1 à Capacite. Statut enregistré : Disponible ou
-- EnMaintenance seulement ("en voyage" se déduit des voyages EnCours).
CREATE TABLE IF NOT EXISTS Bus (
    Id               INT          NOT NULL AUTO_INCREMENT,
    Immatriculation  VARCHAR(20)  NOT NULL,
    Type             ENUM('Economy', 'Comfort', 'Premium') NOT NULL,
    Capacite         INT          NOT NULL,
    Statut           ENUM('Disponible', 'EnMaintenance') NOT NULL
                                  DEFAULT 'Disponible',
    Actif            TINYINT(1)   NOT NULL DEFAULT 1,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Bus_Immatriculation (Immatriculation),
    CONSTRAINT CK_Bus_CapacitePositive CHECK (Capacite > 0)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Un trajet à une date/heure, avec un bus et un chauffeur. PrixUnitaire est
-- copié depuis Tarif à la création et ne change plus. Les règles de conflit
-- (bus / chauffeur déjà pris, maintenance, permis expiré) sont vérifiées par
-- VoyageService ; les index ci-dessous accélèrent ces recherches.
CREATE TABLE IF NOT EXISTS Voyage (
    Id                      INT            NOT NULL AUTO_INCREMENT,
    TrajetId                INT            NOT NULL,
    BusId                   INT            NOT NULL,
    ChauffeurId             INT            NOT NULL,
    DateHeureDepart         DATETIME       NOT NULL,
    DateHeureArriveePrevue  DATETIME       NOT NULL,
    PrixUnitaire            DECIMAL(12,2)  NOT NULL,
    Statut                  ENUM('Planifie', 'EnCours', 'Termine', 'Annule')
                                           NOT NULL DEFAULT 'Planifie',
    PRIMARY KEY (Id),
    KEY IX_Voyage_DateHeureDepart (DateHeureDepart),
    KEY IX_Voyage_BusDepart (BusId, DateHeureDepart),
    KEY IX_Voyage_ChauffeurDepart (ChauffeurId, DateHeureDepart),
    CONSTRAINT FK_Voyage_Trajet FOREIGN KEY (TrajetId)
        REFERENCES Trajet (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Voyage_Bus FOREIGN KEY (BusId)
        REFERENCES Bus (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Voyage_Chauffeur FOREIGN KEY (ChauffeurId)
        REFERENCES Chauffeur (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT CK_Voyage_ArriveeApresDepart
        CHECK (DateHeureArriveePrevue > DateHeureDepart),
    CONSTRAINT CK_Voyage_PrixPositif CHECK (PrixUnitaire > 0)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;
