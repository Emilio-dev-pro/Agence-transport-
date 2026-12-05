namespace TravelApp.Itineraire;

// Une route alternative proposée par OSRM.
// Elle est enregistrée en JSON dans la base (colonne Voyages.AlternativesJson)
// pour ne pas rappeler Internet à chaque affichage.
public class RouteAlternative
{
    public double DistanceKm { get; set; }
    public int DureeMinutes { get; set; }

    // Tracé de la route au format GeoJSON.
    public string Geometrie { get; set; } = "";
}
