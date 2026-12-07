using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;
using TravelApp.Itineraire;

namespace TravelApp.Core.Services;

// Toutes les opérations sur les voyages.
// La distance et le tracé sont calculés UNE SEULE FOIS à la création,
// puis enregistrés dans la table Voyages.
public class ServiceVoyages
{
    private readonly ContexteTravel _contexte;
    private readonly ServiceItineraire _itineraire;
    private readonly ServiceJournal _journal;

    public ServiceVoyages(
        ContexteTravel contexte,
        ServiceItineraire itineraire,
        ServiceJournal journal)
    {
        _contexte = contexte;
        _itineraire = itineraire;
        _journal = journal;
    }

    // Toutes les villes (avec leur pays) pour les listes déroulantes.
    public Task<List<Ville>> ListerVillesAsync()
    {
        return _contexte.Villes
            .AsNoTracking()
            .Include(v => v.Pays)
            .OrderBy(v => v.Nom)
            .ToListAsync();
    }

    // Tous les véhicules pour la liste déroulante.
    public Task<List<Vehicule>> ListerVehiculesAsync()
    {
        return _contexte.Vehicules
            .AsNoTracking()
            .Include(v => v.TypeTransport)
            .OrderBy(v => v.Immatriculation)
            .ToListAsync();
    }

    // Tous les voyages, du plus récent au plus ancien.
    public Task<List<Voyage>> ListerVoyagesAsync()
    {
        return _contexte.Voyages
            .AsNoTracking()
            .Include(v => v.VilleDepart)
            .Include(v => v.VilleArrivee)
            .Include(v => v.Vehicule)
            .OrderByDescending(v => v.DateDepart)
            .ToListAsync();
    }

    public async Task<Voyage> CreerAsync(
        int villeDepartId,
        int villeArriveeId,
        DateTime dateDepart,
        decimal tarif,
        int placesTotal,
        int? vehiculeId,
        string statut)
    {
        // ----- Vérifications simples avant d'enregistrer -----
        if (villeDepartId == villeArriveeId)
        {
            throw new InvalidOperationException("La ville de départ et la ville d'arrivée doivent être différentes.");
        }

        if (tarif < 0)
        {
            throw new InvalidOperationException("Le tarif ne peut pas être négatif.");
        }

        if (placesTotal <= 0)
        {
            throw new InvalidOperationException("Le nombre de places doit être supérieur à zéro.");
        }

        var villeDepart = await _contexte.Villes.FindAsync(villeDepartId);
        if (villeDepart is null)
        {
            throw new InvalidOperationException("Ville de départ introuvable.");
        }

        var villeArrivee = await _contexte.Villes.FindAsync(villeArriveeId);
        if (villeArrivee is null)
        {
            throw new InvalidOperationException("Ville d'arrivée introuvable.");
        }

        Vehicule? vehicule = null;
        if (vehiculeId is not null)
        {
            vehicule = await _contexte.Vehicules.FindAsync(vehiculeId);
            if (vehicule is null)
            {
                throw new InvalidOperationException("Véhicule introuvable.");
            }

            if (placesTotal > vehicule.Capacite)
            {
                throw new InvalidOperationException(
                    $"Ce véhicule ne possède que {vehicule.Capacite} places.");
            }
        }

        // ----- Calcul de l'itinéraire (OSRM ou estimation) -----
        // OSRM peut proposer plusieurs routes : la première est la principale.
        var routes = await _itineraire.CalculerRoutesAsync(
            new Position(villeDepart.Latitude, villeDepart.Longitude),
            new Position(villeArrivee.Latitude, villeArrivee.Longitude));

        var resultat = routes[0];

        // Une route qui a presque la même distance (moins de 1 km ou 1 % d'écart)
        // suit en réalité la même route : ce n'est pas une vraie alternative.
        var ecartMinimumKm = Math.Max(1.0, resultat.DistanceKm * 0.01);

        // On garde au maximum 3 alternatives, seulement si leur distance reste
        // raisonnable (au plus 15 % plus longue que la route principale).
        var alternatives = routes
            .Skip(1)
            .Where(r => r.DistanceKm <= resultat.DistanceKm * 1.15)
            .Where(r => r.DistanceKm - resultat.DistanceKm >= ecartMinimumKm)
            .OrderBy(r => r.DistanceKm)
            .Take(3)
            .Select(r => new RouteAlternative
            {
                DistanceKm = Math.Round(r.DistanceKm, 1),
                DureeMinutes = r.DureeMinutes,
                Geometrie = r.Geometrie,
            })
            .ToList();

        // ----- Enregistrement du voyage -----
        var voyage = new Voyage
        {
            Reference = await CreerReferenceAsync(),
            VilleDepartId = villeDepart.Id,
            VilleArriveeId = villeArrivee.Id,
            DateDepart = dateDepart,
            DateArrivee = dateDepart.AddMinutes(resultat.DureeMinutes),
            Tarif = tarif,
            PlacesTotal = placesTotal,
            VehiculeId = vehicule?.Id,
            Statut = statut,
            DistanceKm = Math.Round(resultat.DistanceKm, 1),
            DureeMinutes = resultat.DureeMinutes,
            Geometrie = resultat.Geometrie,
            ItineraireEstime = resultat.Estime,
            AlternativesJson = alternatives.Count > 0
                ? JsonSerializer.Serialize(alternatives)
                : null,
        };

        _contexte.Voyages.Add(voyage);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Création voyage",
            "Voyage",
            voyage.Id,
            $"{voyage.Reference} — {villeDepart.Nom} → {villeArrivee.Nom}");

        // On relit le voyage avec ses villes pour l'afficher tout de suite.
        return await _contexte.Voyages
            .AsNoTracking()
            .Include(v => v.VilleDepart)
            .Include(v => v.VilleArrivee)
            .Include(v => v.Vehicule)
            .FirstAsync(v => v.Id == voyage.Id);
    }

    // Référence lisible du type V-20261206-001.
    private async Task<string> CreerReferenceAsync()
    {
        var prefixe = $"V-{DateTime.Now:yyyyMMdd}-";
        var nombre = await _contexte.Voyages.CountAsync(v => v.Reference.StartsWith(prefixe));
        return prefixe + (nombre + 1).ToString("000");
    }

    public async Task SupprimerAsync(int voyageId)
    {
        var voyage = await _contexte.Voyages.FindAsync(voyageId);
        if (voyage is null)
        {
            throw new InvalidOperationException("Voyage introuvable.");
        }

        // On refuse la suppression si des réservations existent.
        if (await _contexte.Reservations.AnyAsync(r => r.VoyageId == voyageId))
        {
            throw new InvalidOperationException(
                "Impossible : des réservations existent pour ce voyage.");
        }

        _contexte.Voyages.Remove(voyage);
        await _contexte.SaveChangesAsync();

        await _journal.EnregistrerAsync(
            "Suppression voyage", "Voyage", voyageId, voyage.Reference);
    }
}
