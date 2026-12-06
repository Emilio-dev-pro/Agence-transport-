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
}
