using System.Globalization;
using System.Text.Json;

namespace TravelApp.Itineraire;

// Moteur principal : interroge le serveur public OSRM (données OpenStreetMap).
// OSRM renvoie la vraie distance routière, la durée et le tracé à dessiner.
public class MoteurOsrm : IMoteurItineraire
{
    private readonly HttpClient _client;
    private readonly string _adresse;

    public MoteurOsrm(HttpClient client, string adresse)
    {
        _client = client;
        // TrimEnd retire un éventuel "/" final dans l'adresse.
        _adresse = adresse.TrimEnd('/');

        // Le serveur public OSRM refuse les requêtes sans User-Agent (erreur 403).
        if (!_client.DefaultRequestHeaders.UserAgent.Any())
        {
            _client.DefaultRequestHeaders.UserAgent.ParseAdd("TravelApp/1.0 (projet scolaire)");
        }
    }

    public async Task<ResultatItineraire?> CalculerAsync(
        Position depart,
        Position arrivee,
        IReadOnlyList<Position> etapes,
        CancellationToken annulation = default)
    {
        var routes = await CalculerRoutesAsync(depart, arrivee, etapes, annulation);
        return routes is { Count: > 0 } ? routes[0] : null;
    }

    public async Task<List<ResultatItineraire>?> CalculerRoutesAsync(
        Position depart,
        Position arrivee,
        IReadOnlyList<Position> etapes,
        CancellationToken annulation = default)
    {
        // OSRM attend les coordonnées au format : longitude,latitude;longitude,latitude...
        var points = new List<Position> { depart };
        points.AddRange(etapes);
        points.Add(arrivee);

        var coordonnees = string.Join(";", points.Select(p =>
            p.Longitude.ToString(CultureInfo.InvariantCulture) + "," +
            p.Latitude.ToString(CultureInfo.InvariantCulture)));

        // overview=full : renvoie le tracé complet ; geometries=geojson : format lisible.
        // alternatives=3 : demande à OSRM jusqu'à 3 routes différentes en plus de la principale.
        var url = $"{_adresse}/route/v1/driving/{coordonnees}?overview=full&geometries=geojson&alternatives=3";

        using var reponse = await _client.GetAsync(url, annulation);
        if (!reponse.IsSuccessStatusCode)
        {
            return null;
        }
}
}
