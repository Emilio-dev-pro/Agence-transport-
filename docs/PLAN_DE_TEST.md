# Plan de test - Agence Voyage

Chaque test se fait sur la base partagée, si possible depuis plusieurs PC.
Colonnes **Résultat obtenu** et **Statut** : à remplir pendant les tests
(OK / KO). Un test KO est signalé au propriétaire du fichier concerné.

Préparation : base recréée avec `schema.sql` puis `seed.sql`, application
lancée une fois (création des comptes `admin`, `caissier1`, `caissier2`).

## 1. Connexion et rôles
| N | Test | Résultat attendu | Résultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 1 | Connexion `admin` avec le bon mot de passe | Menu administrateur complet, « Administrateur » en haut à droite | | |
| 2 | Connexion avec un mauvais mot de passe | Message d'erreur clair, pas d'accès | | |
| 3 | Connexion `caissier1` | Menu réservation uniquement (pas d'encaissement ni d'écrans admin) | | |
| 4 | Connexion `caissier2` | Menu paiement uniquement | | |
| 5 | Compte désactivé par l'admin | Connexion refusée | | |
| 6 | Déconnexion | Retour à l'écran de connexion | | |
| 7 | Changer son mot de passe (bouton Mot de passe) | Nouveau mot de passe accepté à la connexion suivante, l'ancien refusé | | |
| 8 | Serveur MySQL arrêté au lancement | Message « Serveur de données introuvable », bouton Réessayer | | |

## 2. Données de base (administrateur)
| N | Test | Résultat attendu | Résultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 9 | Créer une ville en cliquant sur la carte | Position enregistrée, ville visible sur la carte | | |
| 10 | Créer un trajet avec un arrêt et ses 3 tarifs | Tracé visible sur la carte, prix enregistrés | | |
| 11 | Créer un bus | Visible sur les autres PC | | |
| 12 | Immatriculation en double | Refus avec message | | |
| 13 | Créer un chauffeur | Visible sur les autres PC | | |
| 14 | Numéro de permis en double | Refus avec message | | |
| 15 | Créer un employé puis son compte de connexion | Le nouveau compte peut se connecter avec le bon menu | | |
| 16 | Modifier les paramètres de l'agence | Nouvelles valeurs sur les factures suivantes, sur tous les PC | | |

## 3. Voyages
| N | Test | Résultat attendu | Résultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 17 | Programmer un voyage | Seuls les bus et chauffeurs libres sont proposés ; prix repris de la grille | | |
| 18 | Bus en maintenance | Absent de la liste des bus proposés | | |
| 19 | Chauffeur au permis expiré ou indisponible | Absent de la liste / refusé | | |
| 20 | Bus déjà occupé sur le même horaire | Refusé | | |
| 21 | Chauffeur déjà occupé sur le même horaire | Refusé | | |
| 22 | Boutons Départ puis Arrivée | Statut En cours puis Terminé ; le bus se déplace sur la carte | | |
| 23 | Annuler un voyage avec des réservations | Voyage Annulé, réservations annulées, sièges libérés | | |

## 4. Réservation (caissier de réservation)
| N | Test | Résultat attendu | Résultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 24 | Choisir départ, arrivée, date | Prix par classe affichés (5 000 / 10 000 / 20 000 FCFA) | | |
| 25 | Filtrer sur une classe | Seuls les bus de cette classe sont listés | | |
| 26 | Choisir un voyage | Plan des sièges selon la taille du bus, légende des couleurs | | |
| 27 | Réserver 2 sièges | Total = 2 x prix de la classe, facture PDF (ticket 80 mm) ouverte | | |
| 28 | Cliquer sur un siège déjà pris | Message « siège déjà occupé » | | |
| 29 | Deux caissiers choisissent le même siège | Le second est prévenu et doit en choisir un autre | | |
| 30 | Annuler une réservation non payée | Réservation Annulée, sièges libérés | | |
| 31 | Tenter d'annuler une réservation payée | Impossible pour le caissier de réservation | | |
| 32 | Réservation non payée à l'échéance | Statut Expirée, sièges libérés (vérifié dans la minute) | | |

## 5. Paiement (caissier de paiement)
| N | Test | Résultat attendu | Résultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 33 | Rechercher par référence, n° de facture, nom, téléphone | La réservation est trouvée | | |
| 34 | Espèces : somme insuffisante | Message « il manque ... », bouton grisé | | |
| 35 | Espèces : somme supérieure | Monnaie à rendre affichée, paiement accepté, reçu PDF ouvert | | |
| 36 | Saisir la somme puis attendre 15 secondes | La saisie reste en place malgré le rafraîchissement | | |
| 37 | Mobile Money sans référence | Refusé (bouton grisé) | | |
| 38 | Mobile Money avec référence | Paiement enregistré, référence imprimée sur le reçu | | |
| 39 | Clôture de caisse du jour | Totaux espèces / Mobile Money exacts, écart affiché, PDF | | |

## 6. Documents, journal, sauvegarde
| N | Test | Résultat attendu | Résultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 40 | Réimprimer une facture depuis un autre PC | Document identique à l'original | | |
| 41 | Réimprimer un reçu (admin, caissier de paiement) | Document identique ; le caissier de réservation n'y a pas accès | | |
| 42 | Liste des passagers d'un voyage | PDF avec sièges et noms | | |
| 43 | Admin annule une réservation payée | Réservation Annulée, ligne dans le journal | | |
| 44 | Action importante (création, paiement, annulation) | Ligne ajoutée au journal avec l'auteur et l'heure | | |
| 45 | Rapports : recettes par trajet / par caissier | Totaux égaux à ceux des clôtures | | |
| 46 | Lancer `backup.bat` sur le PC hôte | Fichier `.sql` daté créé dans `database\backups` | | |
| 47 | `backup.bat` avec un mauvais mot de passe | Message d'erreur, aucun fichier vide laissé | | |
| 48 | Rafraîchissement automatique | Données d'un autre PC visibles en 5 secondes au plus | | |
