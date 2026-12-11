# Plan de test - Agence de voyage en bus

Colonne Resultat obtenu et Statut : a remplir pendant les tests (OK / KO).

## 1. Connexion et roles
| N | Test | Resultat attendu | Resultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 1 | Connexion admin avec bon mot de passe | Acces au menu administrateur | | |
| 2 | Connexion avec mauvais mot de passe | Message d'erreur clair | | |
| 3 | Connexion caissier reservation | Menu limite aux reservations | | |
| 4 | Connexion caissier paiement | Menu limite aux paiements | | |
| 5 | Compte desactive | Connexion refusee | | |

## 2. Donnees de base
| N | Test | Resultat attendu | Resultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 6 | Creer un bus | Visible sur les 4 PC | | |
| 7 | Immatriculation en double | Refus avec message | | |
| 8 | Creer un chauffeur | Visible sur les 4 PC | | |
| 9 | Creer une ville avec position | Position enregistree | | |
| 10 | Modifier les parametres de l'agence | Valeurs identiques sur tous les PC | | |

## 3. Voyages
| N | Test | Resultat attendu | Resultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 11 | Voyage avec bus en maintenance | Refuse | | |
| 12 | Voyage avec chauffeur indisponible | Refuse | | |
| 13 | Voyage avec permis expire | Refuse | | |
| 14 | Bus deja occupe sur le meme horaire | Refuse | | |
| 15 | Chauffeur deja occupe sur le meme horaire | Refuse | | |

## 4. Reservation, paiement, documents
| N | Test | Resultat attendu | Resultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 16 | Reserver 2 sieges | Facture PDF generee | | |
| 17 | Deux caissiers prennent le meme siege | Message : siege deja reserve | | |
| 18 | Payer en especes (montant exact) | Recu PDF genere | | |
| 19 | Payer en Mobile Money sans reference | Refuse | | |
| 20 | Reservation non payee a l'echeance | Statut Expiree, sieges liberes | | |

## 5. Journal et sauvegarde
| N | Test | Resultat attendu | Resultat obtenu | Statut |
|---|------|------------------|-----------------|--------|
| 21 | Action importante | Ligne ajoutee au journal | | |
| 22 | Lancer backup.bat | Fichier .sql cree dans backups | | |
| 23 | Rafraichissement automatique | Donnees a jour en 5 secondes | | |