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

    public static string Facture(Facture facture, string nomAgence)
    {
        var reservation = facture.Reservation;

        var corps = $"""
            <h1>Facture</h1>
            <p class="reference">N° {Html(facture.Numero)} — émise le {facture.DateEmission:dd/MM/yyyy}</p>

            <table class="infos">
                <tr><td>Client</td><td>{Html(reservation.Client.NomComplet)}</td></tr>
                <tr><td>Téléphone</td><td>{Html(reservation.Client.Telephone)}</td></tr>
                <tr><td>Réservation</td><td>{Html(reservation.Reference)}</td></tr>
                <tr><td>Trajet</td><td>{Html(reservation.Voyage.VilleDepart.Nom)} → {Html(reservation.Voyage.VilleArrivee.Nom)}</td></tr>
                <tr><td>Date du voyage</td><td>{reservation.Voyage.DateDepart:dd/MM/yyyy HH:mm}</td></tr>
                <tr><td>Passagers</td><td>{reservation.Passagers.Count}</td></tr>
            </table>

            <table class="liste">
                <thead><tr><th>Désignation</th><th class="droite">Montant</th></tr></thead>
                <tbody>
                    <tr>
                        <td>Transport {Html(reservation.Voyage.VilleDepart.Nom)} → {Html(reservation.Voyage.VilleArrivee.Nom)} ({reservation.Passagers.Count} place(s))</td>
                        <td class="droite">{Argent(reservation.MontantTotal)}</td>
                    </tr>
                </tbody>
            </table>

            <table class="infos">
                <tr><td>Total</td><td><strong>{Argent(reservation.MontantTotal)}</strong></td></tr>
                <tr><td>Déjà payé</td><td>{Argent(reservation.MontantPaye)}</td></tr>
                <tr><td>Solde</td><td>{Argent(reservation.Solde)}</td></tr>
                <tr><td>Statut</td><td>{Html(facture.Statut)}</td></tr>
            </table>
            """;

        return Page(nomAgence, "Facture " + facture.Numero, corps);
    }

    public static string RecuDocument(Recu recu, string nomAgence)
    {
        var paiement = recu.Paiement;
        var reservation = paiement.Reservation;
        var estRemboursement = paiement.Type == Constantes.Remboursement;

        var corps = $"""
            <h1>{(estRemboursement ? "Reçu de remboursement" : "Reçu de paiement")}</h1>
            <p class="reference">N° {Html(recu.Numero)} — {recu.DateEmission:dd/MM/yyyy HH:mm}</p>

            <table class="infos">
                <tr><td>Reçu de</td><td>{Html(reservation.Client.NomComplet)}</td></tr>
                <tr><td>Réservation</td><td>{Html(reservation.Reference)}</td></tr>
                <tr><td>Trajet</td><td>{Html(reservation.Voyage.VilleDepart.Nom)} → {Html(reservation.Voyage.VilleArrivee.Nom)}</td></tr>
                <tr><td>Mode</td><td>{Html(paiement.ModePaiement)}</td></tr>
                <tr><td>Référence</td><td>{Html(paiement.Reference ?? "—")}</td></tr>
            </table>

            <p class="montant">{(estRemboursement ? "Montant remboursé" : "Montant reçu")} : {Argent(recu.Montant)}</p>

            <table class="infos">
                <tr><td>Total de la réservation</td><td>{Argent(reservation.MontantTotal)}</td></tr>
                <tr><td>Déjà payé</td><td>{Argent(reservation.MontantPaye)}</td></tr>
                <tr><td>Reste à payer</td><td>{Argent(reservation.Solde)}</td></tr>
            </table>
            """;

        return Page(nomAgence, "Reçu " + recu.Numero, corps);
    }

    private static string Page(string nomAgence, string titre, string corps)
    {
        return $$"""
            <!DOCTYPE html>
            <html lang="fr">
            <head>
                <meta charset="utf-8">
                <title>{{Html(titre)}}</title>
                <style>
                    @page { size: A4; margin: 18mm; }
                    * { box-sizing: border-box; }
                    body {
                        font-family: "Segoe UI", Arial, sans-serif;
                        color: #121820;
                        margin: 0;
                        font-size: 13px;
                    }
                    header {
                        display: flex;
                        justify-content: space-between;
                        align-items: center;
                        border-bottom: 3px solid #0FA9BE;
                        padding-bottom: 10px;
                        margin-bottom: 24px;
                    }
                    header .logo { font-size: 22px; font-weight: bold; color: #0B3B46; }
                    header .sous { color: #5A6672; font-size: 12px; }
                    h1 { font-size: 22px; margin: 0 0 4px; color: #0B3B46; }
                    h2 { font-size: 18px; margin: 18px 0 10px; }
                    h3 { font-size: 14px; margin: 18px 0 8px; }
                    .reference { color: #5A6672; margin: 0 0 16px; }
                    table { width: 100%; border-collapse: collapse; }
                    table.infos { margin: 14px 0; }
                    table.infos td { padding: 5px 0; border-bottom: 1px solid #E1E6EB; }
                    table.infos td:first-child { color: #5A6672; width: 42%; }
                    table.liste { margin: 10px 0 18px; }
                    table.liste th, table.liste td {
                        text-align: left;
                        padding: 8px;
                        border-bottom: 1px solid #E1E6EB;
                    }
                    table.liste th { background: #F2F6F8; color: #33404C; }
                    .droite { text-align: right; }
                    .montant {
                        font-size: 18px;
                        font-weight: bold;
                        color: #0B3B46;
                        border: 2px solid #0FA9BE;
                        border-radius: 8px;
                        padding: 12px 16px;
                        margin: 18px 0;
                    }
                    .note { margin-top: 26px; color: #5A6672; font-style: italic; }
                    footer { margin-top: 34px; color: #8A95A0; font-size: 10px; text-align: center; }
                </style>
            </head>
            <body>
                <header>
                    <div class="logo">{{Html(nomAgence)}}</div>
                    <div class="sous">Agence de voyage — gestion des réservations</div>
                </header>
                {{corps}}
                <footer>Document généré par TravelAPP — {{DateTime.Now:dd/MM/yyyy HH:mm}}</footer>
            </body>
            </html>
            """;
    }

    private static string Html(string texte)
    {
        return WebUtility.HtmlEncode(texte);
    }

    private static string Argent(decimal montant)
    {
        return montant.ToString("N0") + " FCFA";
    }
}
