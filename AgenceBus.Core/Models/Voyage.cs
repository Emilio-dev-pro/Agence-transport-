// Propriétaire : Membre 1
// Table Voyage : un trajet à une date/heure, avec un bus et un chauffeur.
// PrixUnitaire est copié depuis le Tarif (trajet + type du bus) à la création
// et ne change plus ensuite. Nombre de sièges = capacité du bus affecté.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Models;

public class Voyage
{
    public int Id { get; set; }
    public int TrajetId { get; set; }
    public int BusId { get; set; }
    public int ChauffeurId { get; set; }
    public DateTime DateHeureDepart { get; set; }
    public DateTime DateHeureArriveePrevue { get; set; }
    public decimal PrixUnitaire { get; set; }
    public StatutVoyage Statut { get; set; } = StatutVoyage.Planifie;

    public Trajet Trajet { get; set; } = null!;
    public Bus Bus { get; set; } = null!;
    public Chauffeur Chauffeur { get; set; } = null!;
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();

    // Tous les passagers du voyage (y compris annulés : filtrer sur SiegeOccupe)
    public ICollection<Passager> Passagers { get; set; } = new List<Passager>();
}
