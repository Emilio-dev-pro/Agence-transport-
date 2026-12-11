// Propriétaire : Membre 4
// Chauffeurs : fiche du personnel (poste Chauffeur) + permis + état
// (Actif / Indisponible). Un chauffeur n'utilise pas l'application.

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class ChauffeurService
{
    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public ChauffeurService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _journal = new JournalService(db);
    }

    /// <summary>Chauffeurs avec leur fiche, filtrés par nom, téléphone ou permis.</summary>
    public async Task<List<Chauffeur>> Lister(string? recherche = null, StatutChauffeur? statut = null,
        bool inclureInactifs = false)
    {
        var requete = _db.Chauffeurs.AsNoTracking().Include(c => c.Personnel).AsQueryable();
        if (!inclureInactifs)
            requete = requete.Where(c => c.Personnel.Actif);
        if (statut != null)
            requete = requete.Where(c => c.Statut == statut);
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string t = recherche.Trim();
            requete = requete.Where(c => c.NumeroPermis.Contains(t) || c.Personnel.Nom.Contains(t)
                                         || c.Personnel.Prenom.Contains(t) || c.Personnel.Telephone.Contains(t));
        }
        return await requete.OrderBy(c => c.Personnel.Nom).ThenBy(c => c.Personnel.Prenom).ToListAsync();
    }

    public async Task<Chauffeur?> ObtenirParId(int id)
        => await _db.Chauffeurs.AsNoTracking().Include(c => c.Personnel).FirstOrDefaultAsync(c => c.Id == id);

    /// <summary>Crée la fiche du personnel ET la fiche chauffeur en une seule fois.</summary>
    public async Task<Chauffeur> Creer(string nom, string prenom, string telephone, DateTime dateEmbauche,
        string numeroPermis, DateTime dateExpirationPermis, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        string permis = await VerifierPermis(numeroPermis, null);
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
            throw new InvalidOperationException("Le nom et le prénom sont obligatoires.");

        var chauffeur = new Chauffeur
        {
            NumeroPermis = permis,
            DateExpirationPermis = dateExpirationPermis.Date,
            Statut = StatutChauffeur.Actif,
            Personnel = new Personnel
            {
                Nom = nom.Trim(),
                Prenom = prenom.Trim(),
                Telephone = telephone?.Trim() ?? string.Empty,
                Poste = PostePersonnel.Chauffeur,
                DateEmbauche = dateEmbauche.Date,
                Actif = true
            }
        };
        _db.Chauffeurs.Add(chauffeur);
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Création chauffeur", nameof(Chauffeur), chauffeur.Id,
            $"{chauffeur.Personnel.NomComplet}, permis {permis}");
        return chauffeur;
    }

    public async Task Modifier(int id, string nom, string prenom, string telephone,
        string numeroPermis, DateTime dateExpirationPermis, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
            throw new InvalidOperationException("Le nom et le prénom sont obligatoires.");

        Chauffeur chauffeur = await _db.Chauffeurs.Include(c => c.Personnel).FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new InvalidOperationException("Chauffeur introuvable.");

        chauffeur.NumeroPermis = await VerifierPermis(numeroPermis, id);
        chauffeur.DateExpirationPermis = dateExpirationPermis.Date;
        chauffeur.Personnel.Nom = nom.Trim();
        chauffeur.Personnel.Prenom = prenom.Trim();
        chauffeur.Personnel.Telephone = telephone?.Trim() ?? string.Empty;
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Modification chauffeur", nameof(Chauffeur), id,
            chauffeur.Personnel.NomComplet);
    }

    /// <summary>État enregistré : Actif ou Indisponible ("en voyage" se déduit des voyages en cours).</summary>
    public async Task ChangerStatut(int id, StatutChauffeur statut, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Chauffeur chauffeur = await _db.Chauffeurs.Include(c => c.Personnel).FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new InvalidOperationException("Chauffeur introuvable.");

        chauffeur.Statut = statut;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Changement état chauffeur", nameof(Chauffeur), id,
            $"{chauffeur.Personnel.NomComplet} : {statut}");
    }

    private async Task<string> VerifierPermis(string numeroPermis, int? ignorerId)
    {
        string permis = (numeroPermis ?? string.Empty).Trim().ToUpperInvariant();
        if (permis.Length == 0)
            throw new InvalidOperationException("Le numéro de permis est obligatoire.");
        if (await _db.Chauffeurs.AnyAsync(c => c.NumeroPermis == permis && c.Id != ignorerId))
            throw new InvalidOperationException($"Le permis {permis} est déjà enregistré pour un autre chauffeur.");
        return permis;
    }
}
