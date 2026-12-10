// Propriétaire : Membre 1
// Table Trajet : liaison Ville de départ -> Ville d'arrivée, avec ses arrêts
// intermédiaires (dans l'ordre) et un tarif par type de bus.

namespace AgenceBus.Core.Models;

public class Trajet
{
    public int Id { get; set; }
    public int VilleDepartId { get; set; }
    public int VilleArriveeId { get; set; }
    public decimal DistanceKm { get; set; }
    public int DureeMinutes { get; set; }
    public bool Actif { get; set; } = true;

    public Ville VilleDepart { get; set; } = null!;
    public Ville VilleArrivee { get; set; } = null!;
    public ICollection<ArretTrajet> Arrets { get; set; } = new List<ArretTrajet>();
    public ICollection<Tarif> Tarifs { get; set; } = new List<Tarif>();
    public ICollection<Voyage> Voyages { get; set; } = new List<Voyage>();

    // Non stocké : "Ville A -> Ville B" (villes chargées avec Include)
    public string Libelle => $"{VilleDepart?.Nom} -> {VilleArrivee?.Nom}";
}
