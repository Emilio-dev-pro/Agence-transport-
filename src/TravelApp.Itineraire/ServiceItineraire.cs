namespace TravelApp.Itineraire;

// Ce service choisit automatiquement le bon moteur :
// 1) OSRM (trajet réel) si Internet et le serveur répondent,
// 2) sinon Haversine (estimation) pour ne jamais bloquer l'utilisateur.
public class ServiceItineraire
{
    private readonly MoteurOsrm _osrm;
    private readonly MoteurHaversine _haversine;

    public ServiceItineraire(MoteurOsrm osrm, MoteurHaversine haversine)
    {
        _osrm = osrm;
        _haversine = haversine;
    }

    public async Task<ResultatItineraire> CalculerAsync(
        Position depart,
        Position arrivee,
        IReadOnlyList<Position>? etapes = null,
        CancellationToken annulation = default)
    {
        etapes ??= Array.Empty<Position>();

        try
        {
            var resultatOsrm = await _osrm.CalculerAsync(depart, arrivee, etapes, annulation);
            if (resultatOsrm is not null)
            {
                return resultatOsrm;
            }
        }
        catch (Exception)
        {
            // Internet coupé, serveur muet (délai dépassé), adresse invalide...
            // On continue silencieusement vers l'estimation.
        }

        var estimation = await _haversine.CalculerAsync(depart, arrivee, etapes, annulation);
        return estimation!; // Haversine renvoie toujours un résultat.
    }

    // Même principe que CalculerAsync, mais renvoie toutes les routes trouvées.
    public async Task<List<ResultatItineraire>> CalculerRoutesAsync(
        Position depart,
        Position arrivee,
        IReadOnlyList<Position>? etapes = null,
        CancellationToken annulation = default)
    {
        etapes ??= Array.Empty<Position>();

        try
        {
            var routesOsrm = await _osrm.CalculerRoutesAsync(depart, arrivee, etapes, annulation);
            if (routesOsrm is { Count: > 0 })
            {
                return routesOsrm;
            }
        }
        catch (Exception)
        {
            // Même secours que CalculerAsync : on passe à l'estimation.
        }

        var estimation = await _haversine.CalculerRoutesAsync(depart, arrivee, etapes, annulation);
        return estimation!; // Haversine renvoie toujours au moins une route.
    }
}
