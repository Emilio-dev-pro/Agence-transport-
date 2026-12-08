using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Toutes les opérations d'une journée, prêtes pour le rapport PDF.
public record RapportJournalier(
    DateTime Jour,
    decimal Recettes,
    decimal Depenses,
    decimal Solde,
    int NombreReservations,
    IReadOnlyList<Billet> Billets,
    IReadOnlyList<Colis> Colis,
    IReadOnlyList<Paiement> Paiements,
    IReadOnlyList<Depense> DepensesListe);

// Fabrique le rapport journalier : ce qui est entré et sorti pendant une
// journée. Il ne demande aucun compte connecté : le rapport automatique de
// minuit peut donc l'utiliser.
public class ServiceRapportsJournaliers
{
    private readonly ContexteTravel _contexte;

    public ServiceRapportsJournaliers(ContexteTravel contexte)
    {
        _contexte = contexte;
    }
}
