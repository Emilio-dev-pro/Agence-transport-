// Propriétaire : Membre 2
// Données de la carte de simulation (README, section 10), fournies par
// CarteService et dessinées par MapControl (membre 3).
// X et Y sont en pixels de l'image Assets/carte.png.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Dtos;

public enum TypePointTrajet
{
    Depart,
    Arret,
    Arrivee
}

/// <summary>Un point du tracé : ville de départ, arrêt ou ville d'arrivée.</summary>
public class PointTrajetDto
{
    public int VilleId { get; set; }
    public string Ville { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }

    /// <summary>Faux si la ville n'a pas encore été placée sur la carte (0, 0).</summary>
    public bool EstPlacee => X != 0 || Y != 0;

    /// <summary>0 = départ, 1..n = arrêts, n + 1 = arrivée.</summary>
    public int Ordre { get; set; }
    public TypePointTrajet Type { get; set; }
    public decimal DistanceDepuisDepartKm { get; set; }
    public int MinutesDepuisDepart { get; set; }

    /// <summary>Heure de passage prévue (seulement pour la carte d'un voyage).</summary>
    public DateTime? HeurePrevue { get; set; }
}

/// <summary>Carte d'un voyage : tracé et position simulée du bus.</summary>
public class CarteVoyageDto
{
    public int VoyageId { get; set; }
    public string Trajet { get; set; } = string.Empty;
    public StatutVoyage Statut { get; set; }
    public DateTime DateHeureDepart { get; set; }
    public DateTime DateHeureArriveePrevue { get; set; }
    public decimal DistanceTotaleKm { get; set; }
    public int DureeMinutes { get; set; }
    public List<PointTrajetDto> Points { get; set; } = new();

    /// <summary>
    /// Avancement de 0 à 1 : Planifié = 0 (au départ), Terminé = 1 (à
    /// l'arrivée), En cours = temps écoulé / durée prévue.
    /// </summary>
    public double Progression { get; set; }

    /// <summary>Position simulée du bus sur l'image (interpolée entre deux points).</summary>
    public double PositionBusX { get; set; }
    public double PositionBusY { get; set; }

    /// <summary>Dernier point atteint (ou point de départ).</summary>
    public string DernierPointAtteint { get; set; } = string.Empty;
}
