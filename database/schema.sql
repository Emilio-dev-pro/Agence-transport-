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


-- =============================================================================
-- CLIENTS ET RÉSERVATIONS
-- =============================================================================

-- La personne qui réserve et paie (peut aussi être l'un des passagers).
-- Pas d'unicité sur la CNI : une faute de frappe ne doit pas bloquer une
-- vente. Les index servent à la recherche par le caissier.
CREATE TABLE IF NOT EXISTS Client (
    Id          INT           NOT NULL AUTO_INCREMENT,
    NomComplet  VARCHAR(150)  NOT NULL,
    Telephone   VARCHAR(30)   NOT NULL,
    NumeroCNI   VARCHAR(50)   NOT NULL,
    PRIMARY KEY (Id),
    KEY IX_Client_NumeroCNI (NumeroCNI),
    KEY IX_Client_Telephone (Telephone),
    KEY IX_Client_NomComplet (NomComplet)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- UN voyage, UN client, un ou plusieurs passagers. Reference = RES-AAAA-NNNN.
-- UtilisateurId = caissier de réservation. DateExpiration = limite de
-- paiement (l'index (Statut, DateExpiration) sert à ExpirationService).
-- UQ_Reservation_IdVoyage n'ajoute aucune contrainte réelle (Id est déjà
-- unique) : il permet à Passager de vérifier que son VoyageId est bien celui
-- de sa réservation (clé étrangère composée plus bas).
CREATE TABLE IF NOT EXISTS Reservation (
    Id              INT            NOT NULL AUTO_INCREMENT,
    Reference       VARCHAR(20)    NOT NULL,
    ClientId        INT            NOT NULL,
    VoyageId        INT            NOT NULL,
    NbPassagers     INT            NOT NULL,
    MontantTotal    DECIMAL(12,2)  NOT NULL,
    Statut          ENUM('EnAttentePaiement', 'Payee', 'Annulee', 'Expiree')
                                   NOT NULL DEFAULT 'EnAttentePaiement',
    UtilisateurId   INT            NOT NULL,
    DateCreation    DATETIME       NOT NULL,
    DateExpiration  DATETIME       NOT NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Reservation_Reference (Reference),
    UNIQUE KEY UQ_Reservation_IdVoyage (Id, VoyageId),
    KEY IX_Reservation_StatutExpiration (Statut, DateExpiration),
    CONSTRAINT FK_Reservation_Client FOREIGN KEY (ClientId)
        REFERENCES Client (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Reservation_Voyage FOREIGN KEY (VoyageId)
        REFERENCES Voyage (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Reservation_Utilisateur FOREIGN KEY (UtilisateurId)
        REFERENCES Utilisateur (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT CK_Reservation_NbPassagers CHECK (NbPassagers > 0),
    CONSTRAINT CK_Reservation_Montant CHECK (MontantTotal >= 0)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Une personne qui voyage, avec SON siège.
--
-- PROTECTION CONTRE LA DOUBLE VENTE D'UN SIÈGE :
--   UNIQUE (VoyageId, SiegeOccupe)
--   * réservation active  : SiegeOccupe = NumeroSiege -> siège bloqué
--   * annulée ou expirée  : SiegeOccupe = NULL        -> siège libéré
--   MySQL accepte plusieurs NULL dans un index unique. Si deux caissiers
--   valident le même siège en même temps, la base refuse le second
--   (erreur 1062) et l'application affiche "Ce siège vient d'être réservé,
--   choisissez-en un autre".
-- NumeroSiege garde toujours le siège d'origine (historique). La vérification
-- "siège <= capacité du bus" est faite par ReservationService.
CREATE TABLE IF NOT EXISTS Passager (
    Id             INT           NOT NULL AUTO_INCREMENT,
    ReservationId  INT           NOT NULL,
    VoyageId       INT           NOT NULL,
    NomComplet     VARCHAR(150)  NOT NULL,
    Telephone      VARCHAR(30)   NOT NULL,
    NumeroCNI      VARCHAR(50)   NOT NULL,
    NumeroSiege    INT           NOT NULL,
    SiegeOccupe    INT           NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Passager_VoyageSiege (VoyageId, SiegeOccupe),
    KEY IX_Passager_Reservation (ReservationId, VoyageId),
    CONSTRAINT FK_Passager_Reservation FOREIGN KEY (ReservationId, VoyageId)
        REFERENCES Reservation (Id, VoyageId)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Passager_Voyage FOREIGN KEY (VoyageId)
        REFERENCES Voyage (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT CK_Passager_SiegePositif CHECK (NumeroSiege > 0),
    CONSTRAINT CK_Passager_SiegeOccupe
        CHECK (SiegeOccupe IS NULL OR SiegeOccupe = NumeroSiege)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;


-- =============================================================================
-- FACTURES, PAIEMENTS, REÇUS
-- =============================================================================

-- Émise par le caissier de réservation avec la réservation (une seule par
-- réservation). Numero = FAC-AAAA-NNNN. Jamais modifiée : en cas d'erreur,
-- Statut = 'Annulee'. Les tarifs sont TTC : MontantHT et MontantTaxe en sont
-- déduits avec TauxTaxe (en %), et HT + taxe = TTC exactement.
-- ContenuPdf peut être NULL le temps de générer le PDF dans la transaction.
-- UQ_Facture_IdReservation : sert à la clé étrangère composée de Paiement.
CREATE TABLE IF NOT EXISTS Facture (
    Id             INT            NOT NULL AUTO_INCREMENT,
    Numero         VARCHAR(20)    NOT NULL,
    ReservationId  INT            NOT NULL,
    UtilisateurId  INT            NOT NULL,
    DateEmission   DATETIME       NOT NULL,
    MontantHT      DECIMAL(12,2)  NOT NULL,
    TauxTaxe       DECIMAL(5,2)   NOT NULL DEFAULT 0,
    MontantTaxe    DECIMAL(12,2)  NOT NULL DEFAULT 0,
    MontantTTC     DECIMAL(12,2)  NOT NULL,
    Statut         ENUM('Emise', 'Annulee') NOT NULL DEFAULT 'Emise',
    ContenuPdf     LONGBLOB       NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Facture_Numero (Numero),
    UNIQUE KEY UQ_Facture_ReservationId (ReservationId),
    UNIQUE KEY UQ_Facture_IdReservation (Id, ReservationId),
    CONSTRAINT FK_Facture_Reservation FOREIGN KEY (ReservationId)
        REFERENCES Reservation (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Facture_Utilisateur FOREIGN KEY (UtilisateurId)
        REFERENCES Utilisateur (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT CK_Facture_TauxTaxe CHECK (TauxTaxe >= 0 AND TauxTaxe <= 100),
    CONSTRAINT CK_Facture_Montants
        CHECK (MontantHT >= 0 AND MontantTaxe >= 0
               AND MontantTTC = MontantHT + MontantTaxe)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Paiement COMPLET d'une réservation : un seul par réservation. La clé
-- étrangère composée (FactureId, ReservationId) garantit que la facture payée
-- est bien celle de la réservation. Mobile Money exige une référence de
-- transaction. "Montant = total de la facture" est vérifié par
-- PaiementService.
CREATE TABLE IF NOT EXISTS Paiement (
    Id                    INT            NOT NULL AUTO_INCREMENT,
    ReservationId         INT            NOT NULL,
    FactureId             INT            NOT NULL,
    UtilisateurId         INT            NOT NULL,
    Montant               DECIMAL(12,2)  NOT NULL,
    Mode                  ENUM('Especes', 'MobileMoney') NOT NULL,
    ReferenceTransaction  VARCHAR(100)   NULL,
    DatePaiement          DATETIME       NOT NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Paiement_ReservationId (ReservationId),
    KEY IX_Paiement_FactureReservation (FactureId, ReservationId),
    KEY IX_Paiement_UtilisateurDate (UtilisateurId, DatePaiement),
    CONSTRAINT FK_Paiement_Reservation FOREIGN KEY (ReservationId)
        REFERENCES Reservation (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Paiement_Facture FOREIGN KEY (FactureId, ReservationId)
        REFERENCES Facture (Id, ReservationId)
        ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Paiement_Utilisateur FOREIGN KEY (UtilisateurId)
        REFERENCES Utilisateur (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT CK_Paiement_MontantPositif CHECK (Montant > 0),
    CONSTRAINT CK_Paiement_ReferenceMobileMoney
        CHECK (Mode = 'Especes'
               OR (ReferenceTransaction IS NOT NULL
                   AND TRIM(ReferenceTransaction) <> ''))
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Preuve du paiement : un seul reçu par paiement. Numero = REC-AAAA-NNNN.
-- Jamais modifié. UtilisateurId = caissier de paiement.
CREATE TABLE IF NOT EXISTS Recu (
    Id             INT          NOT NULL AUTO_INCREMENT,
    Numero         VARCHAR(20)  NOT NULL,
    PaiementId     INT          NOT NULL,
    UtilisateurId  INT          NOT NULL,
    DateEmission   DATETIME     NOT NULL,
    ContenuPdf     LONGBLOB     NULL,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Recu_Numero (Numero),
    UNIQUE KEY UQ_Recu_PaiementId (PaiementId),
    CONSTRAINT FK_Recu_Paiement FOREIGN KEY (PaiementId)
        REFERENCES Paiement (Id) ON DELETE RESTRICT ON UPDATE CASCADE,
    CONSTRAINT FK_Recu_Utilisateur FOREIGN KEY (UtilisateurId)
        REFERENCES Utilisateur (Id) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;


-- =============================================================================
-- SYSTÈME
-- =============================================================================

-- Dernier numéro utilisé par type et par année (RES / FAC / REC-AAAA-NNNN).
-- NumberingService lit la ligne avec SELECT ... FOR UPDATE dans la
-- transaction en cours : un second caissier attend la fin de la première
-- transaction, donc jamais deux numéros identiques ni de trou.
CREATE TABLE IF NOT EXISTS Compteur (
    Id              INT  NOT NULL AUTO_INCREMENT,
    Type            ENUM('Reservation', 'Facture', 'Recu') NOT NULL,
    Annee           INT  NOT NULL,
    DerniereValeur  INT  NOT NULL DEFAULT 0,
    PRIMARY KEY (Id),
    UNIQUE KEY UQ_Compteur_TypeAnnee (Type, Annee),
    CONSTRAINT CK_Compteur_Valeur CHECK (DerniereValeur >= 0)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Qui a fait quoi, quand (écrit par JournalService.Enregistrer).
-- UtilisateurId NULL = action automatique (ex. expiration par le minuteur).
CREATE TABLE IF NOT EXISTS JournalActivite (
    Id             INT          NOT NULL AUTO_INCREMENT,
    UtilisateurId  INT          NULL,
    Action         VARCHAR(50)  NOT NULL,
    Entite         VARCHAR(50)  NOT NULL,
    EntiteId       INT          NULL,
    DateAction     DATETIME     NOT NULL,
    Details        TEXT         NULL,
    PRIMARY KEY (Id),
    KEY IX_JournalActivite_DateAction (DateAction),
    KEY IX_JournalActivite_UtilisateurDate (UtilisateurId, DateAction),
    KEY IX_JournalActivite_Entite (Entite, EntiteId),
    CONSTRAINT FK_JournalActivite_Utilisateur FOREIGN KEY (UtilisateurId)
        REFERENCES Utilisateur (Id) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;

-- Réglages de l'agence, partagés par tous les PC. UNE seule ligne (Id = 1),
-- créée par DbInitializer au premier démarrage (valeurs remplies par seed.sql
-- ou dans l'écran Paramètres). TauxTaxe en %. Délais par défaut du plan :
-- expiration 2 h avant le départ, 30 min en dernière minute, 2 h entre deux
-- voyages d'un même bus / chauffeur.
CREATE TABLE IF NOT EXISTS ParametreAgence (
    Id                                INT           NOT NULL,
    NomAgence                         VARCHAR(150)  NOT NULL DEFAULT '',
    Adresse                           VARCHAR(255)  NOT NULL DEFAULT '',
    Telephone                         VARCHAR(50)   NOT NULL DEFAULT '',
    Email                             VARCHAR(150)  NOT NULL DEFAULT '',
    NumeroContribuable                VARCHAR(50)   NOT NULL DEFAULT '',
    RegistreCommerce                  VARCHAR(50)   NOT NULL DEFAULT '',
    Logo                              LONGBLOB      NULL,
    Devise                            VARCHAR(10)   NOT NULL DEFAULT 'FCFA',
    TauxTaxe                          DECIMAL(5,2)  NOT NULL DEFAULT 0,
    DelaiExpirationAvantDepartHeures  INT           NOT NULL DEFAULT 2,
    DelaiDernierMinuteMinutes         INT           NOT NULL DEFAULT 30,
    MargeEntreVoyagesHeures           INT           NOT NULL DEFAULT 2,
    ConditionsGenerales               VARCHAR(4000) NOT NULL DEFAULT '',
    PRIMARY KEY (Id),
    CONSTRAINT CK_ParametreAgence_UneSeuleLigne CHECK (Id = 1),
    CONSTRAINT CK_ParametreAgence_TauxTaxe CHECK (TauxTaxe >= 0 AND TauxTaxe <= 100),
    CONSTRAINT CK_ParametreAgence_Delais
        CHECK (DelaiExpirationAvantDepartHeures >= 0
               AND DelaiDernierMinuteMinutes > 0
               AND MargeEntreVoyagesHeures >= 0)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_unicode_ci;
