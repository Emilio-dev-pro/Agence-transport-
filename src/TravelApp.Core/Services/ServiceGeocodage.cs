using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace TravelApp.Core.Services;

// Retrouve les coordonnées GPS d'une ville grâce à Nominatim (OpenStreetMap).
// Service gratuit, sans clé d'API. Il demande environ une requête par seconde
// au maximum, ce qui suffit pour ajouter des villes de temps en temps.
public class ServiceGeocodage
{
    private readonly HttpClient _client;

    public ServiceGeocodage(HttpClient client)
    {
        _client = client;
    }

    // Retourne (latitude, longitude), ou null si la ville n'est pas trouvée.
    public async Task<(double Latitude, double Longitude)?> ChercherAsync(string nomVille, string pays)
    {
        var recherche = Uri.EscapeDataString($"{nomVille}, {pays}");
        var url = "https://nominatim.openstreetmap.org/search" +
                  $"?q={recherche}&format=jsonv2&limit=1&accept-language=fr";

        using var reponse = await _client.GetAsync(url);
        reponse.EnsureSuccessStatusCode();

        var resultats = await reponse.Content.ReadFromJsonAsync<List<ResultatNominatim>>();
        var premier = resultats?.FirstOrDefault();
}
}
