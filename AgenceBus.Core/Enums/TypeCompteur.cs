// Propriétaire : Membre 1
// Type de numéro séquentiel : RES-, FAC- ou REC-AAAA-NNNN.
// Stocké en texte dans la base (colonne ENUM de schema.sql) : ne pas
// renommer une valeur sans mettre à jour schema.sql.

namespace AgenceBus.Core.Enums;

public enum TypeCompteur
{
    Reservation,
    Facture,
    Recu
}
