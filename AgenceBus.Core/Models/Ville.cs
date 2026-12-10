// Propriétaire : Membre 1
// Table Ville. PosX / PosY = position en pixels sur l'image Assets/carte.png
// (fixée par l'administrateur en cliquant sur la carte ; 0,0 = pas encore
// placée).

namespace AgenceBus.Core.Models;

public class Ville
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public int PosX { get; set; }
    public int PosY { get; set; }
}
