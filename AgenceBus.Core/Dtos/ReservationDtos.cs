// Propriétaire : Membre 1
// Objets échangés entre l'interface (membre 3) et ReservationService /
// SeatService. Propriétés modifiables pour la liaison WPF des formulaires.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Dtos;

/// <summary>Formulaire "Nouvelle réservation" (caissier de réservation).</summary>
public class ReservationRequest
{
    public int VoyageId { get; set; }

    // Client (celui qui paie ; il peut être l'un des passagers)
    public string ClientNomComplet { get; set; } = string.Empty;
    public string ClientTelephone { get; set; } = string.Empty;
    public string ClientNumeroCNI { get; set; } = string.Empty;

    /// <summary>Un passager par siège choisi sur le plan.</summary>
    public List<PassagerRequest> Passagers { get; set; } = new();
}

public class PassagerRequest
{
    public string NomComplet { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string NumeroCNI { get; set; } = string.Empty;
    public int NumeroSiege { get; set; }
}

/// <summary>Résultat de CreerReservation : de quoi afficher et ouvrir la facture.</summary>
public class ReservationResult
{
    public int ReservationId { get; set; }
    public string Reference { get; set; } = string.Empty;      // RES-2026-0001
    public int FactureId { get; set; }
    public string NumeroFacture { get; set; } = string.Empty;  // FAC-2026-0001
    public decimal MontantTotal { get; set; }
    public DateTime DateExpiration { get; set; }                // "À payer avant le ..."
    public StatutReservation Statut { get; set; }

    /// <summary>PDF de la facture (null si DocumentService n'est pas encore branché).</summary>
    public byte[]? FacturePdf { get; set; }
}

/// <summary>Un siège du plan (SeatService.ObtenirPlanSieges).</summary>
public class SiegeDto
{
    public int Numero { get; set; }
    public bool Occupe { get; set; }

    // Renseignés seulement si le siège est occupé
    public string? NomPassager { get; set; }
    public string? ReferenceReservation { get; set; }
    public StatutReservation? StatutReservation { get; set; }

    /// <summary>Occupé par une réservation payée (couleur différente sur le plan).</summary>
    public bool EstPaye => StatutReservation == Enums.StatutReservation.Payee;
}

/// <summary>Critères de RechercherReservations (tous facultatifs, combinés par ET).</summary>
public class ReservationCritere
{
    public string? Reference { get; set; }
    public string? NumeroFacture { get; set; }
    public string? Telephone { get; set; }   // client ou passager
    public string? Nom { get; set; }         // client ou passager, partie du nom
    public int? VoyageId { get; set; }

    /// <summary>
    /// Recherche libre (un seul champ à l'écran) : partie de la référence, du
    /// numéro de facture, du nom ou du téléphone du client ou d'un passager.
    /// </summary>
    public string? Texte { get; set; }

    /// <summary>Seulement les réservations créées par ce caissier ("Mes réservations").</summary>
    public int? CreeeParUtilisateurId { get; set; }
    public StatutReservation? Statut { get; set; }
    public DateTime? CreeeDu { get; set; }    // date de création, bornes incluses
    public DateTime? CreeeAu { get; set; }
    public int Limite { get; set; } = 500;
}

/// <summary>Ligne de la liste des réservations.</summary>
public class ReservationListItemDto
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string? NumeroFacture { get; set; }
    public string ClientNom { get; set; } = string.Empty;
    public string ClientTelephone { get; set; } = string.Empty;
    public int VoyageId { get; set; }
    public string Trajet { get; set; } = string.Empty;          // "Ville A -> Ville B"
    public DateTime DateDepart { get; set; }
    public int NbPassagers { get; set; }
    public string Sieges { get; set; } = string.Empty;          // "3, 4, 5"
    public decimal MontantTotal { get; set; }
    public StatutReservation Statut { get; set; }
    public DateTime DateCreation { get; set; }
    public DateTime DateExpiration { get; set; }
    public string Caissier { get; set; } = string.Empty;
    public int? FactureId { get; set; }
    public int? RecuId { get; set; }
    public string? NumeroRecu { get; set; }
}
