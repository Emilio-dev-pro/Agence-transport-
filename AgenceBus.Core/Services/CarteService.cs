// Propriétaire : Membre 2
// Données de la carte de simulation, entièrement locales : position des
// villes (PosX, PosY en pixels de Assets/carte.png), tracé départ -> arrêts
// -> arrivée, et position simulée du bus d'un voyage.

using AgenceBus.Core.Data;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class CarteService
{
    private readonly AppDbContext _db;

    public CarteService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Points du trajet dans l'ordre : ville de départ (ordre 0), arrêts,
    /// ville d'arrivée (dernier ordre), avec distances et minutes depuis le départ.
    /// </summary>
    public async Task<List<PointTrajetDto>> ObtenirPointsTrajet(int trajetId)
    {
        Trajet trajet = await ChargerTrajet(trajetId);
        return ConstruirePoints(trajet, null);
    }

    /// <summary>
    /// Carte d'un voyage : tracé avec heures de passage prévues et position
    /// simulée du bus selon le statut et l'heure (<paramref name="maintenant"/>,
    /// par défaut l'heure actuelle).
    /// </summary>
    public async Task<CarteVoyageDto> ObtenirCarteVoyage(int voyageId, DateTime? maintenant = null)
    {
        Voyage voyage = await _db.Voyages.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == voyageId)
            ?? throw new InvalidOperationException("Voyage introuvable.");
        Trajet trajet = await ChargerTrajet(voyage.TrajetId);
        List<PointTrajetDto> points = ConstruirePoints(trajet, voyage.DateHeureDepart);

        double duree = Math.Max(1, (voyage.DateHeureArriveePrevue - voyage.DateHeureDepart).TotalMinutes);
        double progression = voyage.Statut switch
        {
            StatutVoyage.Termine => 1,
            StatutVoyage.EnCours => Math.Clamp(
                ((maintenant ?? DateTime.Now) - voyage.DateHeureDepart).TotalMinutes / duree, 0, 1),
            _ => 0 // Planifie ou Annule : au départ
        };

        var carte = new CarteVoyageDto
        {
            VoyageId = voyage.Id,
            Trajet = trajet.Libelle,
            Statut = voyage.Statut,
            DateHeureDepart = voyage.DateHeureDepart,
            DateHeureArriveePrevue = voyage.DateHeureArriveePrevue,
            DistanceTotaleKm = trajet.DistanceKm,
            DureeMinutes = trajet.DureeMinutes,
            Points = points,
            Progression = progression
        };
        PlacerBus(carte, progression * trajet.DureeMinutes);
        return carte;
    }

    /// <summary>Villes pas encore placées sur la carte (position 0, 0).</summary>
    public async Task<List<Ville>> VillesNonPlacees()
        => await _db.Villes.AsNoTracking()
            .Where(v => v.PosX == 0 && v.PosY == 0)
            .OrderBy(v => v.Nom)
            .ToListAsync();

    private async Task<Trajet> ChargerTrajet(int trajetId)
        => await _db.Trajets
               .AsNoTracking()
               .Include(t => t.VilleDepart)
               .Include(t => t.VilleArrivee)
               .Include(t => t.Arrets.OrderBy(a => a.Ordre)).ThenInclude(a => a.Ville)
               .FirstOrDefaultAsync(t => t.Id == trajetId)
           ?? throw new InvalidOperationException("Trajet introuvable.");

    private static List<PointTrajetDto> ConstruirePoints(Trajet trajet, DateTime? depart)
    {
        var points = new List<PointTrajetDto>
        {
            Point(trajet.VilleDepart, 0, TypePointTrajet.Depart, 0, 0, depart)
        };
        foreach (ArretTrajet a in trajet.Arrets.OrderBy(a => a.Ordre))
            points.Add(Point(a.Ville, points.Count, TypePointTrajet.Arret,
                a.DistanceDepuisDepartKm, a.MinutesDepuisDepart, depart));
        points.Add(Point(trajet.VilleArrivee, points.Count, TypePointTrajet.Arrivee,
            trajet.DistanceKm, trajet.DureeMinutes, depart));
        return points;
    }

    private static PointTrajetDto Point(Ville ville, int ordre, TypePointTrajet type,
        decimal distance, int minutes, DateTime? depart) => new()
    {
        VilleId = ville.Id,
        Ville = ville.Nom,
        X = ville.PosX,
        Y = ville.PosY,
        Ordre = ordre,
        Type = type,
        DistanceDepuisDepartKm = distance,
        MinutesDepuisDepart = minutes,
        HeurePrevue = depart?.AddMinutes(minutes)
    };

    // Le bus avance entre deux points au prorata du temps prévu entre eux.
    private static void PlacerBus(CarteVoyageDto carte, double minutesEcoulees)
    {
        List<PointTrajetDto> p = carte.Points;
        for (int i = 0; i < p.Count - 1; i++)
        {
            PointTrajetDto a = p[i], b = p[i + 1];
            if (minutesEcoulees <= b.MinutesDepuisDepart || i == p.Count - 2)
            {
                double troncon = Math.Max(1, b.MinutesDepuisDepart - a.MinutesDepuisDepart);
                double t = Math.Clamp((minutesEcoulees - a.MinutesDepuisDepart) / troncon, 0, 1);
                carte.PositionBusX = a.X + (b.X - a.X) * t;
                carte.PositionBusY = a.Y + (b.Y - a.Y) * t;
                carte.DernierPointAtteint = t >= 1 ? b.Ville : a.Ville;
                return;
            }
        }
    }
}
