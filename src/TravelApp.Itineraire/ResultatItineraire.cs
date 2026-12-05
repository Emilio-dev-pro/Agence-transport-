namespace TravelApp.Itineraire;

// Le résultat renvoyé par un moteur d'itinéraire.
public class ResultatItineraire
{
    // Distance routière en kilomètres.
    public double DistanceKm { get; set; }

    // Durée estimée en minutes.
    public int DureeMinutes { get; set; }

    // Tracé de la route au format GeoJSON (texte), à dessiner sur la carte.
    public string Geometrie { get; set; } = "";

    // Vrai quand la distance est une simple estimation (moteur de secours).
    // L'interface affiche alors "≈" pour ne pas faire croire à un vrai trajet.
    public bool Estime { get; set; }

    // Nom du moteur utilisé ("OSRM" ou "Estimation (Haversine)").
    public string Fournisseur { get; set; } = "";
}
