// Propriétaire : Membre 1
// Table ArretTrajet : arrêt intermédiaire d'un trajet. Ordre = 1, 2, 3...
// entre la ville de départ et la ville d'arrivée (qui ne sont pas des arrêts).

namespace AgenceBus.Core.Models;

public class ArretTrajet
{
    public int Id { get; set; }
    public int TrajetId { get; set; }
    public int VilleId { get; set; }
    public int Ordre { get; set; }
    public decimal DistanceDepuisDepartKm { get; set; }
    public int MinutesDepuisDepart { get; set; }

    public Trajet Trajet { get; set; } = null!;
    public Ville Ville { get; set; } = null!;
}
