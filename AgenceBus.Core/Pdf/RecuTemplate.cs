// Propriétaire : Membre 2
// Mise en page QuestPDF du REÇU (README, section 9), émis au paiement.
// Le reçu doit être chargé avec : Utilisateur -> Personnel, Paiement ->
// Facture, Paiement -> Reservation (Client, Passagers, Voyage -> Trajet ->
// villes, Voyage -> Bus).

using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using static AgenceBus.Core.Pdf.MiseEnPagePdf;

namespace AgenceBus.Core.Pdf;

public class RecuTemplate : IDocument
{
    private readonly Recu _recu;
    private readonly ParametreAgence _agence;

    public RecuTemplate(Recu recu, ParametreAgence agence)
    {
        _recu = recu;
        _agence = agence;
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Reçu {_recu.Numero}",
        Author = _agence.NomAgence
    };

    public void Compose(IDocumentContainer container)
    {
        Paiement p = _recu.Paiement;
        Reservation r = p.Reservation;
        Voyage v = r.Voyage;
        string devise = _agence.Devise;
        string sieges = string.Join(", ", r.Passagers.Select(x => x.NumeroSiege).Order());

        container.Page(page =>
        {
            Page(page);

            page.Header().Element(c => EnTete(c, _agence, "REÇU",
                ("N°", _recu.Numero),
                ("Le", DateHeure(_recu.DateEmission)),
                ("Réservation", r.Reference),
                ("Facture", p.Facture.Numero)));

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
                        ("Bus", TypeBus(v.Bus.Type)),
                        ("Passagers", r.NbPassagers.ToString()),
                        ("Sièges", sieges)));
                });

                col.Item().Element(c => Bloc(c, "Paiement",
                    ("Mode", Mode(p.Mode)),
                    ("Référence de la transaction", p.Mode == ModePaiement.MobileMoney ? p.ReferenceTransaction : null),
                    ("Date", DateHeure(p.DatePaiement))));

                col.Item().AlignRight().Width(300).Column(tot =>
                {
                    LigneTotal(tot, "Total de la facture", Montant(p.Facture.MontantTTC, devise));
                    LigneTotal(tot, "MONTANT REÇU", Montant(p.Montant, devise), principal: true);
                    LigneTotal(tot, "Reste à payer", Montant(0, devise));
                });

                col.Item().Element(c => Bandeau(c, "PAYÉ", null, Colors.Green.Darken2));

                col.Item().PaddingTop(10).Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("Encaissé par : ").FontColor(Grise);
                        t.Span(_recu.Utilisateur.Personnel.NomComplet).SemiBold();
                    });
                    row.ConstantItem(220).Height(70).Border(1).BorderColor(Bordure).Padding(6)
                        .Text("Signature et cachet").FontSize(8).FontColor(Grise);
                });
            });

            page.Footer().Element(c => PiedDePage(c,
                "Présentez ce reçu et votre pièce d'identité à l'embarquement.",
                "Merci de votre confiance et bon voyage !"));
        });
    }
}
