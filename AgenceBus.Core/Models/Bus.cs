// Propriétaire : Membre 1
// Table Bus. Les sièges sont numérotés de 1 à Capacite. Statut enregistré :
// Disponible ou EnMaintenance seulement ("en voyage" se déduit des voyages
// EnCours).

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Bus
{
    public int Id { get; set; }
    public string Immatriculation { get; set; } = string.Empty;
    public TypeBus Type { get; set; }
    public int Capacite { get; set; }
    public StatutBus Statut { get; set; } = StatutBus.Disponible;
    public bool Actif { get; set; } = true;

    public ICollection<Voyage> Voyages { get; set; } = new List<Voyage>();
}
