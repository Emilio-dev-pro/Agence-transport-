using System.Collections.ObjectModel;
using System.Windows;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class ReservationsAdminViewModel : ViewModelBase
    {
        private string _filtreReservation = string.Empty;
        private object? _reservationSelectionnee;

        public string FiltreReservation
        {
            get => _filtreReservation;
            set => SetProperty(ref _filtreReservation, value);
        }

        public object? ReservationSelectionnee
        {
            get => _reservationSelectionnee;
            set => SetProperty(ref _reservationSelectionnee, value);
        }

        public ObservableCollection<object> Reservations { get; } = new();

        public RelayCommand ActualiserCommand { get; }
        public RelayCommand AnnulerReservationCommand { get; }

        public ReservationsAdminViewModel()
        {
            ActualiserCommand = new RelayCommand(_ => Actualiser());
            AnnulerReservationCommand = new RelayCommand(_ => AnnulerReservation());
        }

        private void Actualiser()
        {
            // Logique de rechargement des réservations
        }

        private void AnnulerReservation()
        {
            if (ReservationSelectionnee == null)
            {
                MessageBox.Show("Veuillez sélectionner une réservation.", "Réservations");
                return;
            }

            MessageBox.Show("Réservation annulée.", "Réservations");
        }
    }
}