// Propriétaire : Membre 2
// Mise en page QuestPDF de la FACTURE (README, section 9), émise à la
// création de la réservation. La facture reçue doit être chargée avec :
// Reservation (Client, Passagers, Voyage -> Trajet -> villes, Voyage -> Bus)
// et Utilisateur -> Personnel.

using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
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
            Page(page);

            page.Header().Element(c => EnTete(c, _agence, "FACTURE",
                ("N°", _facture.Numero),
                ("Émise le", DateHeure(_facture.DateEmission)),
                ("Réservation", r.Reference)));

            page.Content().Column(col =>
            {
                col.Spacing(10);

                col.Item().Row(row =>
                {
                    row.RelativeItem().Element(c => Bloc(c, "Client",
                        ("Nom", r.Client.NomComplet),
                        ("Téléphone", r.Client.Telephone),
                        ("CNI", r.Client.NumeroCNI)));
                    row.ConstantItem(10);
                    row.RelativeItem().Element(c => Bloc(c, "Voyage",
                        ("Trajet", v.Trajet.Libelle),
                        ("Départ", DateHeure(v.DateHeureDepart)),
                        ("Arrivée prévue", DateHeure(v.DateHeureArriveePrevue)),
                        ("Bus", TypeBus(v.Bus.Type))));
                });

                // Désignation | Quantité | Prix unitaire | Total
                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd =>
                    {
                        cd.RelativeColumn(5);
                        cd.ConstantColumn(60);
                        cd.ConstantColumn(100);
                        cd.ConstantColumn(110);
                    });
                    t.Header(h =>
                    {
                        h.Cell().Element(CelluleEntete).Text("Désignation");
                        h.Cell().Element(CelluleEntete).AlignRight().Text("Quantité");
                        h.Cell().Element(CelluleEntete).AlignRight().Text("Prix unitaire");
                        h.Cell().Element(CelluleEntete).AlignRight().Text("Total");
                    });
                    t.Cell().Element(Cellule).Text(
                        $"Billet de bus {v.Trajet.VilleDepart.Nom} - {v.Trajet.VilleArrivee.Nom} ({TypeBus(v.Bus.Type)})");
                    t.Cell().Element(Cellule).AlignRight().Text(r.NbPassagers.ToString());
                    t.Cell().Element(Cellule).AlignRight().Text(Montant(v.PrixUnitaire, devise));
                    t.Cell().Element(Cellule).AlignRight().Text(Montant(r.MontantTotal, devise));
                });

                // Passagers et sièges
                col.Item().Column(p =>
                {
                    p.Item().PaddingBottom(3).Text("PASSAGERS").FontSize(9).Bold().FontColor(Principale);
                    p.Item().Table(t =>
                    {
                        t.ColumnsDefinition(cd =>
                        {
                            cd.ConstantColumn(50);
                            cd.RelativeColumn(3);
                            cd.RelativeColumn(2);
                            cd.RelativeColumn(2);
                        });
                        t.Header(h =>
                        {
                            h.Cell().Element(CelluleEntete).Text("Siège");
                            h.Cell().Element(CelluleEntete).Text("Nom");
                            h.Cell().Element(CelluleEntete).Text("Téléphone");
                            h.Cell().Element(CelluleEntete).Text("CNI");
                        });
                        foreach (Passager pa in r.Passagers.OrderBy(x => x.NumeroSiege))
                        {
                            t.Cell().Element(Cellule).Text(pa.NumeroSiege.ToString()).Bold();
                            t.Cell().Element(Cellule).Text(pa.NomComplet);
                            t.Cell().Element(Cellule).Text(pa.Telephone);
                            t.Cell().Element(Cellule).Text(pa.NumeroCNI);
                        }
                    });
                });

                // Totaux : HT, taxe (si taux > 0), TTC
                col.Item().AlignRight().Width(300).Column(tot =>
                {
                    if (_facture.TauxTaxe > 0)
                    {
                        LigneTotal(tot, "Montant HT", Montant(_facture.MontantHT, devise));
                        LigneTotal(tot, $"Taxe ({Pourcentage(_facture.TauxTaxe)} %)", Montant(_facture.MontantTaxe, devise));
                    }
                    LigneTotal(tot, "TOTAL TTC", Montant(_facture.MontantTTC, devise), principal: true);
                });

                // Statut au moment où le PDF est produit (à l'émission :
                // toujours "en attente de paiement")
                col.Item().Element(c =>
                {
                    if (_facture.Statut == StatutFacture.Annulee)
                        Bandeau(c, "FACTURE ANNULÉE", null, Colors.Red.Darken2);
                    else if (r.Statut == StatutReservation.Payee)
                        Bandeau(c, "PAYÉE", null, Colors.Green.Darken2);
                    else
                        Bandeau(c, "EN ATTENTE DE PAIEMENT",
                            $"À payer avant le {DateHeure(r.DateExpiration)}", Colors.Orange.Darken3);
                });

                col.Item().Text(t =>
                {
                    t.Span("Émise par : ").FontColor(Grise);
                    t.Span(_facture.Utilisateur.Personnel.NomComplet).SemiBold();
                });
            });

            page.Footer().Element(c => PiedDePage(c,
                _agence.ConditionsGenerales,
                "Merci de votre confiance et bon voyage !"));
        });
    }
}
