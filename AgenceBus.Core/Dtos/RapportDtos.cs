// Propriétaire : Membre 2
// Tableau de bord, recettes et clôture de caisse (RapportService).

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Dtos;

/// <summary>Tableau de bord de l'administrateur (un jour donné).</summary>
public class DashboardStatsDto
{
    public DateTime Jour { get; set; }

    // Voyages
    public List<VoyageListItemDto> VoyagesDuJour { get; set; } = new();
    public int NbVoyagesEnCours { get; set; }
    /// <summary>Taux d'occupation moyen des voyages du jour non annulés (0 à 100).</summary>
    public double TauxOccupationMoyenJour { get; set; }
    public List<VoyageListItemDto> ProchainsDeparts { get; set; } = new();

    // Réservations
    public int NbReservationsJour { get; set; }
    public int NbReservationsEnAttente { get; set; }
    public decimal MontantEnAttente { get; set; }

    // Recettes (paiements encaissés)
    public int NbPaiementsJour { get; set; }
    public decimal RecettesJour { get; set; }
    public decimal RecettesMois { get; set; }
    public List<RecetteLigneDto> RecettesMoisParTrajet { get; set; } = new();
    public List<RecetteLigneDto> RecettesMoisParCaissier { get; set; } = new();
}

public enum RegroupementRecettes
{
    Jour,
    Trajet,
    Caissier
}

/// <summary>Une ligne de recettes (un jour, un trajet ou un caissier).</summary>
public class RecetteLigneDto
{
    /// <summary>Jour (yyyy-MM-dd), id du trajet ou id du caissier.</summary>
    public string Cle { get; set; } = string.Empty;
    public string Libelle { get; set; } = string.Empty;
    public int NbPaiements { get; set; }
    public decimal TotalEspeces { get; set; }
    public decimal TotalMobileMoney { get; set; }
    public decimal Total { get; set; }
}

/// <summary>Clôture de caisse d'un caissier de paiement pour un jour.</summary>
public class ClotureCaisseDto
{
    public DateTime Date { get; set; }
    public int UtilisateurId { get; set; }
    public string Caissier { get; set; } = string.Empty;
    public List<ClotureLigneDto> Lignes { get; set; } = new();
    public int NbPaiements => Lignes.Count;
    public decimal TotalEspeces => Lignes.Where(l => l.Mode == ModePaiement.Especes).Sum(l => l.Montant);
    public decimal TotalMobileMoney => Lignes.Where(l => l.Mode == ModePaiement.MobileMoney).Sum(l => l.Montant);
    public decimal Total => Lignes.Sum(l => l.Montant);
}

public class ClotureLigneDto
{
    public DateTime Heure { get; set; }
    public string NumeroRecu { get; set; } = string.Empty;
    public string ReferenceReservation { get; set; } = string.Empty;
    public string NumeroFacture { get; set; } = string.Empty;
    public string Client { get; set; } = string.Empty;
    public ModePaiement Mode { get; set; }
    public string? ReferenceTransaction { get; set; }
    public decimal Montant { get; set; }
}
