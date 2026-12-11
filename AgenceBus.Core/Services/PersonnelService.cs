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

public class PersonnelService
{
    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public PersonnelService(AppDbContext db, JournalService journal)
    {
        _db = db;
        _journal = journal;
    }

    public async Task<List<Personnel>> Lister(string recherche = "", bool seulementActifs = false)
    {
        var requete = _db.Set<Personnel>().AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
            requete = requete.Where(p => p.Nom.Contains(recherche) || p.Prenom.Contains(recherche) || p.Telephone.Contains(recherche));
        if (seulementActifs)
            requete = requete.Where(p => p.Actif);
        return await requete.OrderBy(p => p.Nom).ThenBy(p => p.Prenom).ToListAsync();
    }

    public async Task<Personnel?> ObtenirParId(int id)
    {
        return await _db.Set<Personnel>().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<Personnel> Creer(string nom, string prenom, string telephone, PostePersonnel poste, DateTime dateEmbauche, int acteurId)
    {
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
            throw new InvalidOperationException("Le nom et le prenom sont obligatoires.");

        var personnel = new Personnel
        {
            Nom = nom.Trim(),
            Prenom = prenom.Trim(),
            Telephone = telephone.Trim(),
            Poste = poste,
            DateEmbauche = dateEmbauche,
            Actif = true
        };
        _db.Set<Personnel>().Add(personnel);
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Creation personnel", "Personnel", personnel.Id, nom + " " + prenom);
        return personnel;
    }

    public async Task Modifier(int id, string nom, string prenom, string telephone, PostePersonnel poste, DateTime dateEmbauche, int acteurId)
    {
        var personnel = await _db.Set<Personnel>().FirstOrDefaultAsync(p => p.Id == id);
        if (personnel == null)
            throw new InvalidOperationException("Personnel introuvable.");
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
            throw new InvalidOperationException("Le nom et le prenom sont obligatoires.");

        personnel.Nom = nom.Trim();
        personnel.Prenom = prenom.Trim();
        personnel.Telephone = telephone.Trim();
        personnel.Poste = poste;
        personnel.DateEmbauche = dateEmbauche;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Modification personnel", "Personnel", id, $"{personnel.Nom} {personnel.Prenom}");
    }