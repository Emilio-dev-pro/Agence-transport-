// Propriétaire : Membre 1
// État d'une facture (une facture émise n'est jamais modifiée, seulement annulée).
// Stocké en texte dans la base (colonne ENUM de schema.sql) : ne pas
// renommer une valeur sans mettre à jour schema.sql.

namespace AgenceBus.Core.Enums;

public enum StatutFacture
{
    Emise,
    Annulee
}
