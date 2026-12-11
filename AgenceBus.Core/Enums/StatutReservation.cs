// Propriétaire : Membre 1
// Cycle de vie d'une réservation : EnAttentePaiement -> Payee, ou Annulee / Expiree.
// Stocké en texte dans la base (colonne ENUM de schema.sql) : ne pas
// renommer une valeur sans mettre à jour schema.sql.

namespace AgenceBus.Core.Enums;

public enum StatutReservation
{
    EnAttentePaiement,
    Payee,
    Annulee,
    Expiree
}
