using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Paiement
{
    public class EncaissementLigneItem
    {
        public string ReferenceReservation { get; set; } = string.Empty;
        public string Passager { get; set; } = string.Empty;
        public string Voyage { get; set; } = string.Empty;
        public decimal Montant { get; set; }
        public string Statut { get; set; } = string.Empty;
    }

    public class EncaissementViewModel : ViewModelBase
    {
        private string _referenceRecherche = string.Empty;
        private string _modePaiementSelectionne = "Espèces";
        private string _messageStatut = string.Empty;
        private EncaissementLigneItem? _reservationSelectionnee;

        public EncaissementViewModel()
        {
            ReservationsAEncaisser = new ObservableCollection<EncaissementLigneItem>
            {
                new()
                {
                    ReferenceReservation = "RES-20261209-002",
                    Passager = "Clarisse Ngo",
                    Voyage = "Yaoundé → Bafoussam (09:00)",
                    Montant = 6500,
                    Statut = "EnAttentePaiement"
                },
                new()
                {
                    ReferenceReservation = "RES-20261209-004",
                    Passager = "Alain Mvondo",
                    Voyage = "Yaoundé → Douala (07:30)",
                    Montant = 5000,
                    Statut = "EnAttentePaiement"
                },
                new()
                {
                    ReferenceReservation = "RES-20261209-001",
                    Passager = "Kevin Essomba",
                    Voyage = "Yaoundé → Douala (07:30)",
                    Montant = 5000,
                    Statut = "Payé"
                }
            };

            ModesPaiement = new ObservableCollection<string>
            {
                "Espèces",
                "Mobile Money",
                "Carte bancaire"
            };

            EncaisserCommand = new RelayCommand(_ => Encaisser());
            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<EncaissementLigneItem> ReservationsAEncaisser { get; }
        public ObservableCollection<string> ModesPaiement { get; }

        public string ReferenceRecherche
        {
            get => _referenceRecherche;
            set => SetProperty(ref _referenceRecherche, value);
        }

        public string ModePaiementSelectionne
        {
            get => _modePaiementSelectionne;
            set => SetProperty(ref _modePaiementSelectionne, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public EncaissementLigneItem? ReservationSelectionnee
        {
            get => _reservationSelectionnee;
            set => SetProperty(ref _reservationSelectionnee, value);
        }

        public ICommand EncaisserCommand { get; }
        public ICommand ActualiserCommand { get; }

        private void Encaisser()
        {
            if (ReservationSelectionnee == null)
            {
                MessageStatut = "Sélectionnez une réservation dans la liste avant d'encaisser.";
                return;
            }

            if (string.Equals(ReservationSelectionnee.Statut, "Payé", StringComparison.OrdinalIgnoreCase))
            {
                MessageStatut = $"La réservation {ReservationSelectionnee.ReferenceReservation} est déjà réglée.";
                return;
            }

            ReservationSelectionnee.Statut = "Payé";
            MessageStatut = $"Encaissement de {ReservationSelectionnee.Montant} FCFA ({ModePaiementSelectionne}) validé pour {ReservationSelectionnee.ReferenceReservation}.";
            Actualiser();
        }

        private void Actualiser()
        {
            MessageStatut = string.IsNullOrWhiteSpace(MessageStatut)
                ? $"Liste actualisée ({ReservationsAEncaisser.Count} dossiers)."
                : MessageStatut;
        }
    }
}