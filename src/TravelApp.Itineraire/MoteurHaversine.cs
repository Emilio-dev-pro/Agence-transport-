using System.Globalization;

namespace TravelApp.Itineraire;

// Moteur de secours : calcule une estimation sans Internet.
// Méthode Haversine = distance à vol d'oiseau entre deux points du globe,
// à laquelle on ajoute 22 % pour tenir compte des détours de la route.
public class MoteurHaversine : IMoteurItineraire
{
    // Vitesse moyenne supposée, en km/h.
    private readonly double _vitesseKmh;

    public MoteurHaversine(double vitesseKmh)
    {
        _vitesseKmh = vitesseKmh;
    }

    public Task<ResultatItineraire?> CalculerAsync(
}
