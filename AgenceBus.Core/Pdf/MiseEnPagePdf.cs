// Propriétaire : Membre 2
// Éléments communs aux quatre documents PDF : format de page, en-tête de
// l'agence (depuis ParametreAgence), pied de page numéroté, blocs
// d'informations, cellules de tableau et formats (montants, dates) en français.

using System.Globalization;
using AgenceBus.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AgenceBus.Core.Pdf;

internal static class MiseEnPagePdf
{
    public const string Principale = "#1E3A8A";
    public const string Claire = "#E8EEF9";
    public const string Grise = "#6B7280";
    public const string Bordure = "#CBD5E1";

    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    // ------------------------------------------------------------------
    // Formats
    // ------------------------------------------------------------------

    /// <summary>"12 500 FCFA" (décimales seulement si nécessaires).</summary>
    public static string Montant(decimal montant, string devise)
    {
        string format = montant == decimal.Truncate(montant) ? "N0" : "N2";
        // Espaces normales : certaines polices n'ont pas l'espace fine insécable
        string texte = montant.ToString(format, Fr).Replace(' ', ' ').Replace(' ', ' ');
        return string.IsNullOrWhiteSpace(devise) ? texte : $"{texte} {devise}";
    }

    public static string DateHeure(DateTime d) => d.ToString("dd/MM/yyyy 'à' HH:mm", Fr);
    public static string Date(DateTime d) => d.ToString("dd/MM/yyyy", Fr);
    public static string Heure(DateTime d) => d.ToString("HH:mm", Fr);
    public static string Pourcentage(decimal taux) => taux.ToString("0.##", Fr);

    public static string TypeBus(Enums.TypeBus type) => type.ToString();

    public static string Statut(Enums.StatutVoyage statut) => statut switch
    {
        Enums.StatutVoyage.Planifie => "Planifié",
        Enums.StatutVoyage.EnCours => "En cours",
        Enums.StatutVoyage.Termine => "Terminé",
        Enums.StatutVoyage.Annule => "Annulé",
        _ => statut.ToString()
    };

    public static string Mode(Enums.ModePaiement mode) => mode switch
    {
        Enums.ModePaiement.Especes => "Espèces",
        Enums.ModePaiement.MobileMoney => "Mobile Money",
        _ => mode.ToString()
    };

    // ------------------------------------------------------------------
    // Page, en-tête, pied de page
    // ------------------------------------------------------------------

    public static void Page(PageDescriptor page)
    {
        page.Size(PageSizes.A4);
        page.Margin(32);
        page.DefaultTextStyle(t => t.FontSize(10).FontColor(Colors.Grey.Darken4));
    }

    /// <summary>
    /// Agence à gauche (logo, nom, coordonnées, n° contribuable, RC) ; titre
    /// du document et ses références à droite.
    /// </summary>
    public static void EnTete(IContainer conteneur, ParametreAgence agence, string titre,
        params (string Libelle, string Valeur)[] references)
    {
        conteneur.PaddingBottom(14).Column(col =>
        {
            col.Item().Row(row =>
            {
                row.RelativeItem().Row(gauche =>
                {
                    if (agence.Logo is { Length: > 0 })
                        gauche.ConstantItem(64).Height(64).PaddingRight(10).Image(agence.Logo).FitArea();

                    gauche.RelativeItem().Column(c =>
                    {
                        c.Item().Text(Ou(agence.NomAgence, "Agence de voyages"))
                            .FontSize(15).Bold().FontColor(Principale);
                        Ligne(c, agence.Adresse);
                        Ligne(c, Joindre(" - ",
                            Prefixe("Tél. ", agence.Telephone), agence.Email));
                        Ligne(c, Joindre(" - ",
                            Prefixe("N° contribuable : ", agence.NumeroContribuable),
                            Prefixe("RC : ", agence.RegistreCommerce)));
                    });
                });

                row.ConstantItem(210).AlignRight().Column(c =>
                {
                    c.Item().AlignRight().Text(titre).FontSize(20).Bold().FontColor(Principale);
                    foreach (var (libelle, valeur) in references)
                    {
                        c.Item().AlignRight().Text(t =>
                        {
                            t.Span(libelle + " : ").FontColor(Grise);
                            t.Span(valeur).SemiBold();
                        });
                    }
                });
            });
            col.Item().PaddingTop(8).LineHorizontal(1.5f).LineColor(Principale);
        });
    }

    /// <summary>Texte facultatif (conditions, remerciement) puis "Page x / y".</summary>
    public static void PiedDePage(IContainer conteneur, params string?[] textes)
    {
        conteneur.Column(col =>
        {
            col.Item().LineHorizontal(0.5f).LineColor(Bordure);
            foreach (string? texte in textes.Where(t => !string.IsNullOrWhiteSpace(t)))
                col.Item().PaddingTop(3).Text(texte!).FontSize(8).FontColor(Grise);
            col.Item().PaddingTop(3).AlignRight().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(8).FontColor(Grise));
                t.Span("Page ");
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        });
    }

    // ------------------------------------------------------------------
    // Blocs et tableaux
    // ------------------------------------------------------------------

    /// <summary>Encadré avec un titre et des lignes "libellé : valeur".</summary>
    public static void Bloc(IContainer conteneur, string titre, params (string Libelle, string? Valeur)[] lignes)
    {
        conteneur.Border(1).BorderColor(Bordure).Background(Colors.White).Padding(8).Column(col =>
        {
            col.Item().PaddingBottom(4).Text(titre.ToUpperInvariant()).FontSize(9).Bold().FontColor(Principale);
            foreach (var (libelle, valeur) in lignes.Where(l => !string.IsNullOrWhiteSpace(l.Valeur)))
            {
                col.Item().Text(t =>
                {
                    t.Span(libelle + " : ").FontColor(Grise);
                    t.Span(valeur!);
                });
            }
        });
    }

    public static IContainer CelluleEntete(IContainer c)
        => c.Background(Principale).PaddingVertical(5).PaddingHorizontal(6)
            .DefaultTextStyle(t => t.FontColor(Colors.White).SemiBold().FontSize(9));

    public static IContainer Cellule(IContainer c)
        => c.BorderBottom(0.5f).BorderColor(Bordure).PaddingVertical(4).PaddingHorizontal(6);

    /// <summary>Ligne de total alignée à droite (en gras si <paramref name="principal"/>).</summary>
    public static void LigneTotal(ColumnDescriptor col, string libelle, string valeur, bool principal = false)
    {
        col.Item().Background(principal ? Claire : Colors.White).PaddingVertical(principal ? 5 : 2)
            .PaddingHorizontal(6).Row(r =>
            {
                var gauche = r.RelativeItem().AlignRight().Text(libelle);
                var droite = r.ConstantItem(130).AlignRight().Text(valeur);
                if (principal)
                {
                    gauche.Bold().FontSize(12);
                    droite.Bold().FontSize(12).FontColor(Principale);
                }
            });
    }

    /// <summary>Bandeau de statut (ex. "EN ATTENTE DE PAIEMENT").</summary>
    public static void Bandeau(IContainer conteneur, string texte, string? sousTexte, string couleur)
    {
        conteneur.Border(1.5f).BorderColor(couleur).Padding(8).Column(c =>
        {
            c.Item().AlignCenter().Text(texte).FontSize(13).Bold().FontColor(couleur);
            if (!string.IsNullOrWhiteSpace(sousTexte))
                c.Item().AlignCenter().Text(sousTexte);
        });
    }

    private static void Ligne(ColumnDescriptor col, string? texte)
    {
        if (!string.IsNullOrWhiteSpace(texte))
            col.Item().Text(texte).FontSize(9).FontColor(Grise);
    }

    private static string Ou(string? valeur, string defaut) => string.IsNullOrWhiteSpace(valeur) ? defaut : valeur;
    private static string? Prefixe(string prefixe, string? valeur) => string.IsNullOrWhiteSpace(valeur) ? null : prefixe + valeur;
    private static string Joindre(string separateur, params string?[] parties)
        => string.Join(separateur, parties.Where(p => !string.IsNullOrWhiteSpace(p)));
}
