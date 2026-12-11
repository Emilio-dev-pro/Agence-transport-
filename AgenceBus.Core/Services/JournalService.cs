// Propriétaire : Membre 4
// Journal d'activité : qui a fait quoi, quand. Tous les services qui
// modifient des données y écrivent après les actions importantes.

using AgenceBus.Core.Data;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

/// <summary>Une ligne du journal pour l'affichage.</summary>
public class JournalLigneDto
{
    public int Id { get; set; }
    public DateTime DateAction { get; set; }
    public string Utilisateur { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Entite { get; set; } = string.Empty;
    public int? EntiteId { get; set; }
    public string Details { get; set; } = string.Empty;
}

public class JournalService
{
    private readonly AppDbContext _db;

    public JournalService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    /// <summary>Ajoute une ligne au journal (enregistrée immédiatement).</summary>
    public async Task Enregistrer(int? utilisateurId, string action, string entite, int? entiteId, string? details = null)
    {
        if (string.IsNullOrWhiteSpace(action) || string.IsNullOrWhiteSpace(entite))
            return;

        _db.JournalActivites.Add(new JournalActivite
        {
            UtilisateurId = utilisateurId,
            Action = action.Trim(),
            Entite = entite.Trim(),
            EntiteId = entiteId,
            Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim(),
            DateAction = DateTime.Now
        });
        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// Journal filtré (du / au inclus, utilisateur, texte cherché dans
    /// l'action, l'entité ou les détails), le plus récent d'abord.
    /// </summary>
    public async Task<List<JournalLigneDto>> Lister(
        DateTime? du = null, DateTime? au = null, int? utilisateurId = null,
        string? recherche = null, int limite = 500)
    {
        var requete = _db.JournalActivites.AsNoTracking().AsQueryable();

        if (du != null)
            requete = requete.Where(j => j.DateAction >= du.Value.Date);
        if (au != null)
        {
            DateTime fin = au.Value.Date.AddDays(1);
            requete = requete.Where(j => j.DateAction < fin);
        }
        if (utilisateurId != null)
            requete = requete.Where(j => j.UtilisateurId == utilisateurId);
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string t = recherche.Trim();
            requete = requete.Where(j => j.Action.Contains(t) || j.Entite.Contains(t)
                                         || (j.Details != null && j.Details.Contains(t)));
        }

        return await requete
            .OrderByDescending(j => j.DateAction).ThenByDescending(j => j.Id)
            .Take(Math.Clamp(limite, 1, 2000))
            .Select(j => new JournalLigneDto
            {
                Id = j.Id,
                DateAction = j.DateAction,
                Utilisateur = j.Utilisateur == null
                    ? "(système)"
                    : j.Utilisateur.Personnel.Prenom + " " + j.Utilisateur.Personnel.Nom
                      + " (" + j.Utilisateur.NomUtilisateur + ")",
                Action = j.Action,
                Entite = j.Entite,
                EntiteId = j.EntiteId,
                Details = j.Details ?? string.Empty
            })
            .ToListAsync();
    }

    /// <summary>Historique d'un élément précis (ex. "Reservation", 12).</summary>
    public async Task<List<JournalActivite>> ListerParEntite(string entite, int entiteId)
        => await _db.JournalActivites.AsNoTracking()
            .Where(j => j.Entite == entite && j.EntiteId == entiteId)
            .OrderByDescending(j => j.DateAction)
            .ToListAsync();
}
