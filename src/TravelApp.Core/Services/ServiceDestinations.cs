using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Toutes les opérations sur les destinations :
// pays, villes et lieux touristiques.
public class ServiceDestinations
{
    private readonly ContexteTravel _contexte;

    public ServiceDestinations(ContexteTravel contexte)
    {
        _contexte = contexte;
    }

    // ---------------- PAYS ----------------

    public Task<List<Pays>> ListerPaysAsync()
    {
        return _contexte.Pays
            .AsNoTracking()
            .OrderBy(p => p.Nom)
            .ToListAsync();
    }

    public async Task AjouterPaysAsync(string nom)
    {
        nom = nom.Trim();

        if (nom.Length == 0)
        {
            throw new InvalidOperationException("Le nom du pays est obligatoire.");
        }

        if (await _contexte.Pays.AnyAsync(p => p.Nom == nom))
        {
            throw new InvalidOperationException($"Le pays « {nom} » existe déjà.");
        }

        _contexte.Pays.Add(new Pays { Nom = nom });
        await _contexte.SaveChangesAsync();
    }

    public async Task SupprimerPaysAsync(int paysId)
    {
        var pays = await _contexte.Pays.FindAsync(paysId);
        if (pays is null)
        {
            throw new InvalidOperationException("Pays introuvable.");
        }

        // On refuse si le pays contient encore des villes.
        if (await _contexte.Villes.AnyAsync(v => v.PaysId == paysId))
        {
            throw new InvalidOperationException("Impossible : ce pays contient des villes.");
        }

        _contexte.Pays.Remove(pays);
        await _contexte.SaveChangesAsync();
    }

    // ---------------- VILLES ----------------

    public Task<List<Ville>> ListerVillesAsync(int paysId)
    {
        return _contexte.Villes
            .AsNoTracking()
            .Where(v => v.PaysId == paysId)
            .OrderBy(v => v.Nom)
            .ToListAsync();
    }

    public async Task AjouterVilleAsync(int paysId, string nom, double latitude, double longitude)
    {
        nom = nom.Trim();

        if (nom.Length == 0)
        {
            throw new InvalidOperationException("Le nom de la ville est obligatoire.");
        }

        if (latitude < -90 || latitude > 90 || longitude < -180 || longitude > 180)
        {
            throw new InvalidOperationException(
                "Coordonnées invalides : latitude entre -90 et 90, longitude entre -180 et 180.");
        }

        if (await _contexte.Villes.AnyAsync(v => v.PaysId == paysId && v.Nom == nom))
        {
            throw new InvalidOperationException($"La ville « {nom} » existe déjà dans ce pays.");
        }

        _contexte.Villes.Add(new Ville
        {
            PaysId = paysId,
            Nom = nom,
            Latitude = latitude,
            Longitude = longitude,
        });
        await _contexte.SaveChangesAsync();
    }

    public async Task SupprimerVilleAsync(int villeId)
    {
        var ville = await _contexte.Villes.FindAsync(villeId);
        if (ville is null)
        {
            throw new InvalidOperationException("Ville introuvable.");
        }

        // On refuse si la ville est utilisée quelque part.
        var contientDesLieux = await _contexte.LieuxTouristiques.AnyAsync(l => l.VilleId == villeId);
        var utiliseeParVoyage = await _contexte.Voyages
            .AnyAsync(v => v.VilleDepartId == villeId || v.VilleArriveeId == villeId);
        var utiliseeParEtape = await _contexte.EtapesVoyage.AnyAsync(e => e.VilleId == villeId);

        if (contientDesLieux || utiliseeParVoyage || utiliseeParEtape)
        {
            throw new InvalidOperationException(
                "Impossible : cette ville est utilisée par des lieux ou des voyages.");
        }

        _contexte.Villes.Remove(ville);
        await _contexte.SaveChangesAsync();
    }

    // ---------------- LIEUX TOURISTIQUES ----------------

    public Task<List<LieuTouristique>> ListerLieuxAsync(int villeId)
    {
        return _contexte.LieuxTouristiques
            .AsNoTracking()
            .Where(l => l.VilleId == villeId)
            .OrderBy(l => l.Nom)
            .ToListAsync();
    }

    public async Task AjouterLieuAsync(int villeId, string nom, string? description)
    {
        nom = nom.Trim();

        if (nom.Length == 0)
        {
            throw new InvalidOperationException("Le nom du lieu est obligatoire.");
        }

        if (await _contexte.LieuxTouristiques.AnyAsync(l => l.VilleId == villeId && l.Nom == nom))
        {
            throw new InvalidOperationException($"Le lieu « {nom} » existe déjà dans cette ville.");
        }

        _contexte.LieuxTouristiques.Add(new LieuTouristique
        {
            VilleId = villeId,
            Nom = nom,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        });
        await _contexte.SaveChangesAsync();
    }

    public async Task SupprimerLieuAsync(int lieuId)
    {
        var lieu = await _contexte.LieuxTouristiques.FindAsync(lieuId);
        if (lieu is null)
        {
            throw new InvalidOperationException("Lieu introuvable.");
        }

        _contexte.LieuxTouristiques.Remove(lieu);
        await _contexte.SaveChangesAsync();
    }
}
