// Propriétaire : Membre 4
// Paramètres de l'agence (une seule ligne, Id = 1) : en-tête des PDF,
// taxe, devise, délais d'expiration, marge entre voyages.

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class ParametreService
{
    private readonly AppDbContext _db;
    private readonly JournalService _journal;

    public ParametreService(AppDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _journal = new JournalService(db);
    }

    /// <summary>Les paramètres (valeurs par défaut si la ligne n'existe pas encore).</summary>
    public async Task<ParametreAgence> Obtenir()
        => await _db.ParametresAgence.AsNoTracking().FirstOrDefaultAsync(p => p.Id == DbInitializer.IdParametres)
           ?? new ParametreAgence { Id = DbInitializer.IdParametres, NomAgence = "Agence de voyage" };

    /// <summary>
    /// Enregistre les paramètres. <paramref name="changerLogo"/> : vrai pour
    /// remplacer (ou retirer, si Logo est null) le logo.
    /// </summary>
    public async Task Enregistrer(ParametreAgence saisie, bool changerLogo, int acteurId)
    {
        ArgumentNullException.ThrowIfNull(saisie);
        await ControleAcces.VerifierRole(_db, acteurId, RoleUtilisateur.Admin);

        if (string.IsNullOrWhiteSpace(saisie.NomAgence))
            throw new InvalidOperationException("Le nom de l'agence est obligatoire.");
        if (saisie.TauxTaxe < 0 || saisie.TauxTaxe >= 100)
            throw new InvalidOperationException("Le taux de taxe doit être entre 0 et 100 %.");
        if (saisie.DelaiExpirationAvantDepartHeures < 0 || saisie.DelaiExpirationAvantDepartHeures > 72)
            throw new InvalidOperationException("Le délai d'expiration doit être entre 0 et 72 heures.");
        if (saisie.DelaiDernierMinuteMinutes < 5 || saisie.DelaiDernierMinuteMinutes > 240)
            throw new InvalidOperationException("Le délai de paiement de dernière minute doit être entre 5 et 240 minutes.");
        if (saisie.MargeEntreVoyagesHeures < 0 || saisie.MargeEntreVoyagesHeures > 24)
            throw new InvalidOperationException("La marge entre deux voyages doit être entre 0 et 24 heures.");
        if (changerLogo && saisie.Logo is { Length: > 2_000_000 })
            throw new InvalidOperationException("Le logo est trop lourd (2 Mo au maximum).");

        ParametreAgence? p = await _db.ParametresAgence.FirstOrDefaultAsync(x => x.Id == DbInitializer.IdParametres);
        if (p == null)
        {
            p = new ParametreAgence { Id = DbInitializer.IdParametres };
            _db.ParametresAgence.Add(p);
        }

        p.NomAgence = saisie.NomAgence.Trim();
        p.Adresse = saisie.Adresse?.Trim() ?? string.Empty;
        p.Telephone = saisie.Telephone?.Trim() ?? string.Empty;
        p.Email = saisie.Email?.Trim() ?? string.Empty;
        p.NumeroContribuable = saisie.NumeroContribuable?.Trim() ?? string.Empty;
        p.RegistreCommerce = saisie.RegistreCommerce?.Trim() ?? string.Empty;
        p.Devise = string.IsNullOrWhiteSpace(saisie.Devise) ? "FCFA" : saisie.Devise.Trim();
        p.TauxTaxe = Math.Round(saisie.TauxTaxe, 2);
        p.DelaiExpirationAvantDepartHeures = saisie.DelaiExpirationAvantDepartHeures;
        p.DelaiDernierMinuteMinutes = saisie.DelaiDernierMinuteMinutes;
        p.MargeEntreVoyagesHeures = saisie.MargeEntreVoyagesHeures;
        p.ConditionsGenerales = saisie.ConditionsGenerales?.Trim() ?? string.Empty;
        if (changerLogo)
            p.Logo = saisie.Logo is { Length: > 0 } ? saisie.Logo : null;

        await _db.SaveChangesAsync();
        await _journal.Enregistrer(acteurId, "Modification paramètres", nameof(ParametreAgence), p.Id, p.NomAgence);
    }
}
