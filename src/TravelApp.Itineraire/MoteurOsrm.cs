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
}
