# Manuel utilisateur - Agence Voyage

Application de gestion d'une agence de voyage en bus. Elle est utilisée
uniquement par le personnel de l'agence, au guichet : le client ne s'en sert
jamais. Toutes les données sont dans la base MySQL partagée : ce qu'un poste
enregistre est visible sur les autres au plus tard 5 secondes après.

## 1. Se connecter

1. Ouvrir l'application.
2. Saisir le nom d'utilisateur et le mot de passe, puis cliquer sur **Connexion**.
3. Le menu de gauche dépend du rôle du compte (administrateur, caissier de
   réservation ou caissier de paiement).

Comptes créés au premier lancement (à changer tout de suite) :

| Rôle | Utilisateur | Mot de passe initial |
|------|-------------|----------------------|
| Administrateur | `admin` | `Admin@2026` |
| Caissier de réservation | `caissier1` | `Caisse1@2026` |
| Caissier de paiement | `caissier2` | `Caisse2@2026` |

- En haut à droite : nom et rôle de l'utilisateur, bouton **Mot de passe**
  (changer son mot de passe) et bouton **Déconnexion**.
- Message « Serveur de données introuvable » : le PC hôte MySQL est éteint ou
  le réseau est coupé. Corriger puis cliquer sur **Réessayer**.
- Un compte désactivé par l'administrateur ne peut plus se connecter.

## 2. Caissier de réservation

Menu : Voyages disponibles, Nouvelle réservation, Mes réservations, Factures,
Voyages et carte.

### Vendre des billets (Nouvelle réservation)
1. Choisir la **ville de départ**, la **ville d'arrivée** et la **date**. Les
   prix du trajet s'affichent pour chaque classe :
   Economy 5 000 FCFA, Comfort 10 000 FCFA, Premium 20 000 FCFA.
2. Choisir la **classe** souhaitée par le client (ou « Toutes les classes »).
   La liste montre les bus de ce trajet avec l'heure, la classe, le prix par
   place et le nombre de places libres. **Le caissier ne saisit jamais de
   montant** : le prix vient de la grille tarifaire.
3. Cliquer sur un voyage : le **plan des sièges** du bus s'affiche.
   - blanc : libre ;
   - bleu : choisi pour cette vente ;
   - orange : réservé, pas encore payé ;
   - rouge : payé.

   Cliquer sur les sièges libres voulus (cliquer à nouveau pour retirer).
   Le plan se met à jour tout seul : si un autre caissier vient de prendre un
   siège choisi, un message le signale et il faut en choisir un autre.
4. Saisir le client (nom, téléphone, CNI). Une ligne par siège apparaît pour
   les passagers ; le bouton de copie reprend le client comme premier passager.
5. Vérifier le total (nombre de places x prix) puis **Valider** : la facture
   s'ouvre (ticket de caisse 80 mm). L'imprimer et la remettre au client avec
   la consigne de payer au guichet de paiement avant l'heure indiquée.

Depuis **Voyages disponibles**, un double-clic (ou **Réserver**) ouvre la
vente avec le voyage déjà choisi. Le bouton **Liste des passagers** produit le
PDF à remettre au chauffeur.

### Mes réservations
- Recherche par référence, nom ou téléphone, filtre par état et par date.
- Le détail montre le client, le voyage, les passagers et les sièges.
- **Annuler** : possible uniquement pour une réservation **non payée** (un
  motif est demandé) ; les sièges sont libérés.
- **Facture** : réimprimer la facture.

### Expiration automatique
Une réservation non payée expire toute seule 2 heures avant le départ (30
minutes après sa création pour une vente de dernière minute). Ses sièges
redeviennent libres. Ces délais se règlent dans les paramètres de l'agence.

## 3. Caissier de paiement

Menu : Rechercher / Encaisser, Reçus, Ma clôture de caisse, Voyages et carte.

### Encaisser
1. Rechercher la réservation : référence, numéro de facture, nom ou téléphone.
   Par défaut la liste ne montre que les réservations **à payer**.
2. Cliquer sur la réservation : le détail et le **montant à payer** s'affichent.
   Le paiement est toujours complet.
3. Choisir le mode :
   - **Espèces** : saisir la somme remise par le client ; la **monnaie à
     rendre** est calculée (le bouton reste grisé si la somme est insuffisante) ;
   - **Mobile Money** : saisir la **référence de la transaction** (obligatoire).
4. **Encaisser et imprimer le reçu**, puis confirmer : le reçu (ticket 80 mm)
   s'ouvre. Le remettre au client : il le présente à l'embarquement avec sa
   pièce d'identité.

La liste se rafraîchit toutes les 5 secondes sans effacer la saisie en cours.

### Reçus et clôture
- **Reçus** : retrouver et réimprimer un reçu.
- **Ma clôture de caisse** : choisir le jour, voir le total par mode de
  paiement, saisir les espèces réellement comptées (l'écart s'affiche), puis
  imprimer la clôture en PDF.

## 4. Administrateur

L'administrateur consulte tout mais ne vend pas de billet et n'encaisse pas.

| Écran | Ce qu'on y fait |
|-------|-----------------|
| Tableau de bord | Voyages et réservations du jour, recettes du jour et du mois, prochains départs, recettes par trajet et par caissier (mise à jour toutes les 5 s). |
| Voyages | Programmer un voyage (trajet, date, heure : seuls les bus et chauffeurs libres sur ce créneau sont proposés, le prix vient de la grille), modifier, boutons **Départ**, **Arrivée**, **Annuler le voyage**, liste des passagers. À droite : carte du trajet avec la position du bus et plan des sièges. |
| Trajets et tarifs | Villes de départ et d'arrivée, distance, durée, arrêts intermédiaires dans l'ordre, prix pour chaque classe (Economy, Comfort, Premium). |
| Villes | Ajouter une ville et la placer en **cliquant sur la carte**. |
| Bus | Immatriculation, classe, nombre de places ; passer en maintenance ou remettre en service. |
| Chauffeurs | Identité, numéro et date d'expiration du permis, disponibilité. |
| Personnel & Comptes | Fiches du personnel, création du compte de connexion, réinitialisation du mot de passe, activation / désactivation, départ d'un employé. |
| Réservations | Toutes les réservations ; annulation, y compris d'une réservation **payée**. |
| Factures & Reçus | Consultation et réimpression de tous les documents. |
| Rapports | Recettes sur une période (par jour, par trajet ou par caissier) et clôtures de caisse de tous les caissiers. |
| Journal d'activité | Qui a fait quoi et quand ; filtres par texte, utilisateur et dates. |
| Paramètres agence | Nom, adresse, contacts et logo imprimés sur les documents, taux de taxe, délais d'expiration, marge entre deux voyages, conditions générales (pied de la facture). |

## 5. Bon à savoir

- Les écrans importants se rafraîchissent tout seuls toutes les 5 secondes ;
  le bouton **Actualiser** force la mise à jour.
- Une facture ou un reçu émis n'est jamais modifié. En cas d'erreur, annuler
  la réservation et en créer une nouvelle.
- Les documents sont enregistrés dans la base : un reçu émis sur un poste se
  réimprime à l'identique depuis un autre poste.
- Avant le départ, imprimer la liste des passagers pour le chauffeur.
- Sauvegarde : lancer `database\backup.bat` sur le PC hôte (voir le README).
