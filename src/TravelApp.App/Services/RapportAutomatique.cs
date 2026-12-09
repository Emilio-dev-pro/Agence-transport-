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
}
}
}
