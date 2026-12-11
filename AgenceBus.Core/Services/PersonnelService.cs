// Proprietaire : Membre 4
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgenceBus.Core.Data;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class PersonnelService
{
    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public PersonnelService(AppDbContext db, JournalService journal)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _journal = journal ?? throw new ArgumentNullException(nameof(journal));
    }

    public async Task<List<Personnel>> Lister(string recherche = "", bool inclureInactifs = false)
    {
        var requete = _db.Set<Personnel>().AsNoTracking().AsQueryable();

        if (!inclureInactifs)
            requete = requete.Where(p => p.Actif);

        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string terme = recherche.Trim();
            requete = requete.Where(p =>
                p.Nom.Contains(terme) ||
                p.Prenom.Contains(terme) ||
                p.Telephone.Contains(terme) ||
                p.Poste.Contains(terme));
        }

        return await requete.OrderBy(p => p.Nom).ThenBy(p => p.Prenom).ToListAsync();
    }

    public async Task<Personnel?> ObtenirParId(int id)
    {
        return await _db.Set<Personnel>()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Personnel> Creer(
        string nom,
        string prenom,
        string telephone,
        string poste,
        DateTime dateEmbauche,
        int acteurId)
    {
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
            throw new InvalidOperationException("Le nom et le prenom sont obligatoires.");

        var personnel = new Personnel
        {
            Nom = nom.Trim(),
            Prenom = prenom.Trim(),
            Telephone = telephone?.Trim() ?? string.Empty,
            Poste = poste?.Trim() ?? string.Empty,
            DateEmbauche = dateEmbauche,
            Actif = true
        };

        _db.Set<Personnel>().Add(personnel);
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Creation personnel", "Personnel", personnel.Id, $"{personnel.Nom} {personnel.Prenom}");
        return personnel;
    }

    public async Task Modifier(
        int id,
        string nom,
        string prenom,
        string telephone,
        string poste,
        DateTime dateEmbauche,
        int acteurId)
    {
        var personnel = await _db.Set<Personnel>().FirstOrDefaultAsync(p => p.Id == id);
        if (personnel == null)
            throw new InvalidOperationException("Personnel introuvable.");

        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
            throw new InvalidOperationException("Le nom et le prenom sont obligatoires.");

        personnel.Nom = nom.Trim();
        personnel.Prenom = prenom.Trim();
        personnel.Telephone = telephone?.Trim() ?? string.Empty;
        personnel.Poste = poste?.Trim() ?? string.Empty;
        personnel.DateEmbauche = dateEmbauche;

        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Modification personnel", "Personnel", id, $"{personnel.Nom} {personnel.Prenom}");
    }

    public async Task ChangerEtat(int id, bool actif, int acteurId)
    {
        var personnel = await _db.Set<Personnel>().FirstOrDefaultAsync(p => p.Id == id);
        if (personnel == null)
            throw new InvalidOperationException("Personnel introuvable.");

        personnel.Actif = actif;
        await _db.SaveChangesAsync();

        string action = actif ? "Activation personnel" : "Desactivation personnel";
        await _journal.Enregistrer(acteurId, action, "Personnel", id, $"{personnel.Nom} {personnel.Prenom}");
    }
}