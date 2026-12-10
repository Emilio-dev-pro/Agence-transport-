// Propriétaire : Membre 1
// Gamme d'un bus ; le tarif d'un trajet dépend de ce type.
// Stocké en texte dans la base (colonne ENUM de schema.sql) : ne pas
// renommer une valeur sans mettre à jour schema.sql.

namespace AgenceBus.Core.Enums;

public enum TypeBus
{
    Economy,
    Comfort,
    Premium
}
