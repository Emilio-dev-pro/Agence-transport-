using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.App.ViewModels.Reservation;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Services;
using ReservationModele = AgenceBus.Core.Models.Reservation;

namespace AgenceBus.App.ViewModels.Paiement
{
    /// <summary>
    /// Caissier paiement : retrouve la réservation (référence, facture, nom,
    /// téléphone), voit le montant dû, encaisse en espèces (monnaie à rendre
    /// calculée) ou par Mobile Money (référence obligatoire) ; le reçu PDF s'ouvre.
    /// </summary>
    public class EncaissementViewModel : EcranViewModel
    {
        private string _recherche;
        private Choix<StatutReservation?>? _statut;
        private ReservationListItemDto? _selection;
        private ModePaiement _mode = ModePaiement.Especes;
        private string _referenceTransaction = string.Empty;
        private string _montantRemis = string.Empty;
        private string _detail = string.Empty;
        private string _messageStatut = string.Empty;
        private bool _pret;

        public EncaissementViewModel(string? recherche = null)
        {
            _recherche = recherche ?? string.Empty;
            Statuts = Choix<StatutReservation?>.DeEnum("Tous les états");
            _statut = Statuts.First(s => s.Valeur == StatutReservation.EnAttentePaiement);

            ActualiserCommand = new AsyncCommand(ChargerListe);
            EncaisserCommand = new AsyncCommand(Encaisser, () => PeutEncaisser);
            RecuCommand = new AsyncCommand(ReimprimerRecu, () => ReservationSelectionnee?.RecuId != null);
            FactureCommand = new AsyncCommand(ReimprimerFacture, () => ReservationSelectionnee?.FactureId != null);
        }

        public List<Choix<StatutReservation?>> Statuts { get; }
        public ObservableCollection<ReservationListItemDto> ReservationsAEncaisser { get; } = new();
        public ObservableCollection<PassagerLigne> PassagersSelection { get; } = new();

        public string Recherche { get => _recherche; set { if (SetProperty(ref _recherche, value)) _ = Recharger(); } }
        public Choix<StatutReservation?>? Statut { get => _statut; set { if (SetProperty(ref _statut, value)) _ = Recharger(); } }
        public string MessageStatut { get => _messageStatut; private set => SetProperty(ref _messageStatut, value); }
        public string Detail { get => _detail; private set => SetProperty(ref _detail, value); }

        public ReservationListItemDto? ReservationSelectionnee
        {
            get => _selection;
            set
            {
                if (EnRemplacement)
                    return;
                int? ancien = _selection?.Id;
                if (!SetProperty(ref _selection, value))
                    return;
                if (value?.Id != ancien)
                {
                    ReferenceTransaction = string.Empty;
                    MontantRemis = string.Empty;
                    _ = ChargerDetail();
                }
                NotifierPaiement();
            }
        }

        public bool ASelection => ReservationSelectionnee != null;
        public bool EstAPayer => ReservationSelectionnee?.Statut == StatutReservation.EnAttentePaiement;
        public decimal MontantDu => ReservationSelectionnee?.MontantTotal ?? 0;

        // ----- Mode de paiement -----
        public bool EnEspeces
        {
            get => _mode == ModePaiement.Especes;
            set { if (value) ChangerMode(ModePaiement.Especes); }
        }

        public bool EnMobileMoney
        {
            get => _mode == ModePaiement.MobileMoney;
            set { if (value) ChangerMode(ModePaiement.MobileMoney); }
        }

        public string ReferenceTransaction
        {
            get => _referenceTransaction;
            set { if (SetProperty(ref _referenceTransaction, value)) NotifierPaiement(); }
        }

        /// <summary>Espèces : somme remise par le client (pour calculer la monnaie).</summary>
        public string MontantRemis
        {
            get => _montantRemis;
            set { if (SetProperty(ref _montantRemis, value)) NotifierPaiement(); }
        }

        private decimal? Remis => decimal.TryParse(MontantRemis.Replace(" ", "").Replace(" ", ""),
            NumberStyles.Number, CultureInfo.GetCultureInfo("fr-FR"), out decimal d) ? d : null;

        public string Monnaie
        {
            get
            {
                if (!EnEspeces || string.IsNullOrWhiteSpace(MontantRemis))
                    return string.Empty;
                if (Remis is not decimal r)
                    return "Montant remis invalide.";
                return r < MontantDu
                    ? $"Il manque {Libelles.Montant(MontantDu - r)} : paiement complet uniquement."
                    : $"Monnaie à rendre : {Libelles.Montant(r - MontantDu)}";
            }
        }

        public bool PeutEncaisser => EstAPayer && !Occupe
            && (EnMobileMoney ? !string.IsNullOrWhiteSpace(ReferenceTransaction)
                              : string.IsNullOrWhiteSpace(MontantRemis) || Remis >= MontantDu);

        public ICommand ActualiserCommand { get; }
        public ICommand EncaisserCommand { get; }
        public ICommand RecuCommand { get; }
        public ICommand FactureCommand { get; }

        private void ChangerMode(ModePaiement mode)
        {
            _mode = mode;
            OnPropertyChanged(nameof(EnEspeces));
            OnPropertyChanged(nameof(EnMobileMoney));
            NotifierPaiement();
        }

        private void NotifierPaiement()
        {
            OnPropertyChanged(nameof(ASelection));
            OnPropertyChanged(nameof(EstAPayer));
            OnPropertyChanged(nameof(MontantDu));
            OnPropertyChanged(nameof(Monnaie));
            OnPropertyChanged(nameof(PeutEncaisser));
            CommandManager.InvalidateRequerySuggested();
        }

        public override async Task Charger()
        {
            _pret = true;
            await ChargerListe();
            if (!string.IsNullOrEmpty(Recherche) && ReservationsAEncaisser.Count == 1)
                ReservationSelectionnee = ReservationsAEncaisser[0];
            ActiverRafraichissement();
        }

        private async Task Recharger()
        {
            if (_pret)
                await ChargerListe();
        }

        private Task<List<ReservationListItemDto>> Lire()
            => Donnees.Avec(db => new ReservationService(db).RechercherReservations(new ReservationCritere
            {
                Texte = string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim(),
                Statut = Statut?.Valeur,
                Limite = 300
            }));

        private readonly Serie _serie = new();

        private Task ChargerListe() => _serie.Lancer(() => Lecture(async () => Afficher(await Lire())));

        protected override async Task Rafraichir() => Afficher(await Lire());

        private void Afficher(List<ReservationListItemDto> liste)
        {
            int? garde = ReservationSelectionnee?.Id;
            RemplacerListe(ReservationsAEncaisser, liste);

            ReservationListItemDto? nouvelle = ReservationsAEncaisser.FirstOrDefault(r => r.Id == garde);
            _selection = nouvelle;
            OnPropertyChanged(nameof(ReservationSelectionnee));
            if (nouvelle == null)
            {
                // Réservation disparue de la liste (payée ailleurs, expirée...)
                _referenceTransaction = string.Empty;
                _montantRemis = string.Empty;
                OnPropertyChanged(nameof(ReferenceTransaction));
                OnPropertyChanged(nameof(MontantRemis));
                PassagersSelection.Clear();
                Detail = string.Empty;
            }
            NotifierPaiement();

            int aPayer = liste.Count(r => r.Statut == StatutReservation.EnAttentePaiement);
            MessageStatut = $"{liste.Count} réservation(s), dont {aPayer} à payer - mis à jour à {DateTime.Now:HH:mm:ss}";
        }

        private async Task ChargerDetail()
        {
            PassagersSelection.Clear();
            Detail = string.Empty;
            if (ReservationSelectionnee == null)
                return;
            int id = ReservationSelectionnee.Id;
            ReservationModele? r = await Donnees.Avec(db => new ReservationService(db).ObtenirReservation(id));
            if (r == null || ReservationSelectionnee?.Id != id)
                return;
            foreach (var p in r.Passagers.OrderBy(p => p.NumeroSiege))
                PassagersSelection.Add(new PassagerLigne(p.NumeroSiege, p.NomComplet, p.Telephone, p.NumeroCNI));

            string etat = r.Statut switch
            {
                StatutReservation.EnAttentePaiement => $"À payer avant le {r.DateExpiration:dd/MM/yyyy à HH:mm}",
                StatutReservation.Payee when r.Paiement != null =>
                    $"Déjà payée le {r.Paiement.DatePaiement:dd/MM/yyyy à HH:mm} ({Libelles.De(r.Paiement.Mode)})",
                _ => Libelles.De(r.Statut) + " : paiement impossible"
            };
            Detail = $"Client : {r.Client.NomComplet} - {r.Client.Telephone} - CNI {r.Client.NumeroCNI}\n"
                     + $"Voyage : {r.Voyage.Trajet.Libelle}, départ le {r.Voyage.DateHeureDepart:dd/MM/yyyy à HH:mm}, "
                     + $"bus {r.Voyage.Bus.Immatriculation} ({r.Voyage.Bus.Type})\n"
                     + $"Facture : {r.Facture?.Numero} - {etat}";
        }

        private async Task Encaisser()
        {
            ReservationListItemDto? r = ReservationSelectionnee;
            if (r == null || !PeutEncaisser)
                return;
            ModePaiement mode = _mode;
            string? reference = mode == ModePaiement.MobileMoney ? ReferenceTransaction.Trim() : null;
            string monnaie = Monnaie;

            if (!Dialogues.Confirmer($"Encaisser {Libelles.Montant(r.MontantTotal)} en {Libelles.De(mode)} pour la réservation "
                                     + $"{r.Reference} ({r.ClientNom}) ?"
                                     + (string.IsNullOrEmpty(monnaie) ? "" : "\n" + monnaie)))
                return;

            PaiementResult? resultat = null;
            bool ok = await Executer(async () =>
            {
                resultat = await Donnees.Avec(db =>
                    new PaiementService(db, new DocumentService(db)).EnregistrerPaiement(r.Id, mode, reference, Donnees.Moi, r.MontantTotal));
            });
            if (!ok || resultat == null)
                return;

            MessageSucces = $"Paiement enregistré : {r.Reference}, {Libelles.Montant(resultat.Montant)} en {Libelles.De(resultat.Mode)}. "
                            + $"Reçu {resultat.NumeroRecu}." + (string.IsNullOrEmpty(monnaie) ? "" : " " + monnaie);
            Pdf.Ouvrir(resultat.RecuPdf, resultat.NumeroRecu);

            ReferenceTransaction = string.Empty;
            MontantRemis = string.Empty;
            Afficher(await Lire());
        }

        private async Task ReimprimerRecu()
        {
            ReservationListItemDto? r = ReservationSelectionnee;
            if (r?.RecuId == null)
                return;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => new DocumentService(db).ObtenirRecuPdf(r.RecuId.Value))))
                Pdf.Ouvrir(pdf, r.NumeroRecu ?? r.Reference);
        }

        private async Task ReimprimerFacture()
        {
            ReservationListItemDto? r = ReservationSelectionnee;
            if (r?.FactureId == null)
                return;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => new DocumentService(db).ObtenirFacturePdf(r.FactureId.Value))))
                Pdf.Ouvrir(pdf, r.NumeroFacture ?? r.Reference);
        }
    }
}
