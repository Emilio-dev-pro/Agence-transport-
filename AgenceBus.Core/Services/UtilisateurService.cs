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

public class UtilisateurService
{
    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public UtilisateurService(AppDbContext db, JournalService journal)
    {
        _db = db;
        _journal = journal;
    }

    // Transforme un mot de passe en hash BCrypt (jamais de mot de passe en clair).
    public string HasherMotDePasse(string motDePasse)
    {
        return BCrypt.Net.BCrypt.HashPassword(motDePasse);
    }

    // Retourne l'utilisateur si le nom et le mot de passe sont bons, sinon null.
    public async Task<Utilisateur?> Authentifier(string nomUtilisateur, string motDePasse)
    {
        var utilisateur = await _db.Set<Utilisateur>()
            .FirstOrDefaultAsync(u => u.NomUtilisateur == nomUtilisateur && u.Actif);

        if (utilisateur == null)
            return null;

        if (!BCrypt.Net.BCrypt.Verify(motDePasse, utilisateur.MotDePasseHash))
            return null;

        await _journal.Enregistrer(utilisateur.Id, "Connexion", "Utilisateur", utilisateur.Id);
        return utilisateur;
    }

    public async Task<List<Utilisateur>> Lister(string recherche = "")
    {
        var requete = _db.Set<Utilisateur>().AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
            requete = requete.Where(u => u.NomUtilisateur.Contains(recherche));
        return await requete.OrderBy(u => u.NomUtilisateur).ToListAsync();
    }

    public async Task<Utilisateur?> ObtenirParId(int id)
    {
        return await _db.Set<Utilisateur>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<Utilisateur> Creer(int personnelId, string nomUtilisateur, string motDePasse, RoleUtilisateur role, int acteurId)
    {
        if (string.IsNullOrWhiteSpace(nomUtilisateur) || string.IsNullOrWhiteSpace(motDePasse))
            throw new InvalidOperationException("Le nom d'utilisateur et le mot de passe sont obligatoires.");
        if (motDePasse.Length < 6)
            throw new InvalidOperationException("Le mot de passe doit contenir au moins 6 caracteres.");

        bool existe = await _db.Set<Utilisateur>().AnyAsync(u => u.NomUtilisateur == nomUtilisateur);
        if (existe)
            throw new InvalidOperationException("Ce nom d'utilisateur existe deja.");

        var utilisateur = new Utilisateur
        {
            PersonnelId = personnelId,
            NomUtilisateur = nomUtilisateur,
            MotDePasseHash = HasherMotDePasse(motDePasse),
            Role = role,
            Actif = true
        };
        _db.Set<Utilisateur>().Add(utilisateur);
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Creation compte", "Utilisateur", utilisateur.Id, nomUtilisateur);
        return utilisateur;
    }

    public async Task ChangerRole(int id, RoleUtilisateur role, int acteurId)
    {
        var utilisateur = await TrouverOuErreur(id);
        utilisateur.Role = role;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Changement role", "Utilisateur", id, role.ToString());
    }

    public async Task ChangerMotDePasse(int id, string nouveauMotDePasse, int acteurId)
    {
        if (string.IsNullOrWhiteSpace(nouveauMotDePasse) || nouveauMotDePasse.Length < 6)
            throw new InvalidOperationException("Le mot de passe doit contenir au moins 6 caracteres.");

        var utilisateur = await TrouverOuErreur(id);
        utilisateur.MotDePasseHash = HasherMotDePasse(nouveauMotDePasse);
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Changement mot de passe", "Utilisateur", id);
    }

    // Activer ou desactiver un compte (on ne supprime jamais un compte).
    public async Task ChangerEtat(int id, bool actif, int acteurId)
    {
        var utilisateur = await TrouverOu