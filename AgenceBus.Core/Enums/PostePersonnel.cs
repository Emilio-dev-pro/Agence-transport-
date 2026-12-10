// Propriétaire : Membre 1
// Poste d'une personne du personnel.
// Stocké en texte dans la base (colonne ENUM de schema.sql) : ne pas
// renommer une valeur sans mettre à jour schema.sql.

namespace AgenceBus.Core.Enums;

public enum PostePersonnel
{
    Admin,
    CaissierReservation,
    CaissierPaiement,
    Chauffeur
}
