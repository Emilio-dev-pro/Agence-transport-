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

        await using var flux = await reponse.Content.ReadAsStreamAsync(annulation);
        using var document = await JsonDocument.ParseAsync(flux, cancellationToken: annulation);

        var racine = document.RootElement;

        // OSRM répond "Ok" seulement s'il a trouvé une route.
        if (racine.GetProperty("code").GetString() != "Ok")
        {
            return null;
        }

        var routes = racine.GetProperty("routes");
        if (routes.GetArrayLength() == 0)
        {
            return null;
        }

        // On convertit toutes les routes reçues (la première = la principale).
        var resultats = new List<ResultatItineraire>();
        foreach (var route in routes.EnumerateArray())
        {
            var distanceMetres = route.GetProperty("distance").GetDouble();
            var dureeSecondes = route.GetProperty("duration").GetDouble();
            var geometrie = route.GetProperty("geometry").GetRawText();

            resultats.Add(new ResultatItineraire
            {
                DistanceKm = Math.Round(distanceMetres / 1000.0, 1),
                DureeMinutes = (int)Math.Round(dureeSecondes / 60.0),
                Geometrie = geometrie,
                Estime = false,
                Fournisseur = "OSRM",
            });
        }

        return resultats;
    }
}
