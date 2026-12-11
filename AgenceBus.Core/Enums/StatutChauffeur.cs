// Propriétaire : Membre 1
// État enregistré d'un chauffeur ("en voyage" se déduit des voyages EnCours).
// Stocké en texte dans la base (colonne ENUM de schema.sql) : ne pas
// renommer une valeur sans mettre à jour schema.sql.

namespace AgenceBus.Core.Enums;

public enum StatutChauffeur
{
    Actif,
    Indisponible
}
