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
    public static string EnregistrerSansOuvrir(byte[] contenu, string nomFichier)
    {
        return Enregistrer(contenu, nomFichier, DossierRapports);
    }

    private static string Enregistrer(
        byte[] contenu,
        string nomFichier,
        string? dossier = null)
    {
        dossier ??= DossierDocuments;

        Directory.CreateDirectory(dossier);

        // On évite les caractères interdits dans les noms de fichiers.
        foreach (var interdit in Path.GetInvalidFileNameChars())
        {
            nomFichier = nomFichier.Replace(interdit, '-');
        }

        var chemin = Path.Combine(dossier, nomFichier + ".pdf");

        try
        {
            File.WriteAllBytes(chemin, contenu);
        }
        catch (IOException)
        {
            // Le fichier est déjà ouvert dans une visionneuse : on en crée un autre.
            chemin = Path.Combine(
                dossier,
                nomFichier + "-" + DateTime.Now.ToString("HHmmss") + ".pdf");

            File.WriteAllBytes(chemin, contenu);
        }

        return chemin;
    }

    private static void Ouvrir(string cheminPdf)
    {
        try
        {
            Process.Start(new ProcessStartInfo(cheminPdf) { UseShellExecute = true });
        }
        catch (Exception)
        {
            // Aucune visionneuse PDF associée : on montre au moins le dossier.
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "/select,\"" + cheminPdf + "\"",
                UseShellExecute = true,
            });
        }
    }
}
