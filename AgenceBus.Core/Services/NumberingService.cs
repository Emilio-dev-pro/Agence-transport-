// Propriétaire : Membre 1
// Numéros séquentiels par année, sans trou, jamais réutilisés :
//     RES-2026-0001 (réservation), FAC-2026-0001 (facture), REC-2026-0001 (reçu)
//
// ProchainNumero DOIT être appelé dans la transaction qui enregistre le
// document : la ligne du compteur reste verrouillée jusqu'au Commit, donc deux
// caissiers qui valident en même temps obtiennent deux numéros différents. Si
// la transaction est annulée, le compteur revient en arrière (pas de trou).

using AgenceBus.Core.Data;
using AgenceBus.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace AgenceBus.Core.Services;

public class NumberingService
{
    private readonly AppDbContext _db;

    public NumberingService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<string> ProchainNumero(TypeCompteur type)
    {
        if (_db.Database.CurrentTransaction == null)
            throw new InvalidOperationException(
                "ProchainNumero doit être appelé dans une transaction " +
                "(db.Database.BeginTransactionAsync()).");

        int annee = DateTime.Now.Year;
        string typeTexte = type.ToString();

        // Crée la ligne de l'année si besoin (sans effet si elle existe), puis
        // incrémente : l'UPDATE verrouille la ligne jusqu'à la fin de la
        // transaction (équivalent de SELECT ... FOR UPDATE).
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"INSERT INTO Compteur (Type, Annee, DerniereValeur) VALUES ({typeTexte}, {annee}, 0)
               ON DUPLICATE KEY UPDATE DerniereValeur = DerniereValeur");
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE Compteur SET DerniereValeur = DerniereValeur + 1
               WHERE Type = {typeTexte} AND Annee = {annee}");

        int valeur = await _db.Database
            .SqlQuery<int>($@"SELECT DerniereValeur AS Value FROM Compteur
                              WHERE Type = {typeTexte} AND Annee = {annee}")
            .SingleAsync();

        return Formater(type, annee, valeur);
    }

    public static string Prefixe(TypeCompteur type) => type switch
    {
        TypeCompteur.Reservation => "RES",
        TypeCompteur.Facture => "FAC",
        TypeCompteur.Recu => "REC",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    // Au moins 4 chiffres : RES-2026-0001 ... RES-2026-9999, puis RES-2026-10000
    public static string Formater(TypeCompteur type, int annee, int valeur)
        => $"{Prefixe(type)}-{annee}-{valeur:D4}";
}
