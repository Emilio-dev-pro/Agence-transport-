// Propriétaire : Membre 1
// Table Compteur : dernière valeur utilisée pour chaque type de numéro et
// chaque année (UNIQUE (Type, Annee)). NumberingService verrouille la ligne
// (SELECT ... FOR UPDATE) dans la transaction en cours : deux caissiers qui
// valident en même temps n'obtiennent jamais le même numéro.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Compteur
{
    public int Id { get; set; }
    public TypeCompteur Type { get; set; }
    public int Annee { get; set; }
    public int DerniereValeur { get; set; }
}
