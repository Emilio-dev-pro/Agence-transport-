// Propriétaire : Membre 4
// Villes et leur position sur la carte (PosX, PosY en pixels de
// Assets/carte.png, 900 x 650).

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class VilleService
{
    public const int LargeurCarte = 900;
    public const int HauteurCarte = 650;

    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public VilleService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _journal = new JournalService(db);
    }

    public async Task<List<Ville>> Lister(string? recherche = null)
    {
        var requete = _db.Villes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string t = recherche.Trim();
            requete = requete.Where(v => v.Nom.Contains(t));
        }
        return await requete.OrderBy(v => v.Nom).ToListAsync();
    }

    public async Task<Ville?> ObtenirParId(int id)
        => await _db.Villes.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);

    public async Task<Ville> Creer(string nom, int posX, int posY, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        string n = await VerifierNom(nom, null);
        VerifierPosition(posX, posY);

        var ville = new Ville { Nom = n, PosX = posX, PosY = posY };
        _db.Villes.Add(ville);
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Création ville", nameof(Ville), ville.Id, $"{n} ({posX}, {posY})");
        return ville;
    }

    public async Task Modifier(int id, string nom, int posX, int posY, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Ville ville = await _db.Villes.FirstOrDefaultAsync(v => v.Id == id)
            ?? throw new InvalidOperationException("Ville introuvable.");
        string n = await VerifierNom(nom, id);
        VerifierPosition(posX, posY);

        ville.Nom = n;
        ville.PosX = posX;
        ville.PosY = posY;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Modification ville", nameof(Ville), id, $"{n} ({posX}, {posY})");
    }

    /// <summary>Place la ville sur la carte (clic de l'administrateur).</summary>
    public async Task MettreAJourPosition(int id, int posX, int posY, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        VerifierPosition(posX, posY);
        Ville ville = await _db.Villes.FirstOrDefaultAsync(v => v.Id == id)
            ?? throw new InvalidOperationException("Ville introuvable.");
        ville.PosX = posX;
        ville.PosY = posY;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Position ville", nameof(Ville), id, $"{ville.Nom} ({posX}, {posY})");
    }

    /// <summary>Supprime une ville jamais utilisée (ni trajet ni arrêt).</summary>
    public async Task Supprimer(int id, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Ville ville = await _db.Villes.FirstOrDefaultAsync(v => v.Id == id)
            ?? throw new InvalidOperationException("Ville introuvable.");
        bool utilisee = await _db.Trajets.AnyAsync(t => t.VilleDepartId == id || t.VilleArriveeId == id)
                        || await _db.ArretsTrajet.AnyAsync(a => a.VilleId == id);
        if (utilisee)
            throw new InvalidOperationException($"{ville.Nom} est utilisée par un trajet : suppression impossible.");

        _db.Villes.Remove(ville);
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Suppression ville", nameof(Ville), id, ville.Nom);
    }

    private async Task<string> VerifierNom(string nom, int? ignorerId)
    {
        string n = (nom ?? string.Empty).Trim();
        if (n.Length == 0)
            throw new InvalidOperationException("Le nom de la ville est obligatoire.");
        if (await _db.Villes.AnyAsync(v => v.Nom == n && v.Id != ignorerId))
            throw new InvalidOperationException($"La ville « {n} » existe déjà.");
        return n;
    }

    private static void VerifierPosition(int x, int y)
    {
        if (x < 0 || y < 0 || x > LargeurCarte || y > HauteurCarte)
            throw new InvalidOperationException(
                $"Position hors de la carte (0 à {LargeurCarte}, 0 à {HauteurCarte}).");
    }
}
