using System.Globalization;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TravelApp.Core.Modeles;

namespace TravelApp.Core.Services;

// Les deux formats d'impression proposés pour les billets et les reçus de colis.
public enum FormatDocument
{
    // Rouleau de ticket thermique de 80 mm de large.
    Thermique80,

    // Feuille A5, pratique pour classer ou envoyer par e-mail.
    A5,
}

// Fabrique les documents imprimables (billet, facture, reçu, colis) au format PDF.
// La génération est faite directement en PDF : aucune fenêtre, aucun navigateur
// et aucune imprimante ne sont nécessaires. L'application enregistre ensuite le
// fichier et l'ouvre avec la visionneuse PDF de Windows.
public static class DocumentsPdf
{
    private const string Indigo = "#4F46E5";
    private const string IndigoFonce = "#312E81";
    private const string IndigoClair = "#EEF2FF";
    private const string Texte = "#111827";
    private const string Gris = "#6B7280";
    private const string GrisClair = "#E5E7EB";

    static DocumentsPdf()
    {
        // Licence gratuite (community) : obligatoire pour QuestPDF.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    // ================= BILLET DE VOYAGE (nouvelle billetterie) =================

    public static byte[] BilletVoyage(Billet billet, string nomAgence, FormatDocument format)
    {
        var thermique = format == FormatDocument.Thermique80;
        var qr = QrPng(billet.ContenuQr);

        return ComposerTicket(nomAgence, format, zone =>
        {
            zone.Column(colonne =>
            {
                // ----- En-tête -----
                colonne.Item().AlignCenter()
                    .Text(NomAffiche(nomAgence)).FontSize(thermique ? 9 : 12)
                    .Bold().FontColor(IndigoFonce);

                colonne.Item().PaddingTop(2).AlignCenter()
                    .Text("BILLET DE VOYAGE")
                    .FontSize(thermique ? 8 : 10)
                    .LetterSpacing(0.12f)
                    .FontColor(Gris);

                colonne.Item().PaddingTop(6).Height(2).Background(Indigo);

                // ----- Trajet -----
                colonne.Item().PaddingTop(10).AlignCenter()
                    .Text(billet.Trajet)
                    .FontSize(thermique ? 14 : 20)
                    .Bold().FontColor(Texte);

                colonne.Item().PaddingTop(2).AlignCenter()
                    .Text(billet.Voyage.DateDepart.ToString(
                        "dddd dd/MM/yyyy", CultureInfo.GetCultureInfo("fr-FR")))
                    .FontSize(thermique ? 8 : 10)
                    .FontColor(Gris);

                // ----- QR Code -----
                colonne.Item().PaddingTop(10).AlignCenter()
                    .Width(thermique ? 34 : 42, Unit.Millimetre)
                    .Image(qr);

                colonne.Item().PaddingTop(4).AlignCenter()
                    .Text(billet.Numero)
                    .FontSize(thermique ? 10 : 11).Bold().FontColor(IndigoFonce);

                colonne.Item().AlignCenter()
                    .Text("Code : " + billet.CodeValidation)
                    .FontSize(thermique ? 7 : 8).FontColor(Gris);

                colonne.Item().PaddingTop(8).Height(1).Background(GrisClair);

                // ----- Informations -----
                colonne.Item().PaddingTop(6).Element(zoneInfos =>
                    InfosCompactes(zoneInfos,
                        ("Passager", billet.PassagerNomComplet),
                        ("Téléphone", billet.Telephone ?? "—"),
                        ("Pièce d'identité", billet.NumeroPiece ?? "—"),
                        ("Départ", billet.Voyage.VilleDepart.Nom + " — " +
                                   billet.Voyage.DateDepart.ToString("HH:mm")),
                        ("Arrivée", billet.Voyage.VilleArrivee.Nom + " — " +
                                    billet.Voyage.DateArrivee.ToString("HH:mm")),
                        ("Bus", billet.Bus),
                        ("Place", billet.NumeroPlace.ToString(CultureInfo.InvariantCulture)),
                        ("Paiement", billet.ModePaiement)));

                // ----- Prix -----
                colonne.Item().PaddingTop(8)
                    .Border(2).BorderColor(Indigo).Padding(thermique ? 6 : 9)
                    .Row(ligne =>
                    {
                        ligne.RelativeItem()
                            .Text("PRIX PAYÉ").FontSize(thermique ? 7 : 9)
                            .FontColor(Gris);
                        ligne.RelativeItem().AlignRight()
                            .Text(Argent(billet.Prix))
                            .FontSize(thermique ? 12 : 15).Bold().FontColor(IndigoFonce);
                    });

                // ----- Pied -----
                colonne.Item().PaddingTop(8).Height(1).Background(GrisClair);

                colonne.Item().PaddingTop(5).AlignCenter()
                    .Text("Présentez ce billet (ou son QR Code) à l'embarquement.")
                    .FontSize(thermique ? 7 : 8).FontColor(Gris);

                colonne.Item().PaddingTop(2).AlignCenter()
                    .Text("Émis le " + billet.DateEmission.ToString(
                        "dd/MM/yyyy à HH:mm", CultureInfo.InvariantCulture))
                    .FontSize(thermique ? 6 : 7).FontColor(Gris);

                colonne.Item().PaddingTop(2).AlignCenter()
                    .Text("Voyage Pro — " + billet.Statut)
                    .FontSize(thermique ? 6 : 7).FontColor(Gris);
            });
        });
    }

    // ================= REÇU DE COLIS =================

    public static byte[] RecuColis(Colis colis, string nomAgence, FormatDocument format)
    {
        var thermique = format == FormatDocument.Thermique80;
        var qr = QrPng(colis.ContenuQr);

        return ComposerTicket(nomAgence, format, zone =>
        {
            zone.Column(colonne =>
            {
                colonne.Item().AlignCenter()
                    .Text(NomAffiche(nomAgence)).FontSize(thermique ? 9 : 12)
                    .Bold().FontColor(IndigoFonce);

                colonne.Item().PaddingTop(2).AlignCenter()
                    .Text("REÇU DE COLIS")
                    .FontSize(thermique ? 8 : 10)
                    .LetterSpacing(0.12f)
                    .FontColor(Gris);

                colonne.Item().PaddingTop(6).Height(2).Background(Indigo);

                colonne.Item().PaddingTop(8).AlignCenter()
                    .Text(colis.Trajet)
                    .FontSize(thermique ? 13 : 18)
                    .Bold().FontColor(Texte);

                colonne.Item().PaddingTop(4).AlignCenter()
                    .Width(thermique ? 32 : 38, Unit.Millimetre)
                    .Image(qr);

                colonne.Item().PaddingTop(3).AlignCenter()
                    .Text(colis.NumeroSuivi)
                    .FontSize(thermique ? 10 : 12).Bold().FontColor(IndigoFonce);

                colonne.Item().PaddingTop(8).Height(1).Background(GrisClair);

                colonne.Item().PaddingTop(6).Text("EXPÉDITEUR")
                    .FontSize(thermique ? 7 : 8).Bold().FontColor(Indigo);
                colonne.Item().PaddingTop(2).Element(zoneInfos =>
                    InfosCompactes(zoneInfos,
                        ("Nom", colis.ExpediteurNomComplet),
                        ("Téléphone", colis.TelephoneExpediteur)));

                colonne.Item().PaddingTop(7).Text("DESTINATAIRE")
                    .FontSize(thermique ? 7 : 8).Bold().FontColor(Indigo);
                colonne.Item().PaddingTop(2).Element(zoneInfos =>
                    InfosCompactes(zoneInfos,
                        ("Nom", colis.DestinataireNomComplet),
                        ("Téléphone", colis.TelephoneDestinataire)));

                colonne.Item().PaddingTop(7).Element(zoneInfos =>
                    InfosCompactes(zoneInfos,
                        ("Description", colis.Description),
                        ("Catégorie", colis.Categorie),
                        ("Poids", colis.PoidsKg.ToString("0.##", CultureInfo.InvariantCulture) + " kg"),
                        ("Bus", colis.Bus),
                        ("Statut", colis.Statut),
                        ("Enregistré le", colis.DateEnregistrement.ToString(
                            "dd/MM/yyyy à HH:mm", CultureInfo.InvariantCulture))));

                colonne.Item().PaddingTop(8)
                    .Border(2).BorderColor(Indigo).Padding(thermique ? 6 : 9)
                    .Row(ligne =>
                    {
                        ligne.RelativeItem()
                            .Text("TARIF PAYÉ").FontSize(thermique ? 7 : 9)
                            .FontColor(Gris);
                        ligne.RelativeItem().AlignRight()
                            .Text(Argent(colis.Tarif))
                            .FontSize(thermique ? 12 : 15).Bold().FontColor(IndigoFonce);
                    });

                colonne.Item().PaddingTop(4).AlignCenter()
                    .Text("Mode de paiement : " + colis.ModePaiement)
                    .FontSize(thermique ? 7 : 8).FontColor(Gris);

                if (colis.Statut == Constantes.ColisRecupere)
                {
                    colonne.Item().PaddingTop(4).AlignCenter()
                        .Text("Remis à " + (colis.Receptionnaire ?? colis.DestinataireNomComplet) +
                              " le " + colis.DateRemise?.ToString(
                                  "dd/MM/yyyy à HH:mm", CultureInfo.InvariantCulture))
                        .FontSize(thermique ? 7 : 8).FontColor(Gris);
                }

                colonne.Item().PaddingTop(8).Height(1).Background(GrisClair);

                colonne.Item().PaddingTop(5).AlignCenter()
                    .Text("Conservez ce reçu : il est exigé à la remise du colis.")
                    .FontSize(thermique ? 7 : 8).FontColor(Gris);

                colonne.Item().PaddingTop(2).AlignCenter()
                    .Text("Voyage Pro")
                    .FontSize(thermique ? 6 : 7).FontColor(Gris);
            });
        });
    }

    // ================= ANCIENS DOCUMENTS (réservations, finances) =================

    public static byte[] Billet(Reservation reservation, string nomAgence)
    {
        return Composer(nomAgence, conteneur =>
        {
            conteneur.Column(colonne =>
            {
                colonne.Item().Text("Billet de voyage").FontSize(22).Bold().FontColor(IndigoFonce);
                colonne.Item().PaddingTop(3)
                    .Text("Réservation " + reservation.Reference).FontColor(Gris);

                colonne.Item().PaddingTop(18).Text(
                        reservation.Voyage.VilleDepart.Nom + " → " +
                        reservation.Voyage.VilleArrivee.Nom)
                    .FontSize(16).Bold();

                colonne.Item().PaddingTop(12).Element(zone => Infos(zone,
                    ("Date de départ", reservation.Voyage.DateDepart.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)),
                    ("Date d'arrivée prévue", reservation.Voyage.DateArrivee.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)),
                    ("Voyage", reservation.Voyage.Reference),
                    ("Client", reservation.Client.NomComplet + " — " + reservation.Client.Telephone),
                    ("Statut", reservation.Statut)));

                colonne.Item().PaddingTop(20).Text("Passagers").FontSize(12).Bold().FontColor(IndigoFonce);
                colonne.Item().PaddingTop(6).Element(zone => Tableau(zone,
                    new[] { "Place", "Nom", "Téléphone" },
                    reservation.Passagers
                        .OrderBy(p => p.NumeroPlace)
                        .Select(p => new[]
                        {
                            p.NumeroPlace.ToString(CultureInfo.InvariantCulture),
                            (p.Nom + " " + p.Prenom).Trim(),
                            p.Telephone ?? "—",
                        })));

                colonne.Item().PaddingTop(20).Element(zone => Infos(zone,
                    ("Montant total", Argent(reservation.MontantTotal)),
                    ("Déjà payé", Argent(reservation.MontantPaye)),
                    ("Reste à payer", Argent(reservation.Solde))));

                colonne.Item().PaddingTop(24)
                    .Text("Présentez ce billet au moment du départ.").Italic().FontColor(Gris);
            });
        });
    }

    public static byte[] Facture(Facture facture, string nomAgence)
    {
        var reservation = facture.Reservation;

        return Composer(nomAgence, conteneur =>
        {
            conteneur.Column(colonne =>
            {
                colonne.Item().Text("Facture").FontSize(22).Bold().FontColor(IndigoFonce);
                colonne.Item().PaddingTop(3).Text(
                        "N° " + facture.Numero + " — émise le " +
                        facture.DateEmission.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture))
                    .FontColor(Gris);

                colonne.Item().PaddingTop(14).Element(zone => Infos(zone,
                    ("Client", reservation.Client.NomComplet),
                    ("Téléphone", reservation.Client.Telephone),
                    ("Réservation", reservation.Reference),
                    ("Trajet", reservation.Voyage.VilleDepart.Nom + " → " + reservation.Voyage.VilleArrivee.Nom),
                    ("Date du voyage", reservation.Voyage.DateDepart.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)),
                    ("Passagers", reservation.Passagers.Count.ToString(CultureInfo.InvariantCulture))));

                colonne.Item().PaddingTop(20).Text("Détail").FontSize(12).Bold().FontColor(IndigoFonce);
                colonne.Item().PaddingTop(6).Element(zone =>
                {
                    zone.Table(table =>
                    {
                        table.ColumnsDefinition(colonnes =>
                        {
                            colonnes.RelativeColumn(4);
                            colonnes.RelativeColumn(2);
                        });

                        table.Cell().Background(IndigoClair).Padding(6)
                            .Text("Désignation").Bold().FontColor(IndigoFonce).FontSize(9);
                        table.Cell().Background(IndigoClair).Padding(6).AlignRight()
                            .Text("Montant").Bold().FontColor(IndigoFonce).FontSize(9);

                        table.Cell().BorderBottom(1).BorderColor(GrisClair).Padding(6).Text(
                            "Transport " + reservation.Voyage.VilleDepart.Nom + " → " +
                            reservation.Voyage.VilleArrivee.Nom + " (" +
                            reservation.Passagers.Count.ToString(CultureInfo.InvariantCulture) + " place(s))");
                        table.Cell().BorderBottom(1).BorderColor(GrisClair).Padding(6).AlignRight()
                            .Text(Argent(reservation.MontantTotal));
                    });
                });

                colonne.Item().PaddingTop(20).Element(zone => Infos(zone,
                    ("Total", Argent(reservation.MontantTotal)),
                    ("Déjà payé", Argent(reservation.MontantPaye)),
                    ("Solde", Argent(reservation.Solde)),
                    ("Statut", facture.Statut)));
            });
        });
    }

    public static byte[] Recu(Recu recu, string nomAgence)
    {
        var paiement = recu.Paiement;
        var reservation = paiement.Reservation;
        var estRemboursement = paiement.Type == Constantes.Remboursement;

        return Composer(nomAgence, conteneur =>
        {
            conteneur.Column(colonne =>
            {
                colonne.Item().Text(estRemboursement ? "Reçu de remboursement" : "Reçu de paiement")
                    .FontSize(22).Bold().FontColor(IndigoFonce);
                colonne.Item().PaddingTop(3).Text(
                        "N° " + recu.Numero + " — " +
                        recu.DateEmission.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture))
                    .FontColor(Gris);

                colonne.Item().PaddingTop(14).Element(zone => Infos(zone,
                    ("Reçu de", reservation.Client.NomComplet),
                    ("Réservation", reservation.Reference),
                    ("Trajet", reservation.Voyage.VilleDepart.Nom + " → " + reservation.Voyage.VilleArrivee.Nom),
                    ("Mode", paiement.ModePaiement),
                    ("Référence", string.IsNullOrWhiteSpace(paiement.Reference) ? "—" : paiement.Reference)));

                colonne.Item().PaddingTop(18).Border(2).BorderColor(Indigo).Padding(12)
                    .Text((estRemboursement ? "Montant remboursé : " : "Montant reçu : ") + Argent(recu.Montant))
                    .FontSize(16).Bold().FontColor(IndigoFonce);

                colonne.Item().PaddingTop(18).Element(zone => Infos(zone,
                    ("Total de la réservation", Argent(reservation.MontantTotal)),
                    ("Déjà payé", Argent(reservation.MontantPaye)),
                    ("Reste à payer", Argent(reservation.Solde))));
            });
        });
    }

    public static byte[] Notifications(IReadOnlyList<Notification> notifications, string nomAgence)
    {
        return Composer(nomAgence, conteneur =>
        {
            conteneur.Column(colonne =>
            {
                colonne.Item().Text("Notifications").FontSize(22).Bold().FontColor(IndigoFonce);
                colonne.Item().PaddingTop(3).Text(
                        notifications.Count.ToString(CultureInfo.InvariantCulture) +
                        " notification(s) — liste complète")
                    .FontColor(Gris);

                colonne.Item().PaddingTop(16).Element(zone => Tableau(zone,
                    new[] { "Date", "Module", "Notification", "Auteur" },
                    notifications.Select(n => new[]
                    {
                        n.DateCreation.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                        n.Module,
                        n.Message,
                        n.Auteur?.NomComplet ?? "—",
                    })));
            });
        });
    }

    // ================= RAPPORT JOURNALIER =================

    public static byte[] RapportJournalier(RapportJournalier rapport, string nomAgence)
    {
        var culture = CultureInfo.GetCultureInfo("fr-FR");

        return Composer(nomAgence, conteneur =>
        {
            conteneur.Column(colonne =>
            {
                colonne.Item().Text("Rapport journalier")
                    .FontSize(22).Bold().FontColor(IndigoFonce);

                colonne.Item().PaddingTop(3)
                    .Text("Journée du " + rapport.Jour.ToString("dddd dd MMMM yyyy", culture))
                    .FontColor(Gris);

                // ----- Les trois totaux -----
                colonne.Item().PaddingTop(16).Row(ligne =>
                {
                    ligne.RelativeItem().Element(zone =>
                        CarteTotal(zone, "Recettes", Argent(rapport.Recettes), "#047857"));

                    ligne.ConstantItem(12);

                    ligne.RelativeItem().Element(zone =>
                        CarteTotal(zone, "Dépenses", Argent(rapport.Depenses), "#B91C1C"));

                    ligne.ConstantItem(12);

                    ligne.RelativeItem().Element(zone =>
                        CarteTotal(zone, "Solde", Argent(rapport.Solde), IndigoFonce));
                });

                // ----- Billets -----
                colonne.Item().PaddingTop(18)
                    .Text($"Billets émis ({rapport.Billets.Count})")
                    .FontSize(12).Bold().FontColor(IndigoFonce);

                if (rapport.Billets.Count == 0)
                {
                    colonne.Item().PaddingTop(4).Text("Aucun billet ce jour.").FontColor(Gris);
                }
                else
                {
                    colonne.Item().PaddingTop(6).Element(zone => Tableau(zone,
                        new[] { "Heure", "Numéro", "Passager", "Trajet", "Place", "Prix" },
                        rapport.Billets.Select(b => new[]
                        {
                            b.DateEmission.ToString("HH:mm", CultureInfo.InvariantCulture),
                            b.Numero,
                            b.PassagerNomComplet,
                            b.Trajet,
                            b.NumeroPlace.ToString(CultureInfo.InvariantCulture),
                            Argent(b.Statut == Constantes.BilletAnnule ? 0 : b.Prix),
                        })));
                }

                // ----- Colis -----
                colonne.Item().PaddingTop(18)
                    .Text($"Colis enregistrés ({rapport.Colis.Count})")
                    .FontSize(12).Bold().FontColor(IndigoFonce);

                if (rapport.Colis.Count == 0)
                {
                    colonne.Item().PaddingTop(4).Text("Aucun colis ce jour.").FontColor(Gris);
                }
                else
                {
                    colonne.Item().PaddingTop(6).Element(zone => Tableau(zone,
                        new[] { "Heure", "Suivi", "Expéditeur → Destinataire", "Trajet", "Poids", "Tarif" },
                        rapport.Colis.Select(c => new[]
                        {
                            c.DateEnregistrement.ToString("HH:mm", CultureInfo.InvariantCulture),
                            c.NumeroSuivi,
                            c.ExpediteurNomComplet + " → " + c.DestinataireNomComplet,
                            c.Trajet,
                            c.PoidsKg.ToString("0.##", CultureInfo.InvariantCulture) + " kg",
                            Argent(c.Tarif),
                        })));
                }

                // ----- Autres paiements -----
                colonne.Item().PaddingTop(18)
                    .Text($"Paiements et remboursements ({rapport.Paiements.Count})")
                    .FontSize(12).Bold().FontColor(IndigoFonce);

                if (rapport.Paiements.Count == 0)
                {
                    colonne.Item().PaddingTop(4).Text("Aucun paiement ce jour.").FontColor(Gris);
                }
                else
                {
                    colonne.Item().PaddingTop(6).Element(zone => Tableau(zone,
                        new[] { "Heure", "Opération", "Réservation", "Client", "Mode", "Montant" },
                        rapport.Paiements.Select(p => new[]
                        {
                            p.DatePaiement.ToString("HH:mm", CultureInfo.InvariantCulture),
                            p.Type,
                            p.Reservation?.Reference ?? "—",
                            p.Reservation?.Client?.NomComplet ?? "—",
                            p.ModePaiement,
                            Argent(p.Type == Constantes.Remboursement ? -p.Montant : p.Montant),
                        })));
                }

                // ----- Dépenses -----
                colonne.Item().PaddingTop(18)
                    .Text($"Dépenses ({rapport.DepensesListe.Count})")
                    .FontSize(12).Bold().FontColor(IndigoFonce);

                if (rapport.DepensesListe.Count == 0)
                {
                    colonne.Item().PaddingTop(4).Text("Aucune dépense ce jour.").FontColor(Gris);
                }
                else
                {
                    colonne.Item().PaddingTop(6).Element(zone => Tableau(zone,
                        new[] { "Heure", "Libellé", "Catégorie", "Montant" },
                        rapport.DepensesListe.Select(d => new[]
                        {
                            d.DateDepense.ToString("HH:mm", CultureInfo.InvariantCulture),
                            d.Libelle,
                            d.Categorie,
                            Argent(d.Montant),
                        })));
                }

                colonne.Item().PaddingTop(20)
                    .Text($"Nouvelles réservations : {rapport.NombreReservations}")
                    .FontSize(10).FontColor(Gris);
            });
        });
    }

    // Une case colorée avec un libellé et un montant.
    private static void CarteTotal(IContainer zone, string libelle, string valeur, string couleur)
    {
        zone.Border(1).BorderColor(GrisClair).Padding(10).Column(colonne =>
        {
            colonne.Item().Text(libelle).FontSize(9).FontColor(Gris);
            colonne.Item().PaddingTop(3).Text(valeur).FontSize(15).Bold().FontColor(couleur);
        });
    }

    // ================= COMMUN =================

    private static byte[] Composer(string nomAgence, Action<IContainer> contenu)
    {
        var document = Document.Create(conteneur =>
        {
            conteneur.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.8f, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(10).FontColor(Texte));

                page.Header().Element(zone => EnTete(zone, nomAgence));
                page.Content().PaddingVertical(16).Element(zone => contenu(zone));
                page.Footer().Element(PiedDePage);
            });
        });

        return document.GeneratePdf();
    }

    // Billet 80 mm (hauteur libre) ou feuille A5.
    private static byte[] ComposerTicket(
        string nomAgence,
        FormatDocument format,
        Action<IContainer> contenu)
    {
        var document = Document.Create(conteneur =>
        {
            conteneur.Page(page =>
            {
                if (format == FormatDocument.Thermique80)
                {
                    page.ContinuousSize(80, Unit.Millimetre);
                    page.Margin(4, Unit.Millimetre);
                    page.DefaultTextStyle(style => style.FontSize(8).FontColor(Texte));
                }
                else
                {
                    page.Size(PageSizes.A5);
                    page.Margin(10, Unit.Millimetre);
                    page.DefaultTextStyle(style => style.FontSize(10).FontColor(Texte));
                }

                page.Content().Element(zone => contenu(zone));

                if (format == FormatDocument.A5)
                {
                    page.Footer().AlignCenter()
                        .Text(NomAffiche(nomAgence) + " — document généré le " +
                              DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture))
                        .FontSize(7).FontColor(Gris);
                }
            });
        });

        return document.GeneratePdf();
    }

    // QR Code en PNG, encodé avec le contenu du billet ou du colis.
    private static byte[] QrPng(string contenu)
    {
        using var generateur = new QRCodeGenerator();
        using var donnees = generateur.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.M);
        var code = new PngByteQRCode(donnees);
        return code.GetGraphic(12);
    }

    private static string NomAffiche(string nomAgence)
    {
        return string.IsNullOrWhiteSpace(nomAgence) ? "Voyage Pro" : nomAgence;
    }

    private static void EnTete(IContainer zone, string nomAgence)
    {
        zone.Column(colonne =>
        {
            colonne.Item().Row(ligne =>
            {
                ligne.RelativeItem()
                    .Text(NomAffiche(nomAgence))
                    .FontSize(18).Bold().FontColor(IndigoFonce);
                ligne.ConstantItem(210).AlignRight()
                    .Text("Agence de voyage — gestion des réservations")
                    .FontSize(8).FontColor(Gris);
            });

            colonne.Item().PaddingTop(6).Height(2).Background(Indigo);
        });
    }

    private static void PiedDePage(IContainer zone)
    {
        zone.Column(colonne =>
        {
            colonne.Item().Height(1).Background(GrisClair);

            colonne.Item().PaddingTop(6).Row(ligne =>
            {
                ligne.RelativeItem()
                    .Text("Document généré par Voyage Pro — " +
                          DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture))
                    .FontSize(8).FontColor(Gris);

                ligne.ConstantItem(90).AlignRight().Text(texte =>
                {
                    texte.Span("Page ").FontSize(8).FontColor(Gris);
                    texte.CurrentPageNumber().FontSize(8).FontColor(Gris);
                    texte.Span(" / ").FontSize(8).FontColor(Gris);
                    texte.TotalPages().FontSize(8).FontColor(Gris);
                });
            });
        });
    }

    // Deux colonnes « libellé / valeur » compactes, pour les tickets.
    private static void InfosCompactes(IContainer zone, params (string Libelle, string Valeur)[] lignes)
    {
        zone.Table(table =>
        {
            table.ColumnsDefinition(colonnes =>
            {
                colonnes.RelativeColumn(2);
                colonnes.RelativeColumn(3);
            });

            foreach (var (libelle, valeur) in lignes)
            {
                table.Cell().PaddingVertical(2).PaddingRight(4)
                    .Text(libelle).FontSize(7).FontColor(Gris);
                table.Cell().PaddingVertical(2)
                    .Text(string.IsNullOrWhiteSpace(valeur) ? "—" : valeur)
                    .FontSize(8).SemiBold();
            }
        });
    }

    // Deux colonnes « libellé / valeur » avec une ligne de séparation.
    private static void Infos(IContainer zone, params (string Libelle, string Valeur)[] lignes)
    {
        zone.Table(table =>
        {
            table.ColumnsDefinition(colonnes =>
            {
                colonnes.RelativeColumn(2);
                colonnes.RelativeColumn(3);
            });

            foreach (var (libelle, valeur) in lignes)
            {
                table.Cell().BorderBottom(1).BorderColor(GrisClair).PaddingVertical(5).PaddingRight(8)
                    .Text(libelle).FontColor(Gris);
                table.Cell().BorderBottom(1).BorderColor(GrisClair).PaddingVertical(5)
                    .Text(string.IsNullOrWhiteSpace(valeur) ? "—" : valeur).SemiBold();
            }
        });
    }

    // Un tableau simple : entêtes colorés, lignes alternées.
    private static void Tableau(IContainer zone, string[] entetes, IEnumerable<string[]> lignes)
    {
        zone.Table(table =>
        {
            table.ColumnsDefinition(colonnes =>
            {
                for (var i = 0; i < entetes.Length; i++)
                {
                    colonnes.RelativeColumn();
                }
            });

            foreach (var entete in entetes)
            {
                table.Cell().Background(IndigoClair).Padding(6)
                    .Text(entete).Bold().FontColor(IndigoFonce).FontSize(9);
            }

            var alternee = false;
            foreach (var ligne in lignes)
            {
                foreach (var cellule in ligne)
                {
                    table.Cell()
                        .Background(alternee ? "#FAFBFE" : "#FFFFFF")
                        .BorderBottom(1).BorderColor(GrisClair)
                        .Padding(6)
                        .Text(string.IsNullOrWhiteSpace(cellule) ? "—" : cellule);
                }

                alternee = !alternee;
            }
        });
    }

    private static string Argent(decimal montant)
    {
        return montant.ToString("N0", CultureInfo.GetCultureInfo("fr-FR")) + " FCFA";
    }
}
