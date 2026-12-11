// Propriétaire : Membre 1
// Expire les réservations non payées dont la limite de paiement est passée :
// statut Expiree, sièges libérés, facture annulée, une ligne de journal
// (action automatique, sans utilisateur) par réservation.
//
// Appelé au démarrage puis toutes les minutes par un minuteur (App.xaml.cs,
// membre 3) :
//     int n = await new ExpirationService(new AppDbContext()).ExpirerReservations();
// Répétable sans danger, même si plusieurs PC l'exécutent en même temps : les
// réservations concernées sont verrouillées, le second PC n'en trouve plus.

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class ExpirationService
{
    private readonly AppDbContext _db;

    public ExpirationService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Renvoie le nombre de réservations expirées par cet appel.</summary>
    public async Task<int> ExpirerReservations()
    {
        ControleAcces.Oublier(_db);
        DateTime maintenant = DateTime.Now;
        string enAttente = StatutReservation.EnAttentePaiement.ToString();

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            // Verrouille les réservations à expirer : un paiement ou une
            // annulation en cours sur l'une d'elles passe avant ou après, jamais
            // en même temps.
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $@"SELECT Id FROM Reservation
                   WHERE Statut = {enAttente} AND DateExpiration <= {maintenant}
                   FOR UPDATE");

            List<Reservation> aExpirer = await _db.Reservations
                .Include(r => r.Passagers)
                .Include(r => r.Facture)
                .Where(r => r.Statut == StatutReservation.EnAttentePaiement
                            && r.DateExpiration <= maintenant)
                .ToListAsync();

            if (aExpirer.Count == 0)
                return 0;

            foreach (Reservation reservation in aExpirer)
            {
                reservation.Statut = StatutReservation.Expiree;
                foreach (Passager passager in reservation.Passagers)
                    passager.SiegeOccupe = null;
                if (reservation.Facture != null)
                    reservation.Facture.Statut = StatutFacture.Annulee;

                _db.JournalActivites.Add(new JournalActivite
                {
                    UtilisateurId = null, // action automatique
                    Action = "Expiration réservation",
                    Entite = nameof(Reservation),
                    EntiteId = reservation.Id,
                    DateAction = maintenant,
                    Details = $"{reservation.Reference} non payée avant le " +
                              $"{reservation.DateExpiration:dd/MM/yyyy HH:mm} - sièges libérés : " +
                              string.Join(", ", reservation.Passagers.Select(p => p.NumeroSiege).Order())
                });
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return aExpirer.Count;
        }
        finally
        {
            // Le contexte peut servir à autre chose ensuite : ne rien garder
            ControleAcces.Oublier(_db);
        }
    }
}
