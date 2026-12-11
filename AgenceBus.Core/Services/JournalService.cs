// Proprietaire : Membre 4
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgenceBus.Core.Data;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class JournalService
{
    private readonly AppDbContext _db;

    public JournalService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public async Task Enregistrer(int utilisateurId, string action, string entite, int entiteId, string details = "")
    {
        if (string.IsNullOrWhiteSpace(action) || string.IsNullOrWhiteSpace(entite))
            return;

        var entree = new JournalActivite
        {
            UtilisateurId = utilisateurId,
            Action = action.Trim(),
            Entite = entite.Trim(),
            EntiteId = entiteId,
            Details = details?.Trim() ?? string.Empty,
            DateAction = DateTime.UtcNow
        };
        _db.Set<JournalActivite>().Add(entree);
        await _db.SaveChangesAsync();
    }

    public async Task<List<JournalActivite>> ListerRecents(int limite = 100)
    {
        int taille = limite <= 0 ? 50 : Math.Min(limite, 500);
        return await _db.Set<JournalActivite>()
            .AsNoTracking()
            .OrderByDescending(j => j.DateAction)
            .Take(taille)
            .ToListAsync();
    }

    public async Task<List<JournalActivite>> ListerParUtilisateur(int utilisateurId)
    {
        return await _db.Set<JournalActivite>()
            .AsNoTracking()
            .Where(j => j.UtilisateurId == utilisateurId)
            .OrderByDescending(j => j.DateAction)
            .ToListAsync();
    }

    public async Task<List<JournalActivite>> ListerParEntite(string entite, int entiteId)
    {
        return await _db.Set<JournalActivite>()
            .AsNoTracking()
            .Where(j => j.Entite == entite && j.EntiteId == entiteId)
            .OrderByDescending(j => j.DateAction)
            .ToListAsync();
    }
}
