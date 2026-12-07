using System.Globalization;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Les deux formats d'impression proposés pour les billets et les reçus de colis.
public enum FormatDocument
{
    // Rouleau de ticket thermique de 80 mm de large.
    Thermique80,

    // Feuille A5, pratique pour classer ou envoyer par e-mail.
    A5,
}

// Fabrique les documents imprimables (billet, facture, reçu, colis) au format PDF.
// La génération est faite directement en PDF : aucune fenêtre, aucun navigateur
// et aucune imprimante ne sont nécessaires. L'application enregistre ensuite le
// fichier et l'ouvre avec la visionneuse PDF de Windows.
public static class DocumentsPdf
{
    private const string Indigo = "#4F46E5";
    private const string IndigoFonce = "#312E81";
    private const string IndigoClair = "#EEF2FF";
    private const string Texte = "#111827";
    private const string Gris = "#6B7280";
    private const string GrisClair = "#E5E7EB";

    static DocumentsPdf()
    {
        // Licence gratuite (community) : obligatoire pour QuestPDF.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    // ================= BILLET DE VOYAGE (nouvelle billetterie) =================

    public static byte[] BilletVoyage(Billet billet, string nomAgence, FormatDocument format)
    {
        var thermique = format == FormatDocument.Thermique80;
        var qr = QrPng(billet.ContenuQr);

        return ComposerTicket(nomAgence, format, zone =>
        {
            zone.Column(colonne =>
            {
                // ----- En-tête -----
                colonne.Item().AlignCenter()
                    .Text(NomAffiche(nomAgence)).FontSize(thermique ? 9 : 12)
                    .Bold().FontColor(IndigoFonce);

                colonne.Item().PaddingTop(2).AlignCenter()
                    .Text("BILLET DE VOYAGE")
                    .FontSize(thermique ? 8 : 10)
                    .LetterSpacing(0.12f)
                    .FontColor(Gris);

                colonne.Item().PaddingTop(6).Height(2).Background(Indigo);

                // ----- Trajet -----
                colonne.Item().PaddingTop(10).AlignCenter()
                    .Text(billet.Trajet)
                    .FontSize(thermique ? 14 : 20)
                    .Bold().FontColor(Texte);

                colonne.Item().PaddingTop(2).AlignCenter()
                    .Text(billet.Voyage.DateDepart.ToString(
                        "dddd dd/MM/yyyy", CultureInfo.GetCultureInfo("fr-FR")))
                    .FontSize(thermique ? 8 : 10)
                    .FontColor(Gris);

                // ----- QR Code -----
                colonne.Item().PaddingTop(10).AlignCenter()
                    .Width(thermique ? 34 : 42, Unit.Millimetre)
                    .Image(qr);

                colonne.Item().PaddingTop(4).AlignCenter()
}
}
}
}
