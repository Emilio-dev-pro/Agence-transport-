// Propriétaire : Membre 4
// Connexion (BCrypt) et comptes utilisateurs. On ne supprime jamais un
// compte : on le désactive.

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class UtilisateurService
{
    public const int LongueurMinMotDePasse = 6;

    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public UtilisateurService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _journal = new JournalService(db);
    }

    /// <summary>Hache un mot de passe avec BCrypt (jamais de mot de passe en clair).</summary>
    public static string HasherMotDePasse(string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(motDePasse))
            throw new InvalidOperationException("Le mot de passe est obligatoire.");
        return BCrypt.Net.BCrypt.HashPassword(motDePasse);
    }

    /// <summary>
    /// L'utilisateur (avec sa fiche du personnel) si le nom et le mot de passe
    /// sont bons et le compte actif, sinon null.
    /// </summary>
    public async Task<Utilisateur?> Authentifier(string nomUtilisateur, string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(nomUtilisateur) || string.IsNullOrEmpty(motDePasse))
            return null;

        string nom = nomUtilisateur.Trim();
        Utilisateur? utilisateur = await _db.Utilisateurs
            .Include(u => u.Personnel)
            .FirstOrDefaultAsync(u => u.NomUtilisateur == nom);

        if (utilisateur == null || !utilisateur.Actif || !utilisateur.Personnel.Actif)
            return null;

        bool ok;
        try { ok = BCrypt.Net.BCrypt.Verify(motDePasse, utilisateur.MotDePasseHash); }
        catch (BCrypt.Net.SaltParseException) { ok = false; }
        if (!ok)
            return null;

        await _journal.Enregistrer(utilisateur.Id, "Connexion", nameof(Utilisateur), utilisateur.Id);
        return utilisateur;
    }

    public async Task<List<Utilisateur>> Lister(string? recherche = null)
    {
        var requete = _db.Utilisateurs.AsNoTracking().Include(u => u.Personnel).AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string t = recherche.Trim();
            requete = requete.Where(u => u.NomUtilisateur.Contains(t)
                                         || u.Personnel.Nom.Contains(t) || u.Personnel.Prenom.Contains(t));
        }
        return await requete.OrderBy(u => u.NomUtilisateur).ToListAsync();
    }

    public async Task<Utilisateur?> ObtenirParId(int id)
        => await _db.Utilisateurs.AsNoTracking().Include(u => u.Personnel)
            .FirstOrDefaultAsync(u => u.Id == id);

    /// <summary>Crée le compte de connexion d'une fiche du personnel (administrateur).</summary>
    public async Task<Utilisateur> Creer(int personnelId, string nomUtilisateur, string motDePasse,
        RoleUtilisateur role, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);

        string nom = (nomUtilisateur ?? string.Empty).Trim();
        if (nom.Length == 0)
            throw new InvalidOperationException("Le nom d'utilisateur est obligatoire.");
        VerifierMotDePasse(motDePasse);

        Personnel personnel = await _db.Personnel.FirstOrDefaultAsync(p => p.Id == personnelId)
            ?? throw new InvalidOperationException("La fiche du personnel est introuvable.");
        if (personnel.Poste == PostePersonnel.Chauffeur)
            throw new InvalidOperationException("Un chauffeur n'a pas de compte de connexion.");
        if (await _db.Utilisateurs.AnyAsync(u => u.PersonnelId == personnelId))
            throw new InvalidOperationException("Cette personne a déjà un compte.");
        if (await _db.Utilisateurs.AnyAsync(u => u.NomUtilisateur == nom))
            throw new InvalidOperationException($"Le nom d'utilisateur « {nom} » est déjà pris.");

        var utilisateur = new Utilisateur
        {
            PersonnelId = personnelId,
            NomUtilisateur = nom,
            MotDePasseHash = HasherMotDePasse(motDePasse),
            Role = role,
            Actif = true
        };
        _db.Utilisateurs.Add(utilisateur);
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Création compte", nameof(Utilisateur), utilisateur.Id,
            $"{nom} ({SessionLibelle(role)}) pour {personnel.NomComplet}");
        return utilisateur;
    }

    public async Task ChangerRole(int id, RoleUtilisateur role, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Utilisateur u = await TrouverOuErreur(id);
        if (u.Id == acteurId && role != RoleUtilisateur.Admin)
            throw new InvalidOperationException("Vous ne pouvez pas retirer votre propre rôle d'administrateur.");
        u.Role = role;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Changement rôle", nameof(Utilisateur), id, SessionLibelle(role));
    }

    /// <summary>
    /// Change le mot de passe : l'administrateur pour n'importe quel compte,
    /// ou un utilisateur pour son propre compte.
    /// </summary>
    public async Task ChangerMotDePasse(int id, string nouveauMotDePasse, int acteurId)
    {
        if (id != acteurId)
            await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        VerifierMotDePasse(nouveauMotDePasse);

        Utilisateur u = await TrouverOuErreur(id);
        u.MotDePasseHash = HasherMotDePasse(nouveauMotDePasse);
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Changement mot de passe", nameof(Utilisateur), id, u.NomUtilisateur);
    }

    /// <summary>Activer ou désactiver un compte (jamais supprimé).</summary>
    public async Task ChangerEtat(int id, bool actif, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        if (id == acteurId && !actif)
            throw new InvalidOperationException("Vous ne pouvez pas désactiver votre propre compte.");

        Utilisateur u = await TrouverOuErreur(id);
        u.Actif = actif;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, actif ? "Activation compte" : "Désactivation compte",
            nameof(Utilisateur), id, u.NomUtilisateur);
    }

    private static void VerifierMotDePasse(string motDePasse)
    {
        if (string.IsNullOrWhiteSpace(motDePasse) || motDePasse.Length < LongueurMinMotDePasse)
            throw new InvalidOperationException(
                $"Le mot de passe doit contenir au moins {LongueurMinMotDePasse} caractères.");
    }

    private async Task<Utilisateur> TrouverOuErreur(int id)
        => await _db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == id)
           ?? throw new InvalidOperationException("Utilisateur introuvable.");

    private static string SessionLibelle(RoleUtilisateur role) => Session.SessionManager.LibelleRole(role);
}
