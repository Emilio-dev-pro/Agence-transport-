# Manuel utilisateur

Application de gestion d'une agence de voyage en bus. Elle est utilisee uniquement par le personnel de l'agence : le client ne s'en sert jamais.

## Se connecter
1. Ouvrir l'application.
2. Saisir le nom d'utilisateur et le mot de passe.
3. Cliquer sur Connexion. Le menu a gauche depend de votre role.
4. Au premier demarrage, changer le mot de passe de l'administrateur.

## Administrateur
- **Villes, trajets, tarifs** : creer les villes (placer chaque ville en cliquant sur la carte), les trajets avec leurs arrets, puis le tarif de chaque type de bus (Economy, Comfort, Premium).
- **Bus** : ajouter un bus avec son immatriculation, son type et son nombre de places. Passer un bus en maintenance quand il est indisponible.
- **Chauffeurs et personnel** : creer les fiches. Verifier la date d'expiration du permis.
- **Voyages** : choisir un trajet, une date, un bus et un chauffeur. Utiliser les boutons Depart, Arrivee ou Annuler pour suivre le voyage.
- **Statistiques, rapports, journal** : consulter le tableau de bord, les recettes et le journal d'activite.
- **Parametres** : nom de l'agence, taux de taxe, delais d'expiration.

## Caissier de reservation
1. Ouvrir la liste des voyages disponibles et choisir un voyage.
2. Cliquer sur les sieges libres du plan du bus.
3. Saisir le nom, le telephone et la CNI du client, puis de chaque passager.
4. Valider : la facture PDF est generee. La remettre au client.
5. Une reservation non payee peut etre annulee ici. Elle expire d'elle-meme 2 heures avant le depart.
- Message "Ce siege vient d'etre reserve" : un autre caissier l'a pris, choisir un autre siege.

## Caissier de paiement
1. Rechercher la reservation (reference, numero de facture, telephone ou nom).
2. Verifier le montant : le paiement est complet uniquement.
3. Choisir Especes ou Mobile Money. Pour Mobile Money, saisir la reference de la transaction.
4. Valider : le recu PDF est genere. Le remettre au client.
5. En fin de journee, imprimer la cloture de caisse.

## Bon a savoir
- Les ecrans se rafraichissent tout seuls toutes les 5 secondes. Le bouton Actualiser force la mise a jour.
- Une facture ou un recu emis n'est jamais modifie. En cas d'erreur, annuler la reservation et en creer une nouvelle.
- Avant le depart, la liste des passagers du voyage s'imprime pour le chauffeur.