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
        Position depart,
        Position arrivee,
        IReadOnlyList<Position> etapes,
        CancellationToken annulation = default)
    {
        var points = new List<Position> { depart };
        points.AddRange(etapes);
        points.Add(arrivee);

        // On additionne la distance de chaque segment.
        double distanceKm = 0;
        for (int i = 1; i < points.Count; i++)
        {
            distanceKm += DistanceEnKm(points[i - 1], points[i]);
        }

        // Facteur 1,22 : "détour moyen" entre vol d'oiseau et route réelle.
        distanceKm *= 1.22;

        // Durée = distance / vitesse (en heures), convertie en minutes.
        var dureeMinutes = distanceKm / _vitesseKmh * 60.0;

        // Tracé simplifié : une ligne droite entre chaque point.
        var coordonnees = string.Join(",", points.Select(p =>
            "[" + p.Longitude.ToString(CultureInfo.InvariantCulture) + "," +
            p.Latitude.ToString(CultureInfo.InvariantCulture) + "]"));

        var geometrie = "{\"type\":\"LineString\",\"coordinates\":[" + coordonnees + "]}";

        var resultat = new ResultatItineraire
        {
            DistanceKm = Math.Round(distanceKm, 1),
            DureeMinutes = (int)Math.Round(dureeMinutes),
            Geometrie = geometrie,
            Estime = true,
            Fournisseur = "Estimation (Haversine)",
        };

        return Task.FromResult<ResultatItineraire?>(resultat);
    }

    public async Task<List<ResultatItineraire>?> CalculerRoutesAsync(
        Position depart,
        Position arrivee,
        IReadOnlyList<Position> etapes,
        CancellationToken annulation = default)
    {
        // Une estimation ne connaît qu'une seule route : la ligne directe.
        var resultat = await CalculerAsync(depart, arrivee, etapes, annulation);
        return resultat is null ? null : new List<ResultatItineraire> { resultat };
    }

    // Formule de Haversine : distance en kilomètres entre deux coordonnées.
    private static double DistanceEnKm(Position a, Position b)
    {
        const double rayonTerreKm = 6371.0;

        var dLat = EnRadians(b.Latitude - a.Latitude);
        var dLon = EnRadians(b.Longitude - a.Longitude);

        var lat1 = EnRadians(a.Latitude);
        var lat2 = EnRadians(b.Latitude);

        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        return 2.0 * rayonTerreKm * Math.Asin(Math.Sqrt(h));
    }

    private static double EnRadians(double degres)
    {
        return degres * Math.PI / 180.0;
    }
}
