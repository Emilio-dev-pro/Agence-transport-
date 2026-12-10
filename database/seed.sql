SET NAMES utf8mb4;

INSERT INTO Ville (Id, Nom, PosX, PosY) VALUES
(1, 'Douala', 120, 330),
(2, 'Yaounde', 260, 300),
(3, 'Bafoussam', 190, 220),
(4, 'Kribi', 140, 400),
(5, 'Edea', 160, 340);

INSERT INTO Trajet (Id, VilleDepartId, VilleArriveeId, DistanceKm, DureeMinutes, Actif) VALUES
(1, 1, 2, 240, 240, 1),
(2, 2, 3, 290, 330, 1),
(3, 1, 3, 250, 270, 1),
(4, 1, 4, 150, 180, 1);

INSERT INTO ArretTrajet (Id, TrajetId, VilleId, Ordre, DistanceDepuisDepartKm, MinutesDepuisDepart) VALUES
(1, 1, 5, 1, 65, 70);

INSERT INTO Tarif (Id, TrajetId, TypeBus, Prix) VALUES
(1, 1, 'Economy', 4000), (2, 1, 'Comfort', 6000), (3, 1, 'Premium', 8500),
(4, 2, 'Economy', 5000), (5, 2, 'Comfort', 7000), (6, 2, 'Premium', 9500),
(7, 3, 'Economy', 3500), (8, 3, 'Comfort', 5000), (9, 3, 'Premium', 7500),
(10, 4, 'Economy', 3000), (11, 4, 'Comfort', 4500), (12, 4, 'Premium', 6500);

INSERT INTO Bus (Id, Immatriculation, Type, Capacite, Statut, Actif) VALUES
(1, 'LT-1001-A', 'Economy', 70, 'Disponible', 1),
(2, 'LT-1002-B', 'Comfort', 50, 'Disponible', 1),
(3, 'LT-1003-C', 'Premium', 50, 'Disponible', 1),
(4, 'LT-1004-D', 'Economy', 70, 'Disponible', 1),
(5, 'LT-1005-E', 'Comfort', 50, 'EnMaintenance', 1);

INSERT INTO Personnel (Id, Nom, Prenom, Telephone, Poste, DateEmbauche, Actif) VALUES
(101, 'Mbarga', 'Paul', '670000001', 'Chauffeur', '2024-03-01', 1),
(102, 'Nkou', 'Samuel', '670000002', 'Chauffeur', '2023-06-15', 1),
(103, 'Fotso', 'Jean', '670000003', 'Chauffeur', '2022-09-10', 1);

INSERT INTO Chauffeur (Id, PersonnelId, NumeroPermis, DateExpirationPermis, Statut) VALUES
(1, 101, 'PERM-0001', '2029-12-31', 'Actif'),
(2, 102, 'PERM-0002', '2029-06-30', 'Actif'),
(3, 103, 'PERM-0003', '2028-03-31', 'Actif');

INSERT INTO Voyage (Id, TrajetId, BusId, ChauffeurId, DateHeureDepart, DateHeureArriveePrevue, PrixUnitaire, Statut) VALUES
(1, 1, 1, 1, DATE_ADD(CURDATE(), INTERVAL '2 8' DAY_HOUR), DATE_ADD(CURDATE(), INTERVAL '2 12' DAY_HOUR), 4000, 'Planifie'),
(2, 1, 3, 2, DATE_ADD(CURDATE(), INTERVAL '3 14' DAY_HOUR), DATE_ADD(CURDATE(), INTERVAL '3 18' DAY_HOUR), 8500, 'Planifie'),
(3, 3, 2, 3, DATE_ADD(CURDATE(), INTERVAL '4 7' DAY_HOUR), DATE_ADD(CURDATE(), INTERVAL '4 11' DAY_HOUR), 5000, 'Planifie'),
(4, 4, 4, 1, DATE_ADD(CURDATE(), INTERVAL '5 9' DAY_HOUR), DATE_ADD(CURDATE(), INTERVAL '5 12' DAY_HOUR), 3000, 'Planifie');

INSERT INTO ParametreAgence (Id, NomAgence, Adresse, Telephone, Email, NumeroContribuable, RegistreCommerce, Devise, TauxTaxe, DelaiExpirationAvantDepartHeures, DelaiDernierMinuteMinutes, MargeEntreVoyagesHeures, ConditionsGenerales) VALUES
(1, 'Agence Bus Demo', 'Douala, Cameroun', '670000000', 'contact@agencebus.test', 'M000000000000A', 'RC/DLA/2026/B/0001', 'FCFA', 19.25, 2, 30, 2, 'Annulation possible avant le depart. Presentation de la piece d''identite obligatoire.');