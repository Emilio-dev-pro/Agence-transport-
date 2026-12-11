// Propriétaire : Membre 1
// Plan des sièges d'un voyage : sièges numérotés de 1 à la capacité du bus.
// Un siège est occupé tant qu'un passager le tient (SiegeOccupe non NULL) :
// une réservation annulée ou expirée libère ses sièges.
// L'écran du plan se rafraîchit toutes les 5 secondes (membre 3) : la
// requête ne lit que le strict nécessaire.

using AgenceBus.Core.Data;
using AgenceBus.Core.Dtos;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class SeatService
{
    private readonly AppDbContext _db;

    public SeatService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<SiegeDto>> ObtenirPlanSieges(int voyageId)
    {
        int? capacite = await _db.Voyages
            .Where(v => v.Id == voyageId)
            .Select(v => (int?)v.Bus.Capacite)
            .SingleOrDefaultAsync();

        if (capacite == null)
            throw new InvalidOperationException("Voyage introuvable.");

        var occupes = await _db.Passagers
            .AsNoTracking()
            .Where(p => p.VoyageId == voyageId && p.SiegeOccupe != null)
            .Select(p => new
            {
                Siege = p.SiegeOccupe!.Value,
                p.NomComplet,
                p.Reservation.Reference,
                p.Reservation.Statut
            })
            .ToDictionaryAsync(p => p.Siege);

        var plan = new List<SiegeDto>(capacite.Value);
        for (int numero = 1; numero <= capacite.Value; numero++)
        {
            plan.Add(occupes.TryGetValue(numero, out var p)
                ? new SiegeDto
                {
                    Numero = numero,
                    Occupe = true,
                    NomPassager = p.NomComplet,
                    ReferenceReservation = p.Reference,
                    StatutReservation = p.Statut
                }
                : new SiegeDto { Numero = numero });
        }
        return plan;
    }

    /// <summary>Nombre de places libres (listes de voyages, tableau de bord).</summary>
    public async Task<int> CompterPlacesLibres(int voyageId)
    {
        int? capacite = await _db.Voyages
            .Where(v => v.Id == voyageId)
            .Select(v => (int?)v.Bus.Capacite)
            .SingleOrDefaultAsync();

        if (capacite == null)
            throw new InvalidOperationException("Voyage introuvable.");

        int occupes = await _db.Passagers
            .CountAsync(p => p.VoyageId == voyageId && p.SiegeOccupe != null);
        return capacite.Value - occupes;
    }
}
