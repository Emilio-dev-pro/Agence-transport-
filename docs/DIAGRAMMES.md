# Diagrammes

## 1. Cas d'utilisation
```mermaid
flowchart LR
  ADM([Administrateur])
  CR([Caissier reservation])
  CP([Caissier paiement])
  ADM --> A1["Configurer villes, trajets, tarifs"]
  ADM --> A2["Gerer bus, chauffeurs, personnel"]
  ADM --> A3["Creer et suivre les voyages"]
  ADM --> A4["Statistiques et rapports"]
  CR --> R1["Chercher un voyage"]
  CR --> R2["Choisir les sieges"]
  CR --> R3["Creer la reservation et la facture"]
  CR --> R4["Annuler une reservation non payee"]
  CP --> P1["Retrouver la reservation"]
  CP --> P2["Enregistrer le paiement"]
  CP --> P3["Generer le recu"]
  CP --> P4["Cloture de caisse"]
```

## 2. Base de donnees (MCD)
```mermaid
erDiagram
  PERSONNEL ||--o| UTILISATEUR : possede
  PERSONNEL ||--o| CHAUFFEUR : est
  VILLE ||--o{ TRAJET : depart_arrivee
  TRAJET ||--o{ ARRETTRAJET : contient
  VILLE ||--o{ ARRETTRAJET : desservie
  TRAJET ||--o{ TARIF : a
  TRAJET ||--o{ VOYAGE : programme
  BUS ||--o{ VOYAGE : affecte
  CHAUFFEUR ||--o{ VOYAGE : conduit
  CLIENT ||--o{ RESERVATION : fait
  VOYAGE ||--o{ RESERVATION : concerne
  RESERVATION ||--|{ PASSAGER : contient
  RESERVATION ||--|| FACTURE : genere
  RESERVATION ||--o| PAIEMENT : recoit
  PAIEMENT ||--|| RECU : produit
  UTILISATEUR ||--o{ RESERVATION : cree
  UTILISATEUR ||--o{ JOURNALACTIVITE : ecrit
```

## 3. Sequence : reservation, facture, paiement, recu
```mermaid
sequenceDiagram
  actor C1 as Caissier reservation
  actor C2 as Caissier paiement
  participant App as Application
  participant DB as Base MySQL
  C1->>App: Choisit voyage, sieges, saisit client et passagers
  App->>DB: Transaction : client, reservation, passagers, numeros
  App->>DB: Enregistre la facture PDF
  App-->>C1: Facture remise au client
  C2->>App: Recherche la reservation
  App->>DB: Lit la reservation
  C2->>App: Enregistre le paiement complet
  App->>DB: Paiement, statut Payee, recu PDF
  App-->>C2: Recu remis au client
```