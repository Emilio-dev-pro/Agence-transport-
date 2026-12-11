// Propriétaire : Membre 2
// Mise en page QuestPDF du REÇU (README, section 9), émis au paiement, au
// format TICKET (rouleau de caisse 80 mm). Le reçu doit être chargé avec :
// Utilisateur -> Personnel, Paiement -> Facture, Paiement -> Reservation
// (Client, Passagers, Voyage -> Trajet -> villes, Voyage -> Bus).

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

        container.Page(page =>
        {
            PageTicket(page);

            page.Content().Column(col =>
            {
                EnTeteTicket(col, _agence, "REÇU DE PAIEMENT",
                    ("N°", _recu.Numero),
                    ("Le", DateHeure(_recu.DateEmission)),
                    ("Réservation", r.Reference),
                    ("Facture", p.Facture.Numero));

                SectionTicket(col, "Client");
                LigneTicket(col, "Nom", r.Client.NomComplet);
                LigneTicket(col, "Téléphone", r.Client.Telephone);

                SectionTicket(col, "Voyage");
                LigneTicket(col, "Trajet", $"{v.Trajet.VilleDepart.Nom} - {v.Trajet.VilleArrivee.Nom}");
                LigneTicket(col, "Départ", DateHeure(v.DateHeureDepart));
                LigneTicket(col, "Classe", TypeBus(v.Bus.Type));
                Pointilles(col);

                SectionTicket(col, "Passagers");
                foreach (Passager pa in r.Passagers.OrderBy(x => x.NumeroSiege))
                    LigneTicket(col, pa.NomComplet, $"Siège {pa.NumeroSiege}");
                Pointilles(col);

                LigneTicket(col, "Mode de paiement", Mode(p.Mode));
                if (p.Mode == ModePaiement.MobileMoney)
                    LigneTicket(col, "Réf. transaction", p.ReferenceTransaction);
                LigneTicket(col, "Total de la facture", Montant(p.Facture.MontantTTC, devise));
                LigneTicket(col, "MONTANT REÇU", Montant(p.Montant, devise), fort: true);
                LigneTicket(col, "Reste à payer", Montant(0, devise));

                StatutTicket(col, "PAYÉ", null);

                LigneTicket(col, "Encaissé par", _recu.Utilisateur.Personnel.NomComplet);
                col.Item().PaddingTop(4).Height(36).Border(0.6f).BorderColor(Colors.Black).Padding(3)
                    .Text("Signature et cachet").FontSize(6.5f);

                PiedTicket(col,
                    "Présentez ce reçu et votre pièce d'identité à l'embarquement.",
                    "Merci de votre confiance et bon voyage !");
            });
        });
    }
}
