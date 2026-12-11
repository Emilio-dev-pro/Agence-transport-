// Propriétaire : Membre 4
// Fiches du personnel (administrateur, caissiers, chauffeurs).
// On ne supprime jamais une fiche : on la désactive.

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class PersonnelService
{
    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public PersonnelService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _journal = new JournalService(db);
    }

    /// <summary>Fiches avec leur compte (s'il existe), filtrées par texte et poste.</summary>
    public async Task<List<Personnel>> Lister(string? recherche = null, PostePersonnel? poste = null,
        bool inclureInactifs = true)
    {
        var requete = _db.Personnel.AsNoTracking()
            .Include(p => p.Utilisateur)
            .Include(p => p.Chauffeur)
            .AsQueryable();

        if (!inclureInactifs)
            requete = requete.Where(p => p.Actif);
        if (poste != null)
            requete = requete.Where(p => p.Poste == poste);
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string t = recherche.Trim();
            requete = requete.Where(p => p.Nom.Contains(t) || p.Prenom.Contains(t) || p.Telephone.Contains(t)
                                         || (p.Utilisateur != null && p.Utilisateur.NomUtilisateur.Contains(t)));
        }

        return await requete.OrderBy(p => p.Nom).ThenBy(p => p.Prenom).ToListAsync();
    }

    public async Task<Personnel?> ObtenirParId(int id)
        => await _db.Personnel.AsNoTracking()
            .Include(p => p.Utilisateur).Include(p => p.Chauffeur)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<Personnel> Creer(string nom, string prenom, string telephone, PostePersonnel poste,
        DateTime dateEmbauche, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Verifier(nom, prenom, dateEmbauche);

        var personnel = new Personnel
        {
            Nom = nom.Trim(),
            Prenom = prenom.Trim(),
            Telephone = telephone?.Trim() ?? string.Empty,
            Poste = poste,
            DateEmbauche = dateEmbauche.Date,
            Actif = true
        };
        _db.Personnel.Add(personnel);
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Création personnel", nameof(Personnel), personnel.Id,
            $"{personnel.NomComplet} ({poste})");
        return personnel;
    }

    /// <summary>
    /// Modifie la fiche. Le poste ne change pas une fois qu'un compte ou une
    /// fiche chauffeur y est rattaché (il déterminerait un autre rôle).
    /// </summary>
    public async Task Modifier(int id, string nom, string prenom, string telephone, PostePersonnel poste,
        DateTime dateEmbauche, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Verifier(nom, prenom, dateEmbauche);

        Personnel personnel = await _db.Personnel
            .Include(p => p.Utilisateur).Include(p => p.Chauffeur)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new InvalidOperationException("Fiche du personnel introuvable.");

        if (poste != personnel.Poste && (personnel.Utilisateur != null || personnel.Chauffeur != null))
            throw new InvalidOperationException(
                "Le poste ne peut plus changer : un compte ou une fiche chauffeur y est rattaché.");

        personnel.Nom = nom.Trim();
        personnel.Prenom = prenom.Trim();
        personnel.Telephone = telephone?.Trim() ?? string.Empty;
        personnel.Poste = poste;
        personnel.DateEmbauche = dateEmbauche.Date;
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Modification personnel", nameof(Personnel), id, personnel.NomComplet);
    }

    /// <summary>Active ou désactive la fiche (et son compte de connexion avec).</summary>
    public async Task ChangerEtat(int id, bool actif, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);

        Personnel personnel = await _db.Personnel.Include(p => p.Utilisateur)
            .FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new InvalidOperationException("Fiche du personnel introuvable.");
        if (!actif && personnel.Utilisateur?.Id == acteurId)
            throw new InvalidOperationException("Vous ne pouvez pas désactiver votre propre fiche.");

        personnel.Actif = actif;
        if (!actif && personnel.Utilisateur != null)
            personnel.Utilisateur.Actif = false;
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, actif ? "Activation personnel" : "Désactivation personnel",
            nameof(Personnel), id, personnel.NomComplet);
    }

    private static void Verifier(string nom, string prenom, DateTime dateEmbauche)
    {
        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom))
            throw new InvalidOperationException("Le nom et le prénom sont obligatoires.");
        if (dateEmbauche.Date > DateTime.Today)
            throw new InvalidOperationException("La date d'embauche ne peut pas être dans le futur.");
    }
}
