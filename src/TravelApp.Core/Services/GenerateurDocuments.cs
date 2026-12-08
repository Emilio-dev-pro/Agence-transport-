using System.Net;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Fabrique le contenu HTML des documents imprimables :
// billet, facture et reçu. L'application transforme ensuite ce HTML en PDF.
public static class GenerateurDocuments
{
    public static string Billet(Reservation reservation, string nomAgence)
    {
        var lignesPassagers = string.Join("", reservation.Passagers
            .OrderBy(p => p.NumeroPlace)
            .Select(p => $"""
                <tr>
                    <td>{p.NumeroPlace}</td>
                    <td>{Html(p.Nom + " " + p.Prenom)}</td>
                    <td>{Html(p.Telephone ?? "")}</td>
                </tr>
                """));

        var corps = $"""
            <h1>Billet de voyage</h1>
            <p class="reference">Réservation {Html(reservation.Reference)}</p>

            <h2>{Html(reservation.Voyage.VilleDepart.Nom)} → {Html(reservation.Voyage.VilleArrivee.Nom)}</h2>

            <table class="infos">
                <tr><td>Date de départ</td><td>{reservation.Voyage.DateDepart:dd/MM/yyyy HH:mm}</td></tr>
                <tr><td>Date d'arrivée prévue</td><td>{reservation.Voyage.DateArrivee:dd/MM/yyyy HH:mm}</td></tr>
                <tr><td>Client</td><td>{Html(reservation.Client.NomComplet)} — {Html(reservation.Client.Telephone)}</td></tr>
                <tr><td>Statut</td><td>{Html(reservation.Statut)}</td></tr>
            </table>

            <h3>Passagers</h3>
            <table class="liste">
                <thead><tr><th>Place</th><th>Nom</th><th>Téléphone</th></tr></thead>
                <tbody>{lignesPassagers}</tbody>
            </table>

            <table class="infos">
                <tr><td>Montant total</td><td>{Argent(reservation.MontantTotal)}</td></tr>
                <tr><td>Déjà payé</td><td>{Argent(reservation.MontantPaye)}</td></tr>
                <tr><td>Reste à payer</td><td><strong>{Argent(reservation.Solde)}</strong></td></tr>
            </table>

            <p class="note">Présentez ce billet au moment du départ.</p>
            """;

        return Page(nomAgence, "Billet " + reservation.Reference, corps);
    }
}
