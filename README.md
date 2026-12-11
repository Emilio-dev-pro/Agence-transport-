# Agence-transport-
================================================================================
  APPLICATION DE GESTION D'UNE AGENCE DE VOYAGE EN BUS - PLAN DU PROJET
================================================================================
Équipe de 4 membres | Langage : C# (tout, y compris l'interface graphique)
Hébergement du code : GitHub | Base de données : MySQL en réseau local
À lire en entier par chaque membre avant d'écrire la moindre ligne de code.


TABLE DES MATIÈRES
  1. Présentation de l'application
  2. Technologies
  3. Architecture et base de données partagée
  4. Rôles et droits
  5. Fonctionnalités par priorité
  6. Règles de gestion
  7. Base de données (toutes les tables)
  8. Contrat entre les services (méthodes à respecter)
  9. Documents PDF
 10. La carte (simulation)
 11. Écrans de l'application
 12. Structure du projet et rôle de chaque fichier
 13. Répartition du travail
 14. Workflow Git (IMPORTANT)
 15. Plan de travail (phases)
 16. Conventions de code
 17. Livrables

--------------------------------------------------------------------------------
DÉMARRAGE RAPIDE (installation et lancement)
--------------------------------------------------------------------------------
  Prérequis : Windows, SDK .NET 10, MySQL Server 8.4 (sur le PC hôte).

  1. Base de données (une fois, sur le PC hôte ; détails dans
     database/INSTALL_MYSQL.txt) :
         mysql -u root -p -e "CREATE DATABASE agence_bus CHARACTER SET utf8mb4
               COLLATE utf8mb4_unicode_ci"
         mysql -u root -p agence_bus < database/schema.sql
         mysql -u root -p agence_bus < database/seed.sql
  2. Connexion (sur chaque PC) : copier AgenceBus.App/appsettings.example.json
     en AgenceBus.App/appsettings.local.json et y mettre l'adresse du PC hôte,
     le port, l'utilisateur MySQL et son mot de passe. Ce fichier n'est jamais
     envoyé sur GitHub.
  3. Lancer l'application depuis la racine du dépôt :
         dotnet run --project AgenceBus.App
  4. Se connecter. Au premier lancement, l'application crée les comptes :
         admin / Admin@2026          (administrateur)
         caissier1 / Caisse1@2026    (caissier de réservation)
         caissier2 / Caisse2@2026    (caissier de paiement)
     Changer ces mots de passe (bouton « Mot de passe » en haut à droite).
  5. Sauvegarde (PC hôte) : double-cliquer sur database/backup.bat, ou
         database\backup.bat 192.168.1.10 membre4 agence_bus 3306
     Le fichier daté est créé dans database/backups/ (ignoré par Git).

  Mode d'emploi des écrans : docs/MANUEL_UTILISATEUR.md.
  Tests à dérouler avant la présentation : docs/PLAN_DE_TEST.md.


================================================================================
1. PRÉSENTATION DE L'APPLICATION
================================================================================
C'est une application de bureau (Windows) de GESTION pour une agence de
voyage qui ne fait QUE des voyages en BUS. Elle est utilisée uniquement par le
personnel de l'agence. Il n'y a PAS d'espace client : le client ne se sert
jamais de l'application. Quand un client veut voyager, c'est un caissier qui
saisit ses informations.

Ce que l'application gère :
  - Les VILLES, les TRAJETS (avec leurs arrêts) et les TARIFS
  - Les BUS (type Economy / Comfort / Premium, taille 70 ou 50 places...)
  - Le PERSONNEL : administrateur, deux types de caissiers, chauffeurs
  - Les VOYAGES : un trajet, à une date et une heure, avec un bus et un
    chauffeur
  - Les RÉSERVATIONS des clients, avec choix des sièges sur un plan du bus
  - Les FACTURES et les REÇUS (documents PDF)
  - Des statistiques, des rapports et une CARTE de simulation du trajet

Le personnel et leurs tâches :
  - ADMINISTRATEUR : configure tout (villes, trajets, tarifs, bus, chauffeurs,
    personnel, voyages), voit les voyages (trajet + chauffeur + bus), consulte
    les statistiques et les rapports.
  - CAISSIER DE RÉSERVATION (caissier 1) : le client vient réserver un voyage.
    Le caissier saisit les informations, choisit les sièges et GÉNÈRE LA
    FACTURE.
  - CAISSIER DE PAIEMENT (caissier 2) : le client vient payer sa réservation.
    Le caissier retrouve la réservation, enregistre le paiement et GÉNÈRE LE
    REÇU.
  - CHAUFFEUR : n'utilise pas l'application. C'est une fiche gérée par
    l'administrateur, liée à un voyage précis sur un bus précis.

Histoire typique :
  1. Un client se présente au guichet de réservation. Le caissier 1 cherche le
     voyage voulu, choisit les sièges, saisit les informations du client et de
     chaque passager, puis valide. La facture est générée (PDF) et remise au
     client.
  2. Le client va au guichet de paiement avec sa facture. Le caissier 2 retrouve
     la réservation, encaisse le montant et génère le reçu (PDF).
  3. Avant le départ, la liste des passagers du voyage est imprimée pour le
     chauffeur.

IMPORTANT (consigne du professeur) : toutes les données sont enregistrées dans
UNE base de données commune. Si un membre saisit une donnée dans son
application, les trois autres la voient. Rien ne doit être en ligne : tout
fonctionne en réseau local, sans internet à l'exécution.

Hors périmètre (volontairement, pour rester simple) : paiement en plusieurs
fois, aller-retour dans une même réservation, paiement en ligne, SMS/e-mail,
bagages payants, historique de maintenance des bus, suivi GPS, vraie carte,
plusieurs agences, gestion des remboursements.


================================================================================
2. TECHNOLOGIES
================================================================================
  - Langage ............. C#, la MÊME version de .NET (LTS) sur tous les PC
                          (.NET 10 LTS recommandé, ou celle exigée par le
                          professeur)
  - Interface ........... WPF, avec une architecture MVVM simple
  - Base de données ..... MySQL 8.x (un seul serveur sur le réseau local)
  - Accès aux données ... Entity Framework Core + Pomelo.EntityFrameworkCore.
                          MySql. Le script database/schema.sql est la RÉFÉRENCE
                          du schéma ; EF Core sert uniquement à lire/écrire.
  - PDF ................. QuestPDF (licence Community à déclarer dans le code)
  - Mots de passe ....... BCrypt.Net-Next
  - Outils .............. Visual Studio (charge de travail "Développement
                          Desktop .NET"), Git, GitHub, MySQL Workbench
                          (facultatif)

Paquets NuGet (n'installez que ce qui concerne vos fichiers) :
  Microsoft.EntityFrameworkCore, Pomelo.EntityFrameworkCore.MySql, QuestPDF,
  BCrypt.Net-Next.

Remarque : l'application n'utilise aucun service en ligne à l'exécution.
Internet sert seulement à télécharger les paquets NuGet pendant le
développement.


================================================================================
3. ARCHITECTURE ET BASE DE DONNÉES PARTAGÉE
================================================================================

   [PC membre 1]    [PC membre 2]    [PC membre 3]    [PC membre 4]
   Application      Application      Application      Application
   WPF              WPF              WPF              WPF
        \               |                |               /
         \______________|________________|______________/
                              |  réseau local (port 3306)
                              v
                  [PC hôte : serveur MySQL]
                  base "agence_bus" (toutes les données)

Principes :
  1. Chaque copie de l'application se connecte DIRECTEMENT à MySQL. Il n'y a
     pas de serveur intermédiaire.
  2. Une solution, deux projets :
       - AgenceBus.Core : tout ce qui n'est pas graphique (modèles, accès à la
         base, services, PDF).
       - AgenceBus.App  : tout l'interface WPF (vues, ViewModels, styles).
     L'interface n'écrit JAMAIS de SQL : elle appelle uniquement les services.
  3. Le PC hôte doit être allumé et accessible quand l'équipe travaille.
     Installez MySQL Server sur ce PC, activez l'accès réseau (bind-address =
     0.0.0.0), créez la base, exécutez schema.sql puis seed.sql, créez un
     utilisateur MySQL par membre (par exemple membre1..membre4) avec tous les
     droits sur la base "agence_bus", ouvrez le port 3306 dans le pare-feu
     Windows (réseau privé) et donnez au PC hôte une adresse IP fixe.
     Le guide pas à pas est dans database/INSTALL_MYSQL.txt (membre 1).
  4. Chaque membre configure SA connexion dans le fichier local
     appsettings.local.json (ignoré par Git, jamais publié) :
         { "ConnectionStrings": { "AgenceBus":
           "Server=192.168.1.10;Port=3306;Database=agence_bus;
            User=membre1;Password=***;" } }
     Le fichier appsettings.example.json (dans Git) sert de modèle.
  5. Deux bases sur le serveur : "agence_bus" (données communes, démo et
     présentation finale) et "agence_bus_test" (pour casser, expérimenter et
     recréer avec schema.sql + seed.sql sans gêner les autres).
  6. "Temps réel" : quand un membre enregistre quelque chose, les autres le
     voient au prochain rafraîchissement. Les écrans importants (plan des
     sièges, liste des réservations, liste des voyages, tableau de bord) se
     rafraîchissent automatiquement toutes les 5 secondes (minuteur) et ont un
     bouton "Actualiser".
  7. Deux caissiers ne doivent JAMAIS vendre le même siège. Protection :
     la création d'une réservation se fait dans une TRANSACTION, et la base
     contient une contrainte d'unicité (voyage, siège) ; si le siège vient
     d'être pris, la base refuse et l'application affiche : "Ce siège vient
     d'être réservé, choisissez-en un autre".
  8. Numéros séquentiels (réservation, facture, reçu) : générés dans une
     transaction avec verrouillage de la ligne du compteur, pour qu'il n'y ait
     jamais deux numéros identiques même si deux caissiers valident en même
     temps.
  9. Les PDF (factures, reçus) sont enregistrés DANS la base (colonne
     binaire). Ainsi, un reçu généré sur le PC A peut être réimprimé sur le
     PC B, et le document émis reste identique.
 10. Sauvegarde : le script database/backup.bat (mysqldump) est lancé
     régulièrement sur le PC hôte, et avant la présentation.


================================================================================
4. RÔLES ET DROITS
================================================================================
Il y a 3 rôles de connexion. Les menus affichés dépendent du rôle, et les
services vérifient aussi le rôle (pas seulement l'interface).

  Fonction                                  Admin   Caissier   Caissier
                                                    Réserv.    Paiement
  ----------------------------------------  -----   --------   --------
  Villes, trajets, arrêts, tarifs            OUI       -          -
  Bus et chauffeurs                          OUI       -          -
  Personnel et comptes utilisateurs          OUI       -          -
  Créer / modifier / annuler un voyage       OUI       -          -
  Consulter les voyages et la carte          OUI      OUI        OUI
  Créer une réservation + facture             -        OUI         -
  Annuler une réservation non payée          OUI      OUI         -
  Annuler une réservation payée              OUI       -          -
  Rechercher une réservation                 OUI      OUI        OUI
  Enregistrer un paiement + reçu              -         -         OUI
  Réimprimer facture                         OUI      OUI        OUI
  Réimprimer reçu                            OUI       -         OUI
  Liste des passagers d'un voyage (PDF)      OUI      OUI         -
  Tableau de bord et rapports                OUI       -          -
  Clôture de caisse                          OUI(tous) -        OUI(la sienne)
  Journal d'activité, paramètres agence      OUI       -          -

L'administrateur consulte tout mais ne crée ni réservation ni paiement
(séparation des tâches).


================================================================================
5. FONCTIONNALITÉS PAR PRIORITÉ
================================================================================
INDISPENSABLES
  - Connexion (nom d'utilisateur + mot de passe) avec rôles
  - Villes, trajets (avec arrêts intermédiaires), tarifs par type de bus
  - Bus : immatriculation, type (Economy / Comfort / Premium), taille
    (nombre de places, par exemple 70 ou 50), état
  - Chauffeurs : identité, numéro et date d'expiration du permis, état
  - Personnel : fiches et comptes de connexion (admin, caissier 1, caissier 2)
  - Voyages : trajet + date/heure + bus + chauffeur, avec contrôle des
    conflits (voir règles)
  - Vue admin d'un voyage : trajet, chauffeur, bus, places libres, carte
  - Plan des sièges visuel (selon la taille du bus)
  - Réservation (caissier 1) avec génération de la FACTURE PDF
  - Paiement (caissier 2) avec génération du REÇU PDF
  - Annulation et expiration automatique des réservations non payées
  - Toutes les données dans la base MySQL partagée

TRÈS RECOMMANDÉES (petit effort, grande valeur)
  - Liste des passagers d'un voyage en PDF (pour le chauffeur)
  - Clôture de caisse journalière par caissier (PDF)
  - Tableau de bord admin
  - Journal d'activité (qui a fait quoi, quand)
  - Recherche et filtres partout
  - Carte de simulation du trajet (section 10)

FACULTATIVES (si le temps le permet)
  - Billet imprimable par passager
  - Export Excel des rapports
  - Thème clair/sombre


================================================================================
6. RÈGLES DE GESTION
================================================================================
RÉSERVATION
  - Une réservation concerne UN voyage et UN client, avec un ou plusieurs
    passagers. Chaque passager a son propre siège.
  - Informations du client : nom complet, téléphone, numéro de carte
    d'identité (CNI). Informations de chaque passager : nom complet, téléphone,
    numéro de CNI, siège. Le client peut être l'un des passagers.
  - On ne peut réserver que pour un voyage "Planifié" dont le départ est dans
    le futur.
  - Montant total = prix unitaire du voyage x nombre de passagers.
  - Statuts d'une réservation : EnAttentePaiement -> Payee ; ou Annulee ;
    ou Expiree.
  - Valider la réservation : enregistre client, réservation, passagers et
    sièges, génère le numéro et la FACTURE, le tout dans une seule transaction.
    Tout ou rien.

PAIEMENT
  - Paiement COMPLET uniquement : le montant doit être égal au total de la
    facture. Pas de paiement partiel.
  - Un seul paiement et un seul reçu par réservation.
  - Modes : Espèces ou Mobile Money. Pour Mobile Money, la référence de la
    transaction est obligatoire.
  - On ne peut payer qu'une réservation "EnAttentePaiement" dont le voyage n'a
    pas encore quitté.
  - Après paiement, le statut devient "Payee" et le REÇU est généré.

EXPIRATION ET ANNULATION
  - Une réservation non payée expire automatiquement 2 HEURES AVANT LE DÉPART
    du voyage. Ses sièges sont alors libérés et sa facture marquée annulée.
  - Si la réservation est faite moins de 2 heures avant le départ, le délai de
    paiement est de 30 minutes après la création (paramètre modifiable).
  - L'expiration est exécutée par un minuteur de l'application (toutes les
    minutes) et au démarrage. L'opération est répétable sans danger : peu
    importe quelle copie de l'application l'exécute.
  - Annuler une réservation libère ses sièges. Les caissiers de réservation
    peuvent annuler une réservation non payée ; seule l'administrateur peut
    annuler une réservation payée (le remboursement éventuel se règle en dehors
    de l'application ; l'application garde tout l'historique).
  - Aucune donnée n'est supprimée définitivement quand elle a servi : on
    change son état (Actif/Inactif, Annulée...).

VOYAGES
  - Un voyage associe : un trajet, une date/heure de départ, une heure
    d'arrivée prévue (calculée avec la durée du trajet), un bus, un chauffeur.
  - Le prix unitaire du voyage est copié depuis le tarif (trajet + type du bus)
    au moment de la création. Si le tarif change plus tard, les voyages déjà
    créés ne changent pas.
  - Un bus ne peut pas être sur deux voyages dont les horaires se chevauchent
    (marge entre deux voyages : paramètre, 2 heures par défaut). Même règle
    pour un chauffeur.
  - Un bus "EnMaintenance" ne peut pas être affecté. Un chauffeur
    "Indisponible" ne peut pas être affecté. Un chauffeur dont le permis
    expire avant ou le jour du voyage ne peut pas être affecté.
  - Le nombre de sièges d'un voyage = la capacité du bus affecté. Changer de
    bus après des réservations est interdit (sauf si la nouvelle capacité est
    suffisante et que les numéros de sièges existent encore).
  - Statuts d'un voyage : Planifie -> EnCours -> Termine ; ou Annule. Les
    changements d'état sont faits par l'administrateur (boutons Départ /
    Arrivée / Annuler).
  - Annuler un voyage annule toutes ses réservations (remboursement géré
    hors application).
  - "En voyage" d'un bus ou d'un chauffeur se déduit des voyages EnCours. L'état
    enregistré du bus est seulement Disponible ou EnMaintenance ; celui du
    chauffeur Actif ou Indisponible.

BUS
  - Type : Economy, Comfort ou Premium. Taille : nombre de places (par exemple
    70 ou 50). Les sièges d'un bus sont numérotés de 1 à sa capacité.
  - Immatriculation unique.

NUMÉROTATION (séquentielle par année, sans trou, jamais réutilisée)
  Réservation ... RES-2026-0001
  Facture ....... FAC-2026-0001
  Reçu .......... REC-2026-0001
  Une facture ou un reçu émis n'est JAMAIS modifié. En cas d'erreur : annuler
  la réservation puis en créer une nouvelle.

SÉCURITÉ
  - Mots de passe stockés hachés avec BCrypt, jamais en clair.
  - Un compte administrateur par défaut est créé au premier démarrage si
    aucun utilisateur n'existe (changer son mot de passe tout de suite).
  - Chaque action importante est écrite dans le journal d'activité.
  - Les réglages de l'agence (nom, adresse, taux de taxe, délais...) sont dans
    la base (table ParametreAgence) pour que tous les membres aient les mêmes.


================================================================================
7. BASE DE DONNÉES (TOUTES LES TABLES)
================================================================================
Chaque entité du système est une table. Moteur InnoDB, jeu de caractères
utf8mb4, clés étrangères partout, montants en DECIMAL(12,2), dates en DATETIME.
Les noms sont en français, sans accents. Le script complet est database/
schema.sql (membre 1).

PERSONNEL ET COMPTES
  Personnel     (Id, Nom, Prenom, Telephone, Poste[Admin/CaissierReservation/
                 CaissierPaiement/Chauffeur], DateEmbauche, Actif)
  Utilisateur   (Id, PersonnelId, NomUtilisateur UNIQUE, MotDePasseHash,
                 Role[Admin/CaissierReservation/CaissierPaiement], Actif)
                 -> compte de connexion d'une personne du personnel (les
                 chauffeurs n'ont pas de compte)
  Chauffeur     (Id, PersonnelId UNIQUE, NumeroPermis, DateExpirationPermis,
                 Statut[Actif/Indisponible])

GÉOGRAPHIE ET TARIFS
  Ville         (Id, Nom UNIQUE, PosX, PosY)   <- position sur la carte
  Trajet        (Id, VilleDepartId, VilleArriveeId, DistanceKm, DureeMinutes,
                 Actif)
  ArretTrajet   (Id, TrajetId, VilleId, Ordre, DistanceDepuisDepartKm,
                 MinutesDepuisDepart)   <- arrêts intermédiaires, dans l'ordre
  Tarif         (Id, TrajetId, TypeBus[Economy/Comfort/Premium], Prix)
                 UNIQUE (TrajetId, TypeBus)

FLOTTE ET VOYAGES
  Bus           (Id, Immatriculation UNIQUE, Type[Economy/Comfort/Premium],
                 Capacite, Statut[Disponible/EnMaintenance], Actif)
  Voyage        (Id, TrajetId, BusId, ChauffeurId, DateHeureDepart,
                 DateHeureArriveePrevue, PrixUnitaire,
                 Statut[Planifie/EnCours/Termine/Annule])

CLIENTS ET RÉSERVATIONS
  Client        (Id, NomComplet, Telephone, NumeroCNI)
  Reservation   (Id, Reference UNIQUE, ClientId, VoyageId, NbPassagers,
                 MontantTotal, Statut[EnAttentePaiement/Payee/Annulee/
                 Expiree], UtilisateurId [caissier qui a réservé],
                 DateCreation, DateExpiration)
  Passager      (Id, ReservationId, VoyageId, NomComplet, Telephone,
                 NumeroCNI, NumeroSiege, SiegeOccupe)
                 UNIQUE (VoyageId, SiegeOccupe)
                 Astuce : SiegeOccupe = NumeroSiege tant que la réservation est
                 active, et NULL quand elle est annulée ou expirée. MySQL
                 accepte plusieurs NULL dans un index unique : le siège est
                 donc libéré, mais deux réservations actives ne peuvent jamais
                 avoir le même siège.

FACTURES, PAIEMENTS, REÇUS
  Facture       (Id, Numero UNIQUE, ReservationId, UtilisateurId [caissier 1],
                 DateEmission, MontantHT, TauxTaxe, MontantTaxe, MontantTTC,
                 Statut[Emise/Annulee], ContenuPdf LONGBLOB)
  Paiement      (Id, ReservationId UNIQUE, FactureId, UtilisateurId
                 [caissier 2], Montant, Mode[Especes/MobileMoney],
                 ReferenceTransaction nullable, DatePaiement)
  Recu          (Id, Numero UNIQUE, PaiementId UNIQUE, UtilisateurId,
                 DateEmission, ContenuPdf LONGBLOB)

SYSTÈME
  Compteur      (Id, Type[Reservation/Facture/Recu], Annee, DerniereValeur)
                 UNIQUE (Type, Annee)   <- pour la numérotation
  JournalActivite (Id, UtilisateurId, Action, Entite, EntiteId, DateAction,
                 Details)
  ParametreAgence (Id [une seule ligne], NomAgence, Adresse, Telephone, Email,
                 NumeroContribuable, RegistreCommerce, Logo LONGBLOB, Devise,
                 TauxTaxe, DelaiExpirationAvantDepartHeures,
                 DelaiDernierMinuteMinutes, MargeEntreVoyagesHeures,
                 ConditionsGenerales)

Relations principales :
  - Un Trajet a plusieurs Arrets et plusieurs Tarifs.
  - Un Voyage a un Trajet, un Bus et un Chauffeur ; il a plusieurs
    Reservations.
  - Une Reservation a un Client, plusieurs Passagers, une Facture et (une fois
    payée) un Paiement qui a un Recu.
  - Un Utilisateur appartient à une personne du Personnel.

Données de démonstration (database/seed.sql, membre 4) : villes avec positions,
trajets avec arrêts et tarifs, quelques bus (Economy 70 places, Comfort 50,
Premium 50...), chauffeurs, quelques voyages, paramètres de l'agence avec des
valeurs temporaires. Les comptes (admin et les deux caissiers de démonstration)
sont créés par le code (DbInitializer), car le mot de passe doit être haché.


================================================================================
8. CONTRAT ENTRE LES SERVICES (MÉTHODES À RESPECTER)
================================================================================
Les membres travaillent en parallèle : ces noms sont fixés dès le jour 1 pour
que l'interface (membre 3) et les services puissent s'emboîter. Les détails
des paramètres peuvent évoluer, mais prévenez toute l'équipe avant de changer
un nom.

MEMBRE 1
  SeatService
    ObtenirPlanSieges(voyageId)  -> liste de SiegeDto (numéro, occupé, nom du
                                    passager si occupé)
  ReservationService
    CreerReservation(ReservationRequest, utilisateurId) -> ReservationResult
        (crée client, réservation, passagers/sièges, numéro, puis appelle
         DocumentService.GenererFacture ; tout dans une transaction)
    AnnulerReservation(reservationId, utilisateurId)
    RechercherReservations(critères : référence, n° facture, téléphone, nom,
                           voyage, statut)
    ObtenirReservation(reservationId)
  PaiementService
    EnregistrerPaiement(reservationId, mode, referenceTransaction,
                        utilisateurId) -> PaiementResult
        (vérifie le montant, enregistre, passe la réservation à "Payee", puis
         appelle DocumentService.GenererRecu)
  ExpirationService
    ExpirerReservations()  -> nombre de réservations expirées
  NumberingService
    ProchainNumero(typeCompteur) -> "RES-2026-0001" (à appeler dans la
                                    transaction en cours)
  SessionManager
    Utilisateur courant, rôle, ouverture et fermeture de session

MEMBRE 2
  TrajetService : CRUD des trajets et de leurs arrêts
  TarifService  : CRUD des tarifs, ObtenirPrix(trajetId, typeBus)
  VoyageService
    CreerVoyage(...), ModifierVoyage(...), AnnulerVoyage(voyageId, ...)
    ChangerStatut(voyageId, statut)
    ListerVoyages(VoyageFilter)  -> VoyageListItemDto (trajet, bus, chauffeur,
                                    places libres...)
    BusDisponibles(dateDepart, dateArrivee)
    ChauffeursDisponibles(dateDepart, dateArrivee)
  DocumentService
    GenererFacture(reservationId, utilisateurId) -> Facture (PDF enregistré)
    GenererRecu(paiementId) -> Recu (PDF enregistré)
    GenererManifeste(voyageId) -> octets PDF (liste des passagers)
    GenererClotureCaisse(utilisateurId, date) -> octets PDF
    OuvrirPdf(octets) -> écrit un fichier temporaire et l'ouvre
  RapportService
    ObtenirTableauDeBord() -> DashboardStatsDto
    ObtenirRecettes(période, regroupement : jour/trajet/caissier)
  CarteService
    ObtenirPointsTrajet(trajetId) -> liste de PointTrajetDto (ville, X, Y,
                                     ordre, distance, minutes)

MEMBRE 4
  UtilisateurService
    Authentifier(nomUtilisateur, motDePasse) -> Utilisateur ou null
    HasherMotDePasse(motDePasse), CRUD des comptes, activer/désactiver
  PersonnelService, ChauffeurService, BusService, VilleService : CRUD +
    recherche
  ParametreService : lire et enregistrer les paramètres de l'agence
  JournalService
    Enregistrer(utilisateurId, action, entite, entiteId, details)
    Lister(filtres)
    (tous les membres appellent Enregistrer après les actions importantes)

MEMBRE 3 (interface)
  Appelle ces services depuis les ViewModels. Au début, il peut utiliser de
  fausses données en attendant les vrais services. Aucune règle de gestion
  dans l'interface : les services décident, l'interface affiche.


================================================================================
9. DOCUMENTS PDF
================================================================================
Tous les documents sont en français, générés avec QuestPDF par DocumentService
(membre 2), et enregistrés dans la base (facture, reçu) pour être réimprimés
depuis n'importe quel PC. On les ouvre dans le lecteur PDF de Windows pour
imprimer.

FACTURE (générée par le caissier 1 à la création de la réservation)
  - En-tête : logo, nom de l'agence, adresse, téléphone, e-mail, numéro de
    contribuable et registre de commerce (depuis ParametreAgence)
  - Titre "FACTURE", numéro (FAC-2026-0001), date et heure d'émission,
    référence de la réservation (RES-2026-0001)
  - Bloc client : nom complet, téléphone, CNI
  - Bloc voyage : trajet (Ville A -> Ville B), date et heure de départ, type de
    bus (Economy / Comfort / Premium)
  - Tableau : Désignation | Quantité | Prix unitaire | Total
      ex. : "Billet de bus Ville A - Ville B (Premium)" | 3 | ... | ...
  - Liste des passagers avec leur numéro de siège
  - Totaux : montant HT, taxe (si le taux est supérieur à 0), TOTAL TTC, devise
    bien indiquée. Les tarifs sont enregistrés TTC ; HT et taxe en sont
    déduits selon le taux.
  - Statut : "EN ATTENTE DE PAIEMENT" et "À payer avant le ..." (date
    d'expiration)
  - Émise par : nom du caissier de réservation
  - Pied de page : conditions générales (annulation, bagages, présentation de
    la pièce d'identité), message de remerciement

REÇU (généré par le caissier 2 au paiement)
  - Même en-tête et même bloc client
  - Titre "REÇU", numéro (REC-2026-0001), date et heure, référence de la
    réservation, numéro de la facture liée
  - Rappel du voyage : trajet, départ, type de bus, sièges
  - Mode de paiement (Espèces / Mobile Money + référence de la transaction)
  - MONTANT REÇU, total de la facture, reste à payer : 0
  - Encaissé par : nom du caissier de paiement ; zone de signature et de
    cachet
  - Message de remerciement

LISTE DES PASSAGERS (manifeste) d'un voyage
  - Trajet, date/heure, bus (immatriculation, type), chauffeur
  - Tableau : siège | nom | téléphone | statut de paiement (Payé / En attente)
  - Total de passagers

CLÔTURE DE CAISSE (caissier 2, par jour)
  - Date, nom du caissier, liste de ses paiements (heure, reçu, mode, montant)
  - Total espèces, total Mobile Money, total général


================================================================================
10. LA CARTE (SIMULATION)
================================================================================
Ce n'est PAS une carte fonctionnelle : c'est une simulation visuelle du
trajet, entièrement locale (aucune connexion internet).

Fonctionnement :
  1. Une image de carte du pays/de la région (fichier Assets/carte.png dans le
     projet, donc identique sur tous les PC) sert de fond.
  2. Chaque ville a une position (PosX, PosY, en pixels de l'image) enregistrée
     dans la base. Dans l'écran "Villes", l'administrateur place une ville en
     CLIQUANT sur la carte.
  3. Pour un trajet ou un voyage sélectionné, la carte trace une ligne qui
     passe par la ville de départ, les arrêts dans l'ordre, puis la ville
     d'arrivée. Chaque ville a un marqueur et son nom.
  4. Une icône de bus se déplace le long de la ligne (animation WPF sur un
     tracé). Sa position suit une barre de progression ou le statut du voyage
     (Planifié : au départ ; En cours : en mouvement ; Terminé : à l'arrivée).
  5. Un panneau latéral liste les arrêts avec distances et durées estimées.

Où elle apparaît : détail d'un voyage (admin), écran des trajets, écran des
villes (placement). Un affichage simple "ligne de métro" (arrêts alignés avec
distances) peut servir de solution de secours.

Responsabilités : le contrôle graphique (MapControl) et l'animation sont faits
par le membre 3 ; les données des points viennent de CarteService (membre 2).


================================================================================
11. ÉCRANS DE L'APPLICATION
================================================================================
Une seule fenêtre principale avec un menu à gauche qui change selon le rôle.

COMMUN
  - Écran de connexion (nom d'utilisateur, mot de passe)
  - Fenêtre principale, bouton Déconnexion, nom et rôle de l'utilisateur
  - Messages d'erreur clairs (par exemple si MySQL est inaccessible : "Serveur
    de données introuvable, vérifiez le réseau")

ADMINISTRATEUR
  - Tableau de bord : voyages du jour, taux d'occupation par voyage, recettes
    du jour et du mois (par trajet, par caissier), réservations en attente,
    prochains départs
  - Voyages : liste filtrable, création/modification, détail avec trajet,
    chauffeur, bus, places libres et carte, boutons Départ / Arrivée / Annuler
  - Trajets : arrêts et tarifs par type de bus
  - Villes : liste et placement sur la carte
  - Bus : liste, ajout/modification (type, taille)
  - Chauffeurs : liste, permis, état
  - Personnel et comptes : fiches, création de comptes, activer/désactiver
  - Réservations : consultation et annulation
  - Factures et reçus : consultation et réimpression
  - Rapports : recettes, clôtures de caisse de tous les caissiers
  - Journal d'activité
  - Paramètres de l'agence

CAISSIER DE RÉSERVATION
  - Voyages disponibles : recherche par trajet, date, type de bus
  - Nouvelle réservation : choix du voyage, plan des sièges, informations du
    client et des passagers, validation, génération et ouverture de la facture
  - Mes réservations : liste, annulation d'une réservation non payée
  - Factures : réimpression
  - Liste des passagers d'un voyage (PDF)

CAISSIER DE PAIEMENT
  - Rechercher une réservation (référence, numéro de facture, téléphone, nom)
  - Encaisser : affichage du détail et du montant, choix du mode, validation,
    génération et ouverture du reçu
  - Reçus : réimpression
  - Ma clôture de caisse (jour)


================================================================================
12. STRUCTURE DU PROJET ET RÔLE DE CHAQUE FICHIER
================================================================================
Propriétaire entre crochets : [M1] [M2] [M3] [M4] = Membre 1 à 4.

AgenceBus/
|-- AgenceBus.sln ................................ [M1] fichier de solution
|-- README.md .................................... [M4] installation, lancement,
|                                                      connexion à MySQL
|-- .gitignore ................................... [M1] ignore bin/, obj/, .vs/,
|                                                      appsettings.local.json,
|                                                      fichiers PDF de test
|
|-- database/
|     schema.sql ................................. [M1] crée TOUTES les tables,
|                                                      clés et contraintes
|     INSTALL_MYSQL.txt .......................... [M1] installer MySQL sur le
|                                                      PC hôte, créer base et
|                                                      utilisateurs, pare-feu
|     seed.sql ................................... [M4] données de démonstration
|     backup.bat ................................. [M4] sauvegarde (mysqldump)
|
|-- docs/ ........................................ [M4]
|     diagramme de cas d'utilisation, MCD/ER, diagramme de séquence
|     (réservation -> facture -> paiement -> reçu), plan de test, manuel
|     utilisateur
|
|-- AgenceBus.Core/ (bibliothèque : tout sauf l'interface graphique)
|   |-- AgenceBus.Core.csproj ..................... [M1]
|   |-- Enums/ ................................... [M1]
|   |     RoleUtilisateur.cs ..... Admin, CaissierReservation, CaissierPaiement
|   |     PostePersonnel.cs ...... Admin, CaissierReservation, CaissierPaiement,
|   |                              Chauffeur
|   |     TypeBus.cs ............. Economy, Comfort, Premium
|   |     StatutBus.cs ........... Disponible, EnMaintenance
|   |     StatutChauffeur.cs ..... Actif, Indisponible
|   |     StatutVoyage.cs ........ Planifie, EnCours, Termine, Annule
|   |     StatutReservation.cs ... EnAttentePaiement, Payee, Annulee, Expiree
|   |     StatutFacture.cs ....... Emise, Annulee
|   |     ModePaiement.cs ........ Especes, MobileMoney
|   |     TypeCompteur.cs ........ Reservation, Facture, Recu
|   |
|   |-- Models/ (une classe par table de la section 7) ............. [M1]
|   |     Personnel.cs, Utilisateur.cs, Chauffeur.cs, Ville.cs, Trajet.cs,
|   |     ArretTrajet.cs, Tarif.cs, Bus.cs, Voyage.cs, Client.cs,
|   |     Reservation.cs, Passager.cs, Facture.cs, Paiement.cs, Recu.cs,
|   |     Compteur.cs, JournalActivite.cs, ParametreAgence.cs
|   |
|   |-- Data/ .................................... [M1]
|   |     AppDbContext.cs ...... contexte EF Core : tables, relations, index
|   |     DatabaseSettings.cs .. lit appsettings.local.json (connexion MySQL)
|   |     DbInitializer.cs ..... au démarrage : crée l'admin par défaut s'il n'y
|   |                            a aucun utilisateur et la ligne de paramètres
|   |
|   |-- Session/
|   |     SessionManager.cs ..................... [M1] utilisateur connecté et
|   |                                                   son rôle
|   |
|   |-- Dtos/ (objets échangés entre interface et services)
|   |     ReservationDtos.cs .... ReservationRequest, PassagerRequest,
|   |                             ReservationResult, SiegeDto ......... [M1]
|   |     PaiementDtos.cs ....... PaiementResult ..................... [M1]
|   |     VoyageDtos.cs ......... VoyageFilter, VoyageListItemDto .... [M2]
|   |     RapportDtos.cs ........ DashboardStatsDto, ClotureCaisseDto [M2]
|   |     CarteDtos.cs .......... PointTrajetDto ..................... [M2]
|   |
|   |-- Services/ (la logique : le vrai travail)
|   |     NumberingService.cs ................... [M1] numéros RES/FAC/REC sans
|   |                                                   doublon (verrou)
|   |     SeatService.cs ........................ [M1] plan des sièges, siège
|   |                                                   libre ou occupé
|   |     ReservationService.cs ................. [M1] créer, annuler, chercher
|   |                                                   une réservation
|   |     PaiementService.cs ................... [M1] enregistrer un paiement,
|   |                                                   passer à "Payee"
|   |     ExpirationService.cs ................. [M1] libère les réservations
|   |                                                   non payées à l'échéance
|   |     TrajetService.cs ...................... [M2] trajets et arrêts
|   |     TarifService.cs ....................... [M2] tarifs par type de bus
|   |     VoyageService.cs ...................... [M2] création de voyage,
|   |                                                   règles de conflit bus /
|   |                                                   chauffeur, statuts
|   |     DocumentService.cs .................... [M2] fabrique et enregistre
|   |                                                   facture, reçu, manifeste,
|   |                                                   clôture
|   |     RapportService.cs ..................... [M2] tableau de bord, recettes
|   |     CarteService.cs ....................... [M2] points du trajet pour la
|   |                                                   carte
|   |     UtilisateurService.cs ................. [M4] connexion (BCrypt),
|   |                                                   comptes
|   |     PersonnelService.cs .................. [M4] fiches du personnel
|   |     ChauffeurService.cs ................... [M4] chauffeurs
|   |     BusService.cs ......................... [M4] bus
|   |     VilleService.cs ....................... [M4] villes et positions
|   |     ParametreService.cs ................... [M4] paramètres de l'agence
|   |     JournalService.cs ..................... [M4] journal d'activité
|   |
|   |-- Pdf/ (mises en page QuestPDF) ............ [M2]
|         FactureTemplate.cs, RecuTemplate.cs, ManifesteTemplate.cs,
|         ClotureCaisseTemplate.cs
|
|-- AgenceBus.App/ (application WPF : tout l'interface graphique)
    |-- AgenceBus.App.csproj ...................... [M1 crée, M3 gère ensuite]
    |-- appsettings.example.json .................. [M1] modèle de connexion
    |-- (appsettings.local.json ................... local à chacun, PAS dans Git)
    |-- App.xaml / App.xaml.cs .................... [M3] démarrage, styles
    |                                                   globaux, lance le
    |                                                   minuteur d'expiration
    |                                                   et DbInitializer
    |-- Assets/ ................................... [M3] carte.png, logo, icône
    |                                                   de bus, icônes
    |-- Styles/ ................................... [M3]
    |     Couleurs.xaml, Controles.xaml ........... un seul style pour tout
    |-- Helpers/ .................................. [M3]
    |     ViewModelBase.cs, RelayCommand.cs, convertisseurs (statut -> couleur),
    |     navigation, minuteur d'actualisation
    |-- Controls/ (contrôles réutilisables) ....... [M3]
    |     MapControl.xaml ......... la carte de simulation (section 10)
    |     SeatMapControl.xaml ..... le plan des sièges cliquable
    |-- ViewModels/ (logique d'écran, un par vue) . [M3]
    |     LoginViewModel, MainViewModel (menu selon le rôle)
    |     Admin/ : DashboardViewModel, VoyagesViewModel, VoyageDetailViewModel,
    |              TrajetsViewModel, VillesViewModel, BusViewModel,
    |              ChauffeursViewModel, PersonnelViewModel,
    |              ReservationsAdminViewModel, DocumentsViewModel,
    |              RapportsViewModel, JournalViewModel, ParametresViewModel
    |     Reservation/ : VoyagesDisponiblesViewModel,
    |              NouvelleReservationViewModel, MesReservationsViewModel
    |     Paiement/ : RechercheReservationViewModel, EncaissementViewModel,
    |              RecusViewModel, ClotureCaisseViewModel
    |-- Views/ (écrans XAML, même noms que les ViewModels) ........... [M3]
    |     LoginWindow.xaml ........ premier écran
    |     MainWindow.xaml ......... fenêtre principale avec menu à gauche
    |     Admin/ Reservation/ Paiement/ : une vue par ViewModel
    |     Dialogues : modification d'un voyage, d'un trajet, d'un bus, d'un
    |                 chauffeur, d'un membre du personnel...


================================================================================
13. RÉPARTITION DU TRAVAIL
================================================================================
Difficulté : Membres 1 et 2 = les parties les plus difficiles. Membre 3 =
TOUTE l'interface graphique (une seule personne pour la cohérence). Membre 4 =
la partie la plus légère.

--------------------------------------------------------------------------
MEMBRE 1 (difficile) - "Fondation et noyau réservation / paiement"
--------------------------------------------------------------------------
  Tâches :
   - Crée le dépôt, la solution et les projets, le .gitignore, puis pousse sur
     dev dès le jour 1 pour que tout le monde parte de la même base
   - Installe MySQL sur le PC hôte, crée les utilisateurs et écrit le guide
     d'installation
   - Écrit schema.sql (toutes les tables, clés, contraintes d'unicité) et tous
     les Models et Enums
   - Connexion à la base (AppDbContext, lecture de la configuration) et
     création de l'admin par défaut (DbInitializer)
   - Le cœur : plan des sièges, création de réservation en transaction,
     protection contre la double réservation, annulation, expiration
     automatique, paiement, numérotation sans doublon
   - Joue le rôle d'intégrateur : vérifie que dev compile et fonctionne après
     chaque fusion
  Fichiers :
   Projet : AgenceBus.sln, .gitignore, AgenceBus.Core.csproj,
            AgenceBus.App.csproj (création), appsettings.example.json
   Base : database/schema.sql, database/INSTALL_MYSQL.txt
   Core : Enums/*, Models/*, Data/AppDbContext.cs, Data/DatabaseSettings.cs,
          Data/DbInitializer.cs, Session/SessionManager.cs,
          Dtos/ReservationDtos.cs, Dtos/PaiementDtos.cs,
          Services/NumberingService.cs, Services/SeatService.cs,
          Services/ReservationService.cs, Services/PaiementService.cs,
          Services/ExpirationService.cs

--------------------------------------------------------------------------
MEMBRE 2 (difficile) - "Voyages, documents PDF, rapports, données de la carte"
--------------------------------------------------------------------------
  Tâches :
   - Trajets, arrêts et tarifs
   - Création des voyages avec toutes les règles : conflits d'horaires du bus
     et du chauffeur, bus en maintenance, permis expiré, changements de statut,
     annulation d'un voyage
   - Les documents PDF : facture, reçu, liste des passagers, clôture de caisse
   - Tableau de bord et rapports (requêtes de statistiques)
   - Les données de la carte (points du trajet)
  Fichiers :
   Core : Dtos/VoyageDtos.cs, Dtos/RapportDtos.cs, Dtos/CarteDtos.cs,
          Services/TrajetService.cs, Services/TarifService.cs,
          Services/VoyageService.cs, Services/DocumentService.cs,
          Services/RapportService.cs, Services/CarteService.cs,
          Pdf/FactureTemplate.cs, Pdf/RecuTemplate.cs,
          Pdf/ManifesteTemplate.cs, Pdf/ClotureCaisseTemplate.cs

--------------------------------------------------------------------------
MEMBRE 3 (volume important) - "Toute l'interface graphique"
--------------------------------------------------------------------------
  Tâches :
   - Tous les écrans des trois rôles, avec un style unique et cohérent
   - Écran de connexion, fenêtre principale, menus selon le rôle, navigation
   - Le plan des sièges cliquable (SeatMapControl) et la carte de simulation
     animée (MapControl)
   - Le rafraîchissement automatique (minuteur de 5 secondes), le minuteur
     d'expiration (appelle ExpirationService), les messages d'erreur clairs
   - Au début, travaille avec de fausses données, puis branche les vrais
     services
   - Ne met AUCUNE règle de gestion dans l'interface
  Fichiers :
   AgenceBus.App : App.xaml, App.xaml.cs, Assets/*, Styles/*, Helpers/*,
   Controls/*, ViewModels/*, Views/* (et le contenu du .csproj après sa
   création par le membre 1)

--------------------------------------------------------------------------
MEMBRE 4 (plus léger) - "Données simples, personnel, documentation"
--------------------------------------------------------------------------
  Tâches :
   - Gestion des utilisateurs et de la connexion (BCrypt), du personnel, des
     chauffeurs, des bus et des villes (CRUD + recherche)
   - Paramètres de l'agence et journal d'activité
   - Données de démonstration (seed.sql) et script de sauvegarde
   - Toute la documentation : README, diagrammes, plan de test, manuel
   - Teste l'application sur plusieurs PC et signale les bugs au propriétaire
     du fichier concerné
  Fichiers :
   Core : Services/UtilisateurService.cs, Services/PersonnelService.cs,
          Services/ChauffeurService.cs, Services/BusService.cs,
          Services/VilleService.cs, Services/ParametreService.cs,
          Services/JournalService.cs
   Autres : database/seed.sql, database/backup.bat, README.md, docs/*

Dépendances à retenir :
   - Le DocumentService (membre 2) est appelé par le ReservationService
     (facture) et le PaiementService (reçu) du membre 1.
   - Le JournalService (membre 4) est appelé par tous les services qui
     modifient des données.
   - Le membre 3 a besoin des DTO et des noms de méthodes de la section 8 dès
     la phase 0.
   - Règle : vous ne modifiez QUE vos fichiers. Si vous avez besoin d'un
     changement dans le fichier d'un autre, demandez au propriétaire.
   - schema.sql, les Models et AppDbContext ne sont modifiés que par le
     membre 1 : demandez-lui, il applique le changement sur la base commune
     et prévient tout le monde.


================================================================================
14. WORKFLOW GIT (IMPORTANT)
================================================================================
Branches :
  main ........ PERSONNE n'y touche : ni commit, ni fusion, ni push.
                Sur GitHub, protégez-la (Settings > Branches > règle de
                protection) pour bloquer toute modification.
  dev ......... la branche d'intégration. Le code qui fonctionne de tous y est
                rassemblé. Elle doit TOUJOURS compiler et démarrer.
  membre1, membre2, membre3, membre4 ... une branche personnelle par membre,
                créée à partir de dev. Vous travaillez UNIQUEMENT sur la
                vôtre.

Mise en place (une seule fois) :
  git clone <adresse-du-dépôt>
  git checkout dev
  git pull origin dev
  git checkout -b membre1            (avec votre numéro)
  git push -u origin membre1

Routine quotidienne :
  1. Début de journée : récupérer le travail de dev dans votre branche
       git checkout membre1
       git fetch origin
       git merge origin/dev
     (résolvez les conflits éventuels, puis compilez)
  2. Travaillez sur vos fichiers. Faites de petits commits fréquents :
       git add .
       git commit -m "feat: ajout de la création de réservation"
  3. Sauvegardez votre branche sur GitHub :
       git push origin membre1
  4. Quand un travail est terminé ET fonctionne (il compile, vous l'avez
     testé avec la vraie base), envoyez-le vers dev :
       - Fusionnez d'abord la dernière version de dev dans votre branche
         (étape 1), compilez, testez.
       - Sur GitHub, ouvrez une Pull Request : base = dev, compare = votre
         branche.
       - Au moins un autre membre la regarde rapidement, puis elle est
         fusionnée dans dev (le membre 1 vérifie que dev compile toujours).
     Ne poussez JAMAIS du code cassé sur dev.
  5. Après la fusion, mettez à jour votre branche depuis dev.

Règles :
  - Ne travaillez jamais directement sur dev ou main.
  - Ne modifiez jamais le fichier d'un autre sans demander au propriétaire.
  - Fusionnez vers dev au moins tous les 2 à 3 jours. Les grosses fusions
    tardives créent des conflits.
  - Ne publiez pas : bin/, obj/, .vs/, appsettings.local.json (il contient
    votre mot de passe MySQL), mots de passe, fichiers temporaires.
  - Format des messages de commit :  feat: ... | fix: ... | docs: ... |
    style: ...
  - Conflit de fusion : pas de panique, ne supprimez pas le code de l'autre.
    Gardez les deux parties si nécessaire, ou appelez le propriétaire du
    fichier.
  - Base de données : testez vos expériences sur "agence_bus_test". La base
    "agence_bus" contient les données communes ; ne la cassez pas.
  - Livraison finale : seulement avec l'accord de toute l'équipe et selon les
    exigences du professeur. D'ici là, main reste intacte.


================================================================================
15. PLAN DE TRAVAIL (PHASES)
================================================================================
PHASE 0 - Fondation (les 1 à 2 premiers jours)
  M1 : solution, projets, .gitignore, schema.sql, Models, Enums, installation
       de MySQL sur le PC hôte, utilisateurs MySQL -> pousse sur dev.
  Tous : clonent, créent leur branche, configurent appsettings.local.json et
         vérifient qu'ils se connectent à la base commune.
  Équipe : lit ce document ensemble et valide les noms de méthodes et les DTO
         (section 8).

PHASE 1 - Connexion et données de base
  M1 : DbInitializer, SessionManager.
  M4 : UtilisateurService (connexion), personnel, chauffeurs, bus, villes,
       paramètres, journal, seed.sql.
  M2 : trajets, arrêts, tarifs.
  M3 : styles, écran de connexion, fenêtre principale avec menus par rôle,
       écrans de bus, chauffeurs, personnel, villes.
  Résultat : on se connecte avec chaque rôle et on gère les données de base ;
  un membre crée un bus et les trois autres le voient.

PHASE 2 - Voyages
  M2 : VoyageService avec toutes les règles de conflit.
  M3 : écrans des trajets et des voyages (sans la carte pour l'instant).
  M4 : tests des règles (bus en maintenance, chauffeur occupé, permis expiré).
  Résultat : l'administrateur crée un voyage complet (trajet, bus, chauffeur).

PHASE 3 - Réservation et facture
  M1 : SeatService, NumberingService, ReservationService (transaction, sièges
       uniques).
  M2 : FactureTemplate et DocumentService.GenererFacture.
  M3 : plan des sièges, écran de nouvelle réservation, ouverture de la facture.
  Résultat : le caissier 1 réserve et obtient la facture PDF.

PHASE 4 - Paiement et reçu
  M1 : PaiementService, ExpirationService.
  M2 : RecuTemplate et GenererRecu.
  M3 : écrans du caissier de paiement, minuteur d'expiration.
  Résultat : tout le scénario fonctionne : voyage -> réservation -> facture ->
  paiement -> reçu.

PHASE 5 - Carte, rapports et finitions
  M3 : MapControl (carte animée), placement des villes en cliquant.
  M2 : CarteService, manifeste, clôture de caisse, tableau de bord, rapports.
  M4 : journal d'activité, paramètres, sauvegarde.
  M1 : revue des transactions et des cas limites.

PHASE 6 - Tests, correction et documentation
  Tous : tests sur plusieurs PC en même temps (par exemple, deux caissiers qui
         réservent le même siège au même moment ; une réservation qui
         expire ; un bus en conflit).
  M4 : finalise README, diagrammes, plan de test, manuel utilisateur.
  Équipe : répétition de la démonstration.


================================================================================
16. CONVENTIONS DE CODE
================================================================================
  - Noms du code en français sans accents, comme dans la base (Reservation,
    Voyage, Chauffeur...), de façon cohérente dans toute l'équipe.
  - PascalCase pour les classes et méthodes, camelCase pour les variables
    locales.
  - Une classe par fichier, nom du fichier = nom de la classe.
  - La logique de gestion va dans Services, jamais dans les Views ni les
    ViewModels.
  - Chaque service vérifie le rôle de l'utilisateur connecté avant d'agir.
  - Toute opération qui modifie plusieurs tables utilise une transaction.
  - Utilisez async/await pour les appels à la base (ne figez jamais
    l'interface).
  - Affichez des messages d'erreur compréhensibles (pas d'exception brute).
  - Appelez JournalService.Enregistrer après chaque action importante.
  - Commentez le "pourquoi" des parties délicates, pas les lignes évidentes.


================================================================================
17. LIVRABLES
================================================================================
  - Application fonctionnelle (code sur GitHub, branche dev), connectée à la
    base MySQL commune, avec des données de démonstration
  - database/schema.sql et database/seed.sql
  - README avec les instructions d'installation de MySQL, de connexion et de
    lancement
  - Diagrammes : cas d'utilisation, MCD/ER (toutes les tables), séquence
    ("réservation -> facture -> paiement -> reçu")
  - Plan de test avec les résultats (dont les tests à plusieurs PC)
  - Manuel utilisateur court pour chaque rôle
  - Exemples de factures, reçus, liste de passagers et clôture de caisse en PDF

================================================================================
FIN DU DOCUMENT
================================================================================
