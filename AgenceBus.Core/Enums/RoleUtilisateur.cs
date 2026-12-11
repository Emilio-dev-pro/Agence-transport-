// Propriétaire : Membre 1
// Rôle de connexion d'un utilisateur (les chauffeurs n'ont pas de compte).
// Stocké en texte dans la base (colonne ENUM de schema.sql) : ne pas
// renommer une valeur sans mettre à jour schema.sql.

namespace AgenceBus.Core.Enums;

public enum RoleUtilisateur
{
    Admin,
    CaissierReservation,
    CaissierPaiement
}
