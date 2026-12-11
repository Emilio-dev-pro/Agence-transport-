// Propriétaire : Membre 4
// Bus : immatriculation (unique), type, capacité, état (Disponible /
// EnMaintenance). On ne supprime jamais un bus : on le désactive.

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class BusService
{
    public const int CapaciteMax = 100;

    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public BusService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _journal = new JournalService(db);
    }

    public async Task<List<Bus>> Lister(string? recherche = null, TypeBus? type = null,
        StatutBus? statut = null, bool inclureInactifs = false)
    {
        var requete = _db.Bus.AsNoTracking().AsQueryable();
        if (!inclureInactifs)
            requete = requete.Where(b => b.Actif);
        if (type != null)
            requete = requete.Where(b => b.Type == type);
        if (statut != null)
            requete = requete.Where(b => b.Statut == statut);
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            string t = recherche.Trim();
            requete = requete.Where(b => b.Immatriculation.Contains(t));
        }
        return await requete.OrderBy(b => b.Immatriculation).ToListAsync();
    }

    public async Task<Bus?> ObtenirParId(int id)
        => await _db.Bus.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);

    public async Task<Bus> Creer(string immatriculation, TypeBus type, int capacite, StatutBus statut, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        string immat = await VerifierImmatriculation(immatriculation, null);
        VerifierCapacite(capacite);

        var bus = new Bus { Immatriculation = immat, Type = type, Capacite = capacite, Statut = statut, Actif = true };
        _db.Bus.Add(bus);
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Création bus", nameof(Bus), bus.Id,
            $"{immat} ({type}, {capacite} places)");
        return bus;
    }

    /// <summary>
    /// Modifie le bus. Si des places sont déjà vendues sur ses voyages à venir,
    /// la capacité ne peut pas descendre sous le plus grand siège vendu, et le
    /// type ne change pas (le prix des billets en dépend).
    /// </summary>
    public async Task Modifier(int id, string immatriculation, TypeBus type, int capacite, StatutBus statut,
        int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Bus bus = await _db.Bus.FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new InvalidOperationException("Bus introuvable.");
        string immat = await VerifierImmatriculation(immatriculation, id);
        VerifierCapacite(capacite);

        var vendus = _db.Passagers.Where(p => p.SiegeOccupe != null && p.Voyage.BusId == id
                                              && (p.Voyage.Statut == StatutVoyage.Planifie
                                                  || p.Voyage.Statut == StatutVoyage.EnCours));
        int siegeMax = await vendus.MaxAsync(p => (int?)p.NumeroSiege) ?? 0;
        if (capacite < siegeMax)
            throw new InvalidOperationException(
                $"Capacité trop petite : le siège {siegeMax} est déjà vendu sur un voyage de ce bus.");
        if (type != bus.Type && siegeMax > 0)
            throw new InvalidOperationException(
                "Le type ne peut pas changer : des billets sont déjà vendus sur ses voyages à venir.");

        bus.Immatriculation = immat;
        bus.Type = type;
        bus.Capacite = capacite;
        bus.Statut = statut;
        await _db.SaveChangesAsync();

        await _journal.Enregistrer(acteurId, "Modification bus", nameof(Bus), id,
            $"{immat} ({type}, {capacite} places, {statut})");
    }

    public async Task ChangerStatut(int id, StatutBus statut, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Bus bus = await _db.Bus.FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new InvalidOperationException("Bus introuvable.");
        bus.Statut = statut;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Changement état bus", nameof(Bus), id, $"{bus.Immatriculation} : {statut}");
    }

    /// <summary>Retire ou remet le bus en service. Retrait refusé s'il a des voyages à venir.</summary>
    public async Task ChangerEtat(int id, bool actif, int acteurId)
    {
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);
        Bus bus = await _db.Bus.FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new InvalidOperationException("Bus introuvable.");
        if (!actif && await _db.Voyages.AnyAsync(v => v.BusId == id
                && (v.Statut == StatutVoyage.Planifie || v.Statut == StatutVoyage.EnCours)))
            throw new InvalidOperationException(
                "Ce bus a des voyages planifiés ou en cours : changez de bus ou annulez-les d'abord.");

        bus.Actif = actif;
        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, actif ? "Remise en service bus" : "Retrait bus", nameof(Bus), id,
            bus.Immatriculation);
    }

    private async Task<string> VerifierImmatriculation(string immatriculation, int? ignorerId)
    {
        string immat = (immatriculation ?? string.Empty).Trim().ToUpperInvariant();
        if (immat.Length == 0)
            throw new InvalidOperationException("L'immatriculation est obligatoire.");
        if (await _db.Bus.AnyAsync(b => b.Immatriculation == immat && b.Id != ignorerId))
            throw new InvalidOperationException($"Un bus immatriculé {immat} existe déjà.");
        return immat;
    }

    private static void VerifierCapacite(int capacite)
    {
        if (capacite < 1 || capacite > CapaciteMax)
            throw new InvalidOperationException($"La capacité doit être entre 1 et {CapaciteMax} places.");
    }
}
