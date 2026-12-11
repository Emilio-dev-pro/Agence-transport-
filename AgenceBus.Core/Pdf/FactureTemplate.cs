// Propriétaire : Membre 2
// Mise en page QuestPDF de la FACTURE (README, section 9), émise à la
// création de la réservation, au format TICKET (rouleau de caisse 80 mm).
// La facture reçue doit être chargée avec : Reservation (Client, Passagers,
// Voyage -> Trajet -> villes, Voyage -> Bus) et Utilisateur -> Personnel.

using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using static AgenceBus.Core.Pdf.MiseEnPagePdf;

namespace AgenceBus.Core.Pdf;

public class FactureTemplate : IDocument
{
    private readonly Facture _facture;
    private readonly ParametreAgence _agence;

    public FactureTemplate(Facture facture, ParametreAgence agence)
    {
        _facture = facture;
        _agence = agence;
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Facture {_facture.Numero}",
        Author = _agence.NomAgence
    };

    public void Compose(IDocumentContainer container)
    {
        Reservation r = _facture.Reservation;
        Voyage v = r.Voyage;
        string devise = _agence.Devise;

        container.Page(page =>
        {
            PageTicket(page);

            page.Content().Column(col =>
            {
                EnTeteTicket(col, _agence, "FACTURE",
                    ("N°", _facture.Numero),
                    ("Émise le", DateHeure(_facture.DateEmission)),
                    ("Réservation", r.Reference));

                SectionTicket(col, "Client");
                LigneTicket(col, "Nom", r.Client.NomComplet);
                LigneTicket(col, "Téléphone", r.Client.Telephone);
                LigneTicket(col, "CNI", r.Client.NumeroCNI);

                SectionTicket(col, "Voyage");
                LigneTicket(col, "Trajet", $"{v.Trajet.VilleDepart.Nom} - {v.Trajet.VilleArrivee.Nom}");
                LigneTicket(col, "Départ", DateHeure(v.DateHeureDepart));
                LigneTicket(col, "Arrivée prévue", DateHeure(v.DateHeureArriveePrevue));
                LigneTicket(col, "Classe", TypeBus(v.Bus.Type));
                Pointilles(col);

                // Un billet par passager : siège, nom, prix
                SectionTicket(col, "Billets");
                foreach (Passager pa in r.Passagers.OrderBy(x => x.NumeroSiege))
                    LigneTicket(col, $"Siège {pa.NumeroSiege} - {pa.NomComplet}", Montant(v.PrixUnitaire, devise));
                Pointilles(col);

                LigneTicket(col, $"{r.NbPassagers} x {Montant(v.PrixUnitaire, devise)}", Montant(r.MontantTotal, devise));
                if (_facture.TauxTaxe > 0)
                {
                    LigneTicket(col, "Montant HT", Montant(_facture.MontantHT, devise));
                    LigneTicket(col, $"Taxe ({Pourcentage(_facture.TauxTaxe)} %)", Montant(_facture.MontantTaxe, devise));
                }
                LigneTicket(col, "TOTAL TTC", Montant(_facture.MontantTTC, devise), fort: true);

                // Statut au moment où le PDF est produit
                if (_facture.Statut == StatutFacture.Annulee)
                    StatutTicket(col, "FACTURE ANNULÉE", null);
                else if (r.Statut == StatutReservation.Payee)
                    StatutTicket(col, "PAYÉE", null);
                else
                    StatutTicket(col, "EN ATTENTE DE PAIEMENT",
                        $"À payer au guichet avant le {DateHeure(r.DateExpiration)}");

                LigneTicket(col, "Émise par", _facture.Utilisateur.Personnel.NomComplet);

                PiedTicket(col, _agence.ConditionsGenerales, "Merci de votre confiance et bon voyage !");
            });
        });
    }
}
