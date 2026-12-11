-- Propriétaire : Membre 4
-- Données de démonstration. À exécuter APRÈS schema.sql, sur une base vide :
--   mysql -u root -p agence_bus < database/schema.sql
--   mysql -u root -p agence_bus < database/seed.sql
-- Les comptes (admin, caissier1, caissier2) sont créés au premier lancement
-- de l'application (DbInitializer) car les mots de passe doivent être hachés.
-- Les voyages sont placés autour de la date du jour (un en cours, d'autres
-- aujourd'hui et les jours suivants) pour que la démonstration soit vivante.
-- Positions des villes : pixels de Assets/carte.png (900 x 650), qui montre
-- le sud et l'ouest du Cameroun (de Kribi à Ngaoundéré).

SET NAMES utf8mb4;

INSERT INTO Ville (Id, Nom, PosX, PosY) VALUES
(1, 'Douala', 231, 452),
(2, 'Yaoundé', 446, 474),
(3, 'Bafoussam', 316, 284),
(4, 'Kribi', 256, 583),
(5, 'Edéa', 282, 482),
(6, 'Bamenda', 284, 227),
(7, 'Ngaoundéré', 689, 67),
(8, 'Bertoua', 701, 390),
(9, 'Ebolowa', 402, 588),
(10, 'Limbé', 172, 456),
(11, 'Nkongsamba', 260, 346),
(12, 'Dschang', 273, 288);

INSERT INTO Trajet (Id, VilleDepartId, VilleArriveeId, DistanceKm, DureeMinutes, Actif) VALUES
(1, 1, 2, 240, 240, 1),
(2, 2, 1, 240, 240, 1),
(3, 1, 3, 280, 300, 1),
(4, 3, 1, 280, 300, 1),
(5, 2, 3, 300, 330, 1),
(6, 1, 4, 160, 180, 1),
(7, 2, 7, 620, 660, 1),
(8, 3, 6, 80, 90, 1),
(9, 2, 9, 160, 150, 1),
(10, 1, 10, 75, 80, 1);

INSERT INTO ArretTrajet (Id, TrajetId, VilleId, Ordre, DistanceDepuisDepartKm, MinutesDepuisDepart) VALUES
(1, 1, 5, 1, 65, 70),
(2, 2, 5, 1, 175, 170),
(3, 3, 11, 1, 145, 150),
(4, 3, 12, 2, 230, 240),
(5, 4, 12, 1, 50, 60),
(6, 4, 11, 2, 135, 150),
(7, 6, 5, 1, 65, 70),
(8, 7, 8, 1, 345, 360);

INSERT INTO Tarif (Id, TrajetId, TypeBus, Prix) VALUES
(1, 1, 'Economy', 5000),
(2, 1, 'Comfort', 10000),
(3, 1, 'Premium', 20000),
(4, 2, 'Economy', 5000),
(5, 2, 'Comfort', 10000),
(6, 2, 'Premium', 20000),
(7, 3, 'Economy', 5000),
(8, 3, 'Comfort', 10000),
(9, 3, 'Premium', 20000),
(10, 4, 'Economy', 5000),
(11, 4, 'Comfort', 10000),
(12, 4, 'Premium', 20000),
(13, 5, 'Economy', 5000),
(14, 5, 'Comfort', 10000),
(15, 5, 'Premium', 20000),
(16, 6, 'Economy', 5000),
(17, 6, 'Comfort', 10000),
(18, 6, 'Premium', 20000),
(19, 7, 'Economy', 5000),
(20, 7, 'Comfort', 10000),
(21, 7, 'Premium', 20000),
(22, 8, 'Economy', 5000),
(23, 8, 'Comfort', 10000),
(24, 8, 'Premium', 20000),
(25, 9, 'Economy', 5000),
(26, 9, 'Comfort', 10000),
(27, 9, 'Premium', 20000),
(28, 10, 'Economy', 5000),
(29, 10, 'Comfort', 10000),
(30, 10, 'Premium', 20000);

INSERT INTO Bus (Id, Immatriculation, Type, Capacite, Statut, Actif) VALUES
(1, 'LT-1001-A', 'Economy', 70, 'Disponible', 1),
(2, 'LT-1002-B', 'Comfort', 50, 'Disponible', 1),
(3, 'CE-2003-C', 'Premium', 40, 'Disponible', 1),
(4, 'LT-1004-D', 'Economy', 70, 'Disponible', 1),
(5, 'CE-2005-E', 'Comfort', 50, 'Disponible', 1),
(6, 'OU-3006-F', 'Economy', 70, 'Disponible', 1),
(7, 'LT-1007-G', 'Comfort', 50, 'EnMaintenance', 1),
(8, 'CE-2008-H', 'Premium', 40, 'Disponible', 1);

INSERT INTO Personnel (Id, Nom, Prenom, Telephone, Poste, DateEmbauche, Actif) VALUES
(101, 'Mbarga', 'Paul', '670000001', 'Chauffeur', '2021-03-01', 1),
(102, 'Nkou', 'Samuel', '670000002', 'Chauffeur', '2020-06-15', 1),
(103, 'Fotso', 'Jean', '670000003', 'Chauffeur', '2022-09-10', 1),
(104, 'Tchoua', 'Bernard', '670000004', 'Chauffeur', '2019-01-07', 1),
(105, 'Abena', 'Martin', '670000005', 'Chauffeur', '2023-02-20', 1),
(106, 'Ndongo', 'Eric', '670000006', 'Chauffeur', '2018-11-05', 1);

INSERT INTO Chauffeur (Id, PersonnelId, NumeroPermis, DateExpirationPermis, Statut) VALUES
(1, 101, 'PERM-1001', DATE_ADD(CURDATE(), INTERVAL 3 YEAR), 'Actif'),
(2, 102, 'PERM-1002', DATE_ADD(CURDATE(), INTERVAL 2 YEAR), 'Actif'),
(3, 103, 'PERM-1003', DATE_ADD(CURDATE(), INTERVAL 1 YEAR), 'Actif'),
(4, 104, 'PERM-1004', DATE_ADD(CURDATE(), INTERVAL 3 YEAR), 'Actif'),
(5, 105, 'PERM-1005', DATE_ADD(CURDATE(), INTERVAL 2 YEAR), 'Actif'),
(6, 106, 'PERM-1006', DATE_ADD(CURDATE(), INTERVAL 1 YEAR), 'Actif');

-- Prix unitaire = tarif du trajet pour le type du bus (copié à la création).
INSERT INTO Voyage (Id, TrajetId, BusId, ChauffeurId, DateHeureDepart, DateHeureArriveePrevue, PrixUnitaire, Statut) VALUES
(1, 1, 1, 1, NOW() - INTERVAL 90 MINUTE, (NOW() - INTERVAL 90 MINUTE) + INTERVAL 240 MINUTE, 5000, 'EnCours'),
(2, 2, 2, 2, DATE_FORMAT(NOW() + INTERVAL 180 MINUTE, '%Y-%m-%d %H:00:00'), (DATE_FORMAT(NOW() + INTERVAL 180 MINUTE, '%Y-%m-%d %H:00:00')) + INTERVAL 240 MINUTE, 10000, 'Planifie'),
(3, 1, 3, 3, CURDATE() + INTERVAL 1 DAY + INTERVAL 7 HOUR, (CURDATE() + INTERVAL 1 DAY + INTERVAL 7 HOUR) + INTERVAL 240 MINUTE, 20000, 'Planifie'),
(4, 1, 4, 4, CURDATE() + INTERVAL 1 DAY + INTERVAL 14 HOUR, (CURDATE() + INTERVAL 1 DAY + INTERVAL 14 HOUR) + INTERVAL 240 MINUTE, 5000, 'Planifie'),
(5, 3, 5, 5, CURDATE() + INTERVAL 1 DAY + INTERVAL 8 HOUR, (CURDATE() + INTERVAL 1 DAY + INTERVAL 8 HOUR) + INTERVAL 300 MINUTE, 10000, 'Planifie'),
(6, 6, 6, 6, CURDATE() + INTERVAL 2 DAY + INTERVAL 9 HOUR, (CURDATE() + INTERVAL 2 DAY + INTERVAL 9 HOUR) + INTERVAL 180 MINUTE, 5000, 'Planifie'),
(7, 5, 3, 3, CURDATE() + INTERVAL 2 DAY + INTERVAL 8 HOUR, (CURDATE() + INTERVAL 2 DAY + INTERVAL 8 HOUR) + INTERVAL 330 MINUTE, 20000, 'Planifie'),
(8, 2, 1, 1, CURDATE() + INTERVAL 3 DAY + INTERVAL 6 HOUR + INTERVAL 30 MINUTE, (CURDATE() + INTERVAL 3 DAY + INTERVAL 6 HOUR + INTERVAL 30 MINUTE) + INTERVAL 240 MINUTE, 5000, 'Planifie'),
(9, 7, 2, 2, CURDATE() + INTERVAL 3 DAY + INTERVAL 7 HOUR, (CURDATE() + INTERVAL 3 DAY + INTERVAL 7 HOUR) + INTERVAL 660 MINUTE, 10000, 'Planifie'),
(10, 2, 4, 4, CURDATE() - INTERVAL 1 DAY + INTERVAL 8 HOUR, (CURDATE() - INTERVAL 1 DAY + INTERVAL 8 HOUR) + INTERVAL 240 MINUTE, 5000, 'Termine'),
(11, 8, 6, 6, CURDATE() + INTERVAL 4 DAY + INTERVAL 10 HOUR, (CURDATE() + INTERVAL 4 DAY + INTERVAL 10 HOUR) + INTERVAL 90 MINUTE, 5000, 'Annule'),
(12, 4, 8, 5, CURDATE() + INTERVAL 3 DAY + INTERVAL 13 HOUR, (CURDATE() + INTERVAL 3 DAY + INTERVAL 13 HOUR) + INTERVAL 300 MINUTE, 20000, 'Planifie'),
(13, 9, 5, 4, CURDATE() + INTERVAL 4 DAY + INTERVAL 7 HOUR, (CURDATE() + INTERVAL 4 DAY + INTERVAL 7 HOUR) + INTERVAL 150 MINUTE, 10000, 'Planifie');

INSERT INTO ParametreAgence (Id, NomAgence, Adresse, Telephone, Email, NumeroContribuable, RegistreCommerce,
    Devise, TauxTaxe, DelaiExpirationAvantDepartHeures, DelaiDernierMinuteMinutes, MargeEntreVoyagesHeures, ConditionsGenerales)
VALUES (1, 'Agence Voyage', 'Keyce - Titi Garage', '', 'keyce@agencevoyage',
    '', '', 'FCFA', 19.25, 2, 30, 2,
    'Billet valable uniquement pour le voyage indiqué. Présentation de la pièce d''identité obligatoire à l''embarquement. Bagages : 20 kg en soute.')
ON DUPLICATE KEY UPDATE NomAgence = VALUES(NomAgence), Adresse = VALUES(Adresse), Telephone = VALUES(Telephone),
    Email = VALUES(Email), NumeroContribuable = VALUES(NumeroContribuable), RegistreCommerce = VALUES(RegistreCommerce),
    TauxTaxe = VALUES(TauxTaxe), ConditionsGenerales = VALUES(ConditionsGenerales);
