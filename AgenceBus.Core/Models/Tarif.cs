// Propriétaire : Membre 1
// Table Tarif : prix TTC d'un trajet pour un type de bus.
// Un seul tarif par (TrajetId, TypeBus). Le prix est COPIÉ dans le voyage à sa
// création : changer un tarif ne modifie pas les voyages existants.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Tarif
{
    public int Id { get; set; }
    public int TrajetId { get; set; }
    public TypeBus TypeBus { get; set; }
    public decimal Prix { get; set; }

    public Trajet Trajet { get; set; } = null!;
}
