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
}
