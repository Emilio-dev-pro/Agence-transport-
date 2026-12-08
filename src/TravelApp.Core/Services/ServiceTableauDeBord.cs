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
