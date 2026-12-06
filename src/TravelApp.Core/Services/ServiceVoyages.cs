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
}
}
}
