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
}
