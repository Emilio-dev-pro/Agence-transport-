// Propriétaire : Membre 2
// Documents PDF (QuestPDF, licence Community) : facture, reçu, liste des
// passagers d'un voyage, clôture de caisse. Les factures et reçus sont
// enregistrés dans la base (ContenuPdf) par ReservationService et
// PaiementService : réimprimés à l'identique depuis n'importe quel PC.
//
// Branchement (membre 3) — le même AppDbContext pour les trois :
//     var db = new AppDbContext();
//     var documents = new DocumentService(db);
//     var reservations = new ReservationService(db, documents);
//     var paiements = new PaiementService(db, documents);
//
// GenererFacture / GenererRecu sont appelés PENDANT la transaction de
// réservation / paiement : les données sont relues avec le même contexte
// (même connexion), qui voit les lignes pas encore validées. Ils n'écrivent rien.

using System.Diagnostics;
using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Pdf;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace AgenceBus.Core.Services;

public enum TypeDocument
{
    Facture,
    Recu
}

/// <summary>Une facture ou un reçu, pour les écrans de réimpression.</summary>
public class DocumentListItemDto
{
    public TypeDocument Type { get; set; }
    public int DocumentId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public DateTime DateEmission { get; set; }
    public int ReservationId { get; set; }
    public string ReferenceReservation { get; set; } = string.Empty;
    public string Client { get; set; } = string.Empty;
    public string ClientTelephone { get; set; } = string.Empty;
    public string Trajet { get; set; } = string.Empty;
    public decimal Montant { get; set; }
    /// <summary>Facture : Émise / Annulée / Payée ; reçu : Payé.</summary>
    public string Etat { get; set; } = string.Empty;
    public string EmisPar { get; set; } = string.Empty;
}

public class DocumentService : IDocumentService
{
    private readonly AppDbContext _db;

    static DocumentService()
    {
        // Licence gratuite de QuestPDF (projet scolaire, sans chiffre d'affaires)
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public DocumentService(AppDbContext db)
    {
        _db = db;
    }

    // ------------------------------------------------------------------
    // Facture et reçu (IDocumentService)
    // ------------------------------------------------------------------

    public async Task<byte[]> GenererFacture(Facture facture)
    {
        Facture complete = await _db.Factures
            .AsNoTracking()
            .AsSplitQuery()
            .Include(f => f.Utilisateur).ThenInclude(u => u.Personnel)
            .Include(f => f.Reservation).ThenInclude(r => r.Client)
            .Include(f => f.Reservation).ThenInclude(r => r.Passagers)
            .Include(f => f.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.Bus)
            .Include(f => f.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.Trajet).ThenInclude(t => t.VilleDepart)
            .Include(f => f.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.Trajet).ThenInclude(t => t.VilleArrivee)
            .FirstOrDefaultAsync(f => f.Id == facture.Id)
            ?? throw new InvalidOperationException("Facture introuvable.");

        ParametreAgence agence = await Agence();
        return Produire(a => new FactureTemplate(complete, a), agence);
    }

    public async Task<byte[]> GenererRecu(Recu recu)
    {
        Recu complet = await _db.Recus
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Utilisateur).ThenInclude(u => u.Personnel)
            .Include(x => x.Paiement).ThenInclude(p => p.Facture)
            .Include(x => x.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Client)
            .Include(x => x.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Passagers)
            .Include(x => x.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.Bus)
            .Include(x => x.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.Trajet).ThenInclude(t => t.VilleDepart)
            .Include(x => x.Paiement).ThenInclude(p => p.Reservation).ThenInclude(r => r.Voyage).ThenInclude(v => v.Trajet).ThenInclude(t => t.VilleArrivee)
            .FirstOrDefaultAsync(x => x.Id == recu.Id)
            ?? throw new InvalidOperationException("Reçu introuvable.");

        ParametreAgence agence = await Agence();
        return Produire(a => new RecuTemplate(complet, a), agence);
    }

    // ------------------------------------------------------------------
    // Réimpression
    // ------------------------------------------------------------------

    /// <summary>
    /// PDF enregistré de la facture. S'il manque (facture créée avant le
    /// branchement de DocumentService), il est généré et enregistré une fois.
    /// </summary>
    public async Task<byte[]> ObtenirFacturePdf(int factureId)
    {
        var ligne = await _db.Factures.AsNoTracking()
            .Where(f => f.Id == factureId)
            .Select(f => new { f.Id, f.ContenuPdf })
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("Facture introuvable.");
        if (ligne.ContenuPdf is { Length: > 0 })
            return ligne.ContenuPdf;

        byte[] pdf = await GenererFacture(new Facture { Id = factureId });
        await _db.Factures.Where(f => f.Id == factureId && f.ContenuPdf == null)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.ContenuPdf, pdf));
        return pdf;
    }

    /// <summary>PDF enregistré du reçu (généré et enregistré une fois s'il manque).</summary>
    public async Task<byte[]> ObtenirRecuPdf(int recuId)
    {
        var ligne = await _db.Recus.AsNoTracking()
            .Where(r => r.Id == recuId)
            .Select(r => new { r.Id, r.ContenuPdf })
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("Reçu introuvable.");
        if (ligne.ContenuPdf is { Length: > 0 })
            return ligne.ContenuPdf;

        byte[] pdf = await GenererRecu(new Recu { Id = recuId });
        await _db.Recus.Where(r => r.Id == recuId && r.ContenuPdf == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ContenuPdf, pdf));
        return pdf;
    }

    /// <summary>
    /// Factures et/ou reçus, filtrés par texte (numéro, référence, client,
    /// téléphone) et par date d'émission, les plus récents d'abord.
    /// </summary>
    public async Task<List<DocumentListItemDto>> ListerDocuments(string? recherche = null,
        TypeDocument? type = null, DateTime? du = null, DateTime? au = null, int limite = 300)
    {
        string? t = string.IsNullOrWhiteSpace(recherche) ? null : recherche.Trim();
        DateTime? debut = du?.Date;
        DateTime? fin = au?.Date.AddDays(1);
        var resultat = new List<DocumentListItemDto>();

        if (type is null or TypeDocument.Facture)
        {
            var q = _db.Factures.AsNoTracking().AsQueryable();
            if (t != null)
                q = q.Where(f => f.Numero.Contains(t) || f.Reservation.Reference.Contains(t)
                                 || f.Reservation.Client.NomComplet.Contains(t)
                                 || f.Reservation.Client.Telephone.Contains(t));
            if (debut != null) q = q.Where(f => f.DateEmission >= debut);
            if (fin != null) q = q.Where(f => f.DateEmission < fin);
            resultat.AddRange(await q.OrderByDescending(f => f.DateEmission).Take(limite)
                .Select(f => new DocumentListItemDto
                {
                    Type = TypeDocument.Facture,
                    DocumentId = f.Id,
                    Numero = f.Numero,
                    DateEmission = f.DateEmission,
                    ReservationId = f.ReservationId,
                    ReferenceReservation = f.Reservation.Reference,
                    Client = f.Reservation.Client.NomComplet,
                    ClientTelephone = f.Reservation.Client.Telephone,
                    Trajet = f.Reservation.Voyage.Trajet.VilleDepart.Nom + " -> " + f.Reservation.Voyage.Trajet.VilleArrivee.Nom,
                    Montant = f.MontantTTC,
                    Etat = f.Statut == StatutFacture.Annulee ? "Annulée"
                         : f.Reservation.Statut == StatutReservation.Payee ? "Payée" : "À payer",
                    EmisPar = f.Utilisateur.Personnel.Prenom + " " + f.Utilisateur.Personnel.Nom
                }).ToListAsync());
        }

        if (type is null or TypeDocument.Recu)
        {
            var q = _db.Recus.AsNoTracking().AsQueryable();
            if (t != null)
                q = q.Where(r => r.Numero.Contains(t) || r.Paiement.Reservation.Reference.Contains(t)
                                 || r.Paiement.Facture.Numero.Contains(t)
                                 || r.Paiement.Reservation.Client.NomComplet.Contains(t)
                                 || r.Paiement.Reservation.Client.Telephone.Contains(t));
            if (debut != null) q = q.Where(r => r.DateEmission >= debut);
            if (fin != null) q = q.Where(r => r.DateEmission < fin);
            resultat.AddRange(await q.OrderByDescending(r => r.DateEmission).Take(limite)
                .Select(r => new DocumentListItemDto
                {
                    Type = TypeDocument.Recu,
                    DocumentId = r.Id,
                    Numero = r.Numero,
                    DateEmission = r.DateEmission,
                    ReservationId = r.Paiement.ReservationId,
                    ReferenceReservation = r.Paiement.Reservation.Reference,
                    Client = r.Paiement.Reservation.Client.NomComplet,
                    ClientTelephone = r.Paiement.Reservation.Client.Telephone,
                    Trajet = r.Paiement.Reservation.Voyage.Trajet.VilleDepart.Nom + " -> " + r.Paiement.Reservation.Voyage.Trajet.VilleArrivee.Nom,
                    Montant = r.Paiement.Montant,
                    Etat = r.Paiement.Mode == ModePaiement.MobileMoney ? "Payé (Mobile Money)" : "Payé (espèces)",
                    EmisPar = r.Utilisateur.Personnel.Prenom + " " + r.Utilisateur.Personnel.Nom
                }).ToListAsync());
        }

        return resultat.OrderByDescending(d => d.DateEmission).Take(limite).ToList();
    }

    // ------------------------------------------------------------------
    // Liste des passagers et clôture de caisse (non enregistrées)
    // ------------------------------------------------------------------

    /// <summary>Liste des passagers du voyage (sièges occupés), pour le chauffeur.</summary>
    public async Task<byte[]> GenererManifeste(int voyageId)
    {
        Voyage voyage = await _db.Voyages
            .AsNoTracking()
            .Include(v => v.Trajet).ThenInclude(t => t.VilleDepart)
            .Include(v => v.Trajet).ThenInclude(t => t.VilleArrivee)
            .Include(v => v.Bus)
            .Include(v => v.Chauffeur).ThenInclude(c => c.Personnel)
            .FirstOrDefaultAsync(v => v.Id == voyageId)
            ?? throw new InvalidOperationException("Voyage introuvable.");

        List<LigneManifeste> lignes = await _db.Passagers
            .AsNoTracking()
            .Where(p => p.VoyageId == voyageId && p.SiegeOccupe != null)
            .OrderBy(p => p.NumeroSiege)
            .Select(p => new LigneManifeste(
                p.NumeroSiege, p.NomComplet, p.Telephone, p.Reservation.Reference,
                p.Reservation.Statut == StatutReservation.Payee))
            .ToListAsync();

        ParametreAgence agence = await Agence();
        DateTime maintenant = DateTime.Now;
        return Produire(a => new ManifesteTemplate(voyage, lignes, a, maintenant), agence);
    }

    /// <summary>Clôture de caisse du caissier <paramref name="utilisateurId"/> pour ce jour.</summary>
    public async Task<byte[]> GenererClotureCaisse(int utilisateurId, DateTime date)
    {
        var cloture = await new RapportService(_db).ObtenirClotureCaisse(utilisateurId, date);
        ParametreAgence agence = await Agence();
        DateTime maintenant = DateTime.Now;
        return Produire(a => new ClotureCaisseTemplate(cloture, a, maintenant), agence);
    }

    // ------------------------------------------------------------------
    // Ouverture
    // ------------------------------------------------------------------

    /// <summary>
    /// Écrit le PDF dans le dossier temporaire (AgenceBus) et l'ouvre avec le
    /// lecteur PDF de Windows (pour l'imprimer). Renvoie le chemin du fichier.
    /// </summary>
    public string OuvrirPdf(byte[] octets, string nomFichier = "document")
    {
        ArgumentNullException.ThrowIfNull(octets);
        string chemin = EnregistrerTemporaire(octets, nomFichier);
        try
        {
            Process.Start(new ProcessStartInfo(chemin) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Aucun lecteur PDF n'a pu ouvrir le document. Il est enregistré ici : {chemin}", ex);
        }
        return chemin;
    }

    /// <summary>Écrit le PDF dans %TEMP%\AgenceBus sans l'ouvrir. Renvoie le chemin.</summary>
    public static string EnregistrerTemporaire(byte[] octets, string nomFichier)
    {
        string dossier = Path.Combine(Path.GetTempPath(), "AgenceBus");
        Directory.CreateDirectory(dossier);

        string nom = new(nomFichier.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());
        if (string.IsNullOrWhiteSpace(nom))
            nom = "document";
        string chemin = Path.Combine(dossier, $"{nom}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.pdf");
        File.WriteAllBytes(chemin, octets);
        return chemin;
    }

    // ------------------------------------------------------------------
    // Outils
    // ------------------------------------------------------------------

    private async Task<ParametreAgence> Agence()
        => await _db.ParametresAgence.AsNoTracking()
               .FirstOrDefaultAsync(p => p.Id == DbInitializer.IdParametres)
           ?? new ParametreAgence { Id = DbInitializer.IdParametres };

    // Un logo illisible ne doit pas empêcher d'émettre une facture : on
    // recommence sans logo.
    private static byte[] Produire(Func<ParametreAgence, IDocument> modele, ParametreAgence agence)
    {
        try
        {
            return modele(agence).GeneratePdf();
        }
        catch (Exception) when (agence.Logo is { Length: > 0 })
        {
            agence.Logo = null;
            return modele(agence).GeneratePdf();
        }
    }
}
