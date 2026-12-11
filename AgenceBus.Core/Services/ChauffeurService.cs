// Proprietaire : Membre 4
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class ChauffeurService
{
    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public ChauffeurService(AppDbContext db, JournalService journal)
    {
        _db = db;
        _journal = journal;
    }

    public async Task<List<Chauffeur>> Lister(string recherche = "")
    {
        var requete = _db.Set<Chauffeur>().AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
            requete = requete.Where(c => c.NumeroPermis.Contains(recherche));
        return await requete.OrderBy(c => c.Id).ToListAsync();
    }

    public async Task<Chauffeur?> ObtenirParId(int id)
    {
        return await _db.Set<Chauffeur>().AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<Chauffeur> Creer(int personnelId, string numeroPermis, DateTime dateExpirationPermis, int acteurId)
    {
        if (string.IsNullOrWhiteSpace(numeroPermis))
            throw new InvalidOperationException("Le numero de permis est obligatoire.");

        var personnel = await _db.Set<Personnel>().FirstOrDefaultAsync(p => p.Id == personnelId);
        if (personnel == null)
            throw new InvalidOperationException("Personnel introuvable.");
        if (personnel.Poste != PostePersonnel.Chauffeur)
            throw new InvalidOperationException("Cette personne n'a pas le poste de chauffeur.");

        bool existe = await _db.Set<Chauffeur>().AnyAsync(c => c.PersonnelId == personnelId);
        if (existe)
            throw new InvalidOperationException("Cette personne a deja une fiche chauffeur.");

        var chauffeur = new Chauffeur
        {
            PersonnelId = personnelId,
            NumeroPermis = numeroPermis.Trim(),
            DateExpirationPermis = dateExpirationPermis,
            Statut = StatutChauffeur.Actif
        };
        _db.Set<Chauffeur>().Add(chauffeur);
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Creation chauffeur", "Chauffeur", chauffeur.Id, numeroPermis);
        return chauffeur;
    }

    public async Task Modifier(int id, string numeroPermis, DateTime dateExpirationPermis, int acteurId)
    {
        var chauffeur = await _db.Set<Chauffeur>().FirstOrDefaultAsync(c => c.Id == id);
        if (chauffeur == null)
            throw new InvalidOperationException("Chauffeur introuvable.");
        if (string.IsNullOrWhiteSpace(numeroPermis))
            throw new InvalidOperationException("Le numero de permis est obligatoire.");

        chauffeur.NumeroPermis = numeroPermis.Trim();
        chauffeur.DateExpirationPermis = dateExpirationPermis;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Modification chauffeur", "Chauffeur", id);
    }

    // Statut enregistre : Actif ou Indisponible seulement.
    public async Task ChangerStatut(int id, StatutChauffeur statut, int acteurId)
    {
        var chauffeur = await _db.Set<Chauffeur>().FirstOrDefaultAsync(c => c.Id == id);
        if (chauffeur == null)
            throw new InvalidOperationException("Chauffeur introuvable.");
        chauffeur.Statut = statut;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Changement statut chauffeur", "Chauffeur", id, statut.ToString());
    }
}