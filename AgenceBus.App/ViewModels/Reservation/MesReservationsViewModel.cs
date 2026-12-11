using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Reservation
{
    public class MesReservationsLigneItem
    {
        public string Reference { get; set; } = string.Empty;
        public string Passager { get; set; } = string.Empty;
        public string Voyage { get; set; } = string.Empty;
        public string Place { get; set; } = string.Empty;
        public decimal Montant { get; set; }
        public string Statut { get; set; } = string.Empty;
    }

    public class MesReservationsViewModel : ViewModelBase
    {
        private string _recherche = string.Empty;
        private string _messageStatut = string.Empty;
        private MesReservationsLigneItem? _reservationSelectionnee;

        public MesReservationsViewModel()
        {
            ReservationsListe = new ObservableCollection<MesReservationsLigneItem>
            {
                new()
                {
                    Reference = "RES-20261209-001",
                    Passager = "Kevin Essomba",
                    Voyage = "Yaoundé → Douala (07:30)",
                    Place = "A01",
                    Montant = 5000,
                    Statut = "Confirmée"
                },
                new()
                {
                    Reference = "RES-20261209-002",
                    Passager = "Clarisse Ngo",
                    Voyage = "Yaoundé → Bafoussam (09:00)",
                    Place = "A04",
                    Montant = 6500,
                    Statut = "EnAttentePaiement"
                },
                new()
                {
                    Reference = "RES-20261209-003",
                    Passager = "Patrick Atangana",
                    Voyage = "Douala → Bafoussam (08:00)",
                    Place = "B02",
                    Montant = 6000,
                    Statut = "Annulée"
                }
            };

            ActualiserCommand = new RelayCommand(_ => Actualiser());
            AnnulerReservationCommand = new RelayCommand(_ => AnnulerReservation());
        }

        public ObservableCollection<MesReservationsLigneItem> ReservationsListe { get; }

        public string Recherche
        {
            get => _recherche;
            set => SetProperty(ref _recherche, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public MesReservationsLigneItem? ReservationSelectionnee
        {
            get => _reservationSelectionnee;
            set => SetProperty(ref _reservationSelectionnee, value);
        }

        public ICommand ActualiserCommand { get; }
        public ICommand AnnulerReservationCommand { get; }

        private void Actualiser()
        {
            MessageStatut = $"Liste actualisée ({ReservationsListe.Count} réservations).";
        }

        private void AnnulerReservation()
        {
            if (ReservationSelectionnee == null)
            {
                MessageStatut = "Sélectionnez une réservation dans le tableau.";
                return;
            }

            if (string.Equals(ReservationSelectionnee.Statut, "Annulée", StringComparison.OrdinalIgnoreCase))
            {
                MessageStatut = $"La réservation {ReservationSelectionnee.Reference} est déjà annulée.";
                return;
            }

            ReservationSelectionnee.Statut = "Annulée";
            MessageStatut = $"Réservation {ReservationSelectionnee.Reference} marquée comme Annulée (affichage local).";
            Actualiser();
        }
    }
}