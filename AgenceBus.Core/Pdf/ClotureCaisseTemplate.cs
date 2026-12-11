// Propriétaire : Membre 2
// Mise en page QuestPDF de la CLÔTURE DE CAISSE d'un caissier de paiement
// pour un jour : liste de ses paiements, totaux espèces / Mobile Money.

using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using static AgenceBus.Core.Pdf.MiseEnPagePdf;

namespace AgenceBus.Core.Pdf;

public class ClotureCaisseTemplate : IDocument
{
    private readonly ClotureCaisseDto _cloture;
    private readonly ParametreAgence _agence;
    private readonly DateTime _editeLe;

    public ClotureCaisseTemplate(ClotureCaisseDto cloture, ParametreAgence agence, DateTime editeLe)
    {
        _cloture = cloture;
        _agence = agence;
        _editeLe = editeLe;
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Clôture de caisse - {_cloture.Caissier} - {Date(_cloture.Date)}",
        Author = _agence.NomAgence
    };

    public void Compose(IDocumentContainer container)
    {
        ClotureCaisseDto c = _cloture;
        string devise = _agence.Devise;

        container.Page(page =>
        {
            Page(page);

            page.Header().Element(x => EnTete(x, _agence, "CLÔTURE DE CAISSE",
                ("Journée du", Date(c.Date)),
                ("Caissier", c.Caissier),
                ("Éditée le", DateHeure(_editeLe))));

            page.Content().Column(col =>
            {
                col.Spacing(10);

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd =>
                    {
                        cd.ConstantColumn(40);
                        cd.ConstantColumn(88);
                        cd.ConstantColumn(88);
                        cd.RelativeColumn(3);
                        cd.RelativeColumn(2);
                        cd.ConstantColumn(85);
                    });
                    t.Header(h =>
                    {
                        h.Cell().Element(CelluleEntete).Text("Heure");
                        h.Cell().Element(CelluleEntete).Text("Reçu");
                        h.Cell().Element(CelluleEntete).Text("Réservation");
                        h.Cell().Element(CelluleEntete).Text("Client");
                        h.Cell().Element(CelluleEntete).Text("Mode");
                        h.Cell().Element(CelluleEntete).AlignRight().Text("Montant");
                    });
                    foreach (ClotureLigneDto l in c.Lignes)
                    {
                        t.Cell().Element(Cellule).Text(Heure(l.Heure));
                        t.Cell().Element(Cellule).Text(l.NumeroRecu);
                        t.Cell().Element(Cellule).Text(l.ReferenceReservation);
                        t.Cell().Element(Cellule).Text(l.Client);
                        t.Cell().Element(Cellule).Column(m =>
                        {
                            m.Item().Text(Mode(l.Mode));
                            if (l.Mode == ModePaiement.MobileMoney && !string.IsNullOrEmpty(l.ReferenceTransaction))
                                m.Item().Text(l.ReferenceTransaction).FontSize(7).FontColor(Grise);
                        });
                        t.Cell().Element(Cellule).AlignRight().Text(Montant(l.Montant, devise));
                    }
                });

                if (c.Lignes.Count == 0)
                    col.Item().AlignCenter().Text("Aucun paiement encaissé ce jour-là.").Italic().FontColor(Grise);

                col.Item().AlignRight().Width(300).Column(tot =>
                {
                    LigneTotal(tot, "Nombre de paiements", c.NbPaiements.ToString());
                    LigneTotal(tot, "Total espèces", Montant(c.TotalEspeces, devise));
                    LigneTotal(tot, "Total Mobile Money", Montant(c.TotalMobileMoney, devise));
                    LigneTotal(tot, "TOTAL GÉNÉRAL", Montant(c.Total, devise), principal: true);
                });

                col.Item().PaddingTop(16).Row(row =>
                {
                    row.RelativeItem().Height(60).Border(1).BorderColor(Bordure).Padding(6)
                        .Text("Signature du caissier").FontSize(8).FontColor(Grise);
                    row.ConstantItem(20);
                    row.RelativeItem().Height(60).Border(1).BorderColor(Bordure).Padding(6)
                        .Text("Visa de l'administrateur").FontSize(8).FontColor(Grise);
                });
            });

            page.Footer().Element(x => PiedDePage(x));
        });
    }
}
