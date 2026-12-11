// Propriétaire : Membre 2
// Objets échangés entre l'interface (membre 3) et VoyageService.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Dtos;

/// <summary>Formulaire de création / modification d'un voyage.</summary>
public class VoyageSaisie
{
    public int TrajetId { get; set; }
    public int BusId { get; set; }
    public int ChauffeurId { get; set; }
    public DateTime DateHeureDepart { get; set; }
}

/// <summary>Filtres de ListerVoyages (tous facultatifs, combinés par ET).</summary>
public class VoyageFilter
{
    public DateTime? DepartDu { get; set; }       // date de départ, bornes incluses
    public DateTime? DepartAu { get; set; }
    public int? TrajetId { get; set; }
    public int? VilleDepartId { get; set; }
    public int? VilleArriveeId { get; set; }
    public StatutVoyage? Statut { get; set; }
    public TypeBus? TypeBus { get; set; }
    public int? BusId { get; set; }
    public int? ChauffeurId { get; set; }

    /// <summary>Texte cherché dans les villes, l'immatriculation et le nom du chauffeur.</summary>
    public string? Recherche { get; set; }

    /// <summary>
    /// Seulement les voyages ouverts à la vente : planifiés, départ futur et
    /// au moins une place libre (écran "Voyages disponibles" du caissier).
    /// </summary>
    public bool SeulementReservables { get; set; }

    public int Limite { get; set; } = 500;
}

/// <summary>Ligne de la liste des voyages.</summary>
public class VoyageListItemDto
{
    public int Id { get; set; }
    public int TrajetId { get; set; }
    public string Trajet { get; set; } = string.Empty;          // "Ville A -> Ville B"
    public string VilleDepart { get; set; } = string.Empty;
    public string VilleArrivee { get; set; } = string.Empty;
    public DateTime DateHeureDepart { get; set; }
    public DateTime DateHeureArriveePrevue { get; set; }
    public int BusId { get; set; }
    public string BusImmatriculation { get; set; } = string.Empty;
    public TypeBus TypeBus { get; set; }
    public int Capacite { get; set; }
    public int ChauffeurId { get; set; }
    public string ChauffeurNom { get; set; } = string.Empty;
    public decimal PrixUnitaire { get; set; }
    public StatutVoyage Statut { get; set; }
    public int PlacesOccupees { get; set; }
    public int PlacesLibres => Math.Max(0, Capacite - PlacesOccupees);

    /// <summary>Taux d'occupation de 0 à 100.</summary>
    public double TauxOccupation => Capacite == 0 ? 0 : Math.Round(100.0 * PlacesOccupees / Capacite, 1);
}
