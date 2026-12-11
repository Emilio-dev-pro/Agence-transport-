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
        _db = db;
    }

    // Ajoute une ligne dans le journal d'activite.
    public async Task Enregistrer(int utilisateurId, string action, string entite, int entiteId = 0, string details = "")
    {
        var ligne = new JournalActivite
        {
            UtilisateurId = utilisateurId,
            Action = action,
            Entite = entite,
            EntiteId = entiteId,
            Details = details,
            DateAction = DateTime.Now
        };
        _db.Set<JournalActivite>().Add(ligne);
        await _db.SaveChangesAsync();
    }

    // Liste le journal, du plus recent au plus ancien, avec filtres facultatifs.
    public async Task<List<JournalActivite>> Lister(DateTime? debut = null, DateTime? fin = null, int? utilisateurId = null, string entite = "", int limite = 500)
    {
        var requete = _db.Set<JournalActivite>().AsNoTracking().AsQueryable();

        if (debut.HasValue)
            requete = requete.Where(j => j.DateAction >= debut.Value.Date);
        if (fin.HasValue)
            requete = requete.Where(j => j.DateAction < fin.Value.Date.AddDays(1));
        if (utilisateurId.HasValue)
            requete = requete.Where(j => j.UtilisateurId == utilisateurId.Value);
        if (!string.IsNullOrWhiteSpace(entite))
            requete = requete.Where(j => j.Entite == entite);

        return await requete.OrderByDescending(j => j.DateAction).Take(limite).ToListAsync();
    }
}