// Propriétaire : Membre 2
// Mise en page QuestPDF de la LISTE DES PASSAGERS (manifeste) d'un voyage,
// remise au chauffeur. Le voyage doit être chargé avec : Trajet -> villes,
// Bus, Chauffeur -> Personnel.

using AgenceBus.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using static AgenceBus.Core.Pdf.MiseEnPagePdf;

namespace AgenceBus.Core.Pdf;

/// <summary>Une ligne du manifeste (un siège occupé).</summary>
public record LigneManifeste(int Siege, string Nom, string Telephone, string Reference, bool Paye);

public class ManifesteTemplate : IDocument
{
    private readonly Voyage _voyage;
    private readonly IReadOnlyList<LigneManifeste> _lignes;
    private readonly ParametreAgence _agence;
    private readonly DateTime _editeLe;

    public ManifesteTemplate(Voyage voyage, IReadOnlyList<LigneManifeste> lignes, ParametreAgence agence, DateTime editeLe)
    {
        _voyage = voyage;
        _lignes = lignes;
        _agence = agence;
        _editeLe = editeLe;
    }

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Liste des passagers - {_voyage.Trajet.Libelle} {Date(_voyage.DateHeureDepart)}",
        Author = _agence.NomAgence
    };

    public void Compose(IDocumentContainer container)
    {
        Voyage v = _voyage;
        int payes = _lignes.Count(l => l.Paye);

        container.Page(page =>
        {
            Page(page);

            page.Header().Element(c => EnTete(c, _agence, "PASSAGERS",
                ("Voyage n°", v.Id.ToString()),
                ("Édité le", DateHeure(_editeLe))));

            page.Content().Column(col =>
            {
                col.Spacing(10);

                col.Item().Row(row =>
                {
                    row.RelativeItem().Element(c => Bloc(c, "Voyage",
                        ("Trajet", v.Trajet.Libelle),
                        ("Départ", DateHeure(v.DateHeureDepart)),
                        ("Arrivée prévue", DateHeure(v.DateHeureArriveePrevue)),
                        ("Statut", Statut(v.Statut))));
                    row.ConstantItem(10);
                    row.RelativeItem().Element(c => Bloc(c, "Bus et chauffeur",
                        ("Bus", $"{v.Bus.Immatriculation} ({TypeBus(v.Bus.Type)}, {v.Bus.Capacite} places)"),
                        ("Chauffeur", v.Chauffeur.Personnel.NomComplet),
                        ("Téléphone", v.Chauffeur.Personnel.Telephone),
                        ("Permis", v.Chauffeur.NumeroPermis)));
                });

                col.Item().Table(t =>
                {
                    t.ColumnsDefinition(cd =>
                    {
                        cd.ConstantColumn(45);
                        cd.RelativeColumn(4);
                        cd.RelativeColumn(2);
                        cd.RelativeColumn(2);
                        cd.ConstantColumn(80);
                    });
                    t.Header(h =>
                    {
                        h.Cell().Element(CelluleEntete).Text("Siège");
                        h.Cell().Element(CelluleEntete).Text("Nom");
                        h.Cell().Element(CelluleEntete).Text("Téléphone");
                        h.Cell().Element(CelluleEntete).Text("Réservation");
                        h.Cell().Element(CelluleEntete).Text("Paiement");
                    });
                    foreach (LigneManifeste l in _lignes.OrderBy(x => x.Siege))
                    {
                        t.Cell().Element(Cellule).Text(l.Siege.ToString()).Bold();
                        t.Cell().Element(Cellule).Text(l.Nom);
                        t.Cell().Element(Cellule).Text(l.Telephone);
                        t.Cell().Element(Cellule).Text(l.Reference);
                        t.Cell().Element(Cellule).Text(l.Paye ? "Payé" : "En attente")
                            .FontColor(l.Paye ? "#15803D" : "#C2410C").SemiBold();
                    }
                });

                if (_lignes.Count == 0)
                    col.Item().AlignCenter().Text("Aucun passager pour ce voyage.").Italic().FontColor(Grise);

                col.Item().AlignRight().Text(t =>
                {
                    t.Span("Total : ").FontColor(Grise);
                    t.Span($"{_lignes.Count} passager(s) sur {v.Bus.Capacite} places").Bold();
                    t.Span($" - {payes} payé(s), {_lignes.Count - payes} en attente").FontColor(Grise);
                });

                col.Item().PaddingTop(16).Row(row =>
                {
                    row.RelativeItem();
                    row.ConstantItem(220).Height(60).Border(1).BorderColor(Bordure).Padding(6)
                        .Text("Signature du chauffeur").FontSize(8).FontColor(Grise);
                });
            });

            page.Footer().Element(c => PiedDePage(c));
        });
    }
}
