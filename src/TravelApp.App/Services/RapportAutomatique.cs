using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TravelApp.Core.Services;

namespace TravelApp.App.Services;

// Crée tout seul le rapport journalier à minuit, sans ouvrir de fenêtre.
// Le fichier va dans le dossier « Rapports » et couvre la journée qui vient
// de finir. L'application doit rester ouverte pour que le rapport se crée.
public class RapportAutomatique : BackgroundService
{
    private readonly IServiceScopeFactory _portees;
    private readonly ILogger<RapportAutomatique> _journal;

    public RapportAutomatique(
        IServiceScopeFactory portees,
        ILogger<RapportAutomatique> journal)
    {
        _portees = portees;
        _journal = journal;
    }

    protected override async Task ExecuteAsync(CancellationToken arret)
    {
        while (!arret.IsCancellationRequested)
        {
            var maintenant = DateTime.Now;
            var prochainMinuit = maintenant.Date.AddDays(1);

            try
            {
                await Task.Delay(prochainMinuit - maintenant, arret);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            await CreerRapportAsync(DateTime.Today.AddDays(-1));
        }
    }

    private async Task CreerRapportAsync(DateTime jour)
    {
        try
        {
            using var portee = _portees.CreateScope();

            var service = portee.ServiceProvider
                .GetRequiredService<ServiceRapportsJournaliers>();

            var pdf = await service.PdfAsync(jour);

            var chemin = ImpressionPdf.EnregistrerSansOuvrir(
                pdf,
                "Rapport-" + jour.ToString("yyyy-MM-dd"));

            _journal.LogInformation("Rapport journalier créé : {Chemin}", chemin);
        }
        catch (Exception ex)
        {
            // Une erreur ici ne doit pas arrêter l'application.
            _journal.LogWarning(ex, "Impossible de créer le rapport journalier du {Jour}.", jour);
        }
    }
}
