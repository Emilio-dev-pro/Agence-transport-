// Propriétaire : Membre 1
// Résultat de PaiementService.EnregistrerPaiement.

using AgenceBus.Core.Enums;

namespace AgenceBus.Core.Dtos;

public class PaiementResult
{
    public int PaiementId { get; set; }
    public int ReservationId { get; set; }
    public string ReferenceReservation { get; set; } = string.Empty; // RES-2026-0001
    public string NumeroFacture { get; set; } = string.Empty;        // FAC-2026-0001
    public int RecuId { get; set; }
    public string NumeroRecu { get; set; } = string.Empty;           // REC-2026-0001
    public decimal Montant { get; set; }
    public ModePaiement Mode { get; set; }
    public string? ReferenceTransaction { get; set; }
    public DateTime DatePaiement { get; set; }

    /// <summary>PDF du reçu (null si DocumentService n'est pas encore branché).</summary>
    public byte[]? RecuPdf { get; set; }
}
