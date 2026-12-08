using Microsoft.EntityFrameworkCore;
using TravelApp.Core.Donnees;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Les chiffres et listes affichés sur le tableau de bord.
public class DonneesTableauDeBord
{
    public int ReservationsDuJour { get; set; }
    public decimal RecettesDuJour { get; set; }
    public int VoyagesActifs { get; set; }
    public decimal SoldesEnAttente { get; set; }
    public int BilletsDuJour { get; set; }
    public int ColisDuJour { get; set; }

    public List<Voyage> ProchainsVoyages { get; set; } = new();
    public List<Reservation> DernieresReservations { get; set; } = new();
}

// Calcule les statistiques réelles à partir de la base.
public class ServiceTableauDeBord
{
    private readonly ContexteTravel _contexte;

    public ServiceTableauDeBord(ContexteTravel contexte)
    {
        _contexte = contexte;
    }

    public async Task<DonneesTableauDeBord> ChargerAsync()
    {
        var maintenant = DateTime.Now;
        var debutJour = maintenant.Date;
        var finJour = debutJour.AddDays(1);

        var reservationsDuJour = await _contexte.Reservations
            .AsNoTracking()
            .CountAsync(r => r.DateReservation >= debutJour &&
                             r.DateReservation < finJour);

        var paiementsDuJour = await _contexte.Paiements
            .AsNoTracking()
            .Where(p => p.DatePaiement >= debutJour && p.DatePaiement < finJour)
            .ToListAsync();

        var recettesDuJour = paiementsDuJour.Sum(p =>
}
}
