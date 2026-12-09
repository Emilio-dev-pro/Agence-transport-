using System.Diagnostics;
using System.IO;

namespace TravelApp.App.Services;

// Enregistre un document PDF dans « Documents\Voyage Pro\Documents » puis
// l'ouvre avec la visionneuse PDF de Windows (d'où l'on peut imprimer ou
// enregistrer). Les rapports journaliers automatiques vont dans le
// sous-dossier « Rapports ».
// Le PDF est fabriqué par TravelApp.Core.Services.DocumentsPdf : aucune fenêtre
// intermédiaire, aucun navigateur et aucun pilote d'imprimante n'est nécessaire.
public static class ImpressionPdf
{
    public static string DossierRacine => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Voyage Pro");

    public static string DossierDocuments => Path.Combine(DossierRacine, "Documents");

    public static string DossierRapports => Path.Combine(DossierRacine, "Rapports");

    public static async Task ImprimerAsync(Func<byte[]> creerPdf, string nomFichier)
    {
        var cheminPdf = await Task.Run(() => Enregistrer(creerPdf(), nomFichier));

        Ouvrir(cheminPdf);
    }

    // Enregistre un PDF sans l'ouvrir (rapport automatique de minuit).
}
