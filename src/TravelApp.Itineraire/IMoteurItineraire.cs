namespace TravelApp.Itineraire;

// Contrat commun à tous les moteurs d'itinéraire.
// L'application ne connaît que cette interface : elle ne sait pas
// si le calcul vient d'OSRM (Internet) ou de Haversine (secours).
public interface IMoteurItineraire
{
    // depart + etapes intermédiaires + arrivee -> distance, durée et tracé.
    // Retourne null si ce moteur n'a pas pu calculer (ex. pas de route).
    Task<ResultatItineraire?> CalculerAsync(
        Position depart,
        Position arrivee,
        IReadOnlyList<Position> etapes,
        CancellationToken annulation = default);

    // Même calcul, mais renvoie TOUTES les routes proposées par le moteur
    // (la première = la principale, les suivantes = les alternatives).
    // Retourne null si le moteur n'a pas pu calculer.
    Task<List<ResultatItineraire>?> CalculerRoutesAsync(
        Position depart,
        Position arrivee,
        IReadOnlyList<Position> etapes,
        CancellationToken annulation = default);
}
