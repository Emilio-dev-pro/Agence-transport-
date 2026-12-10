// Propriétaire : Membre 1
// Cycle de vie d'un voyage : Planifie -> EnCours -> Termine, ou Annule.
// Stocké en texte dans la base (colonne ENUM de schema.sql) : ne pas
// renommer une valeur sans mettre à jour schema.sql.

namespace AgenceBus.Core.Enums;

public enum StatutVoyage
{
    Planifie,
    EnCours,
    Termine,
    Annule
}
