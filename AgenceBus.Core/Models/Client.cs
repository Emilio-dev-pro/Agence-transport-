// Propriétaire : Membre 1
// Table Client : la personne qui réserve (et paie). Elle peut aussi être l'un
// des passagers. Saisie par le caissier, le client n'utilise pas l'application.

namespace AgenceBus.Core.Models;

public class Client
{
    public int Id { get; set; }
    public string NomComplet { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string NumeroCNI { get; set; } = string.Empty;

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
