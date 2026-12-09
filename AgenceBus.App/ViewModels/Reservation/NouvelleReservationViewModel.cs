using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Reservation
{
    public class ReservationCreneeItem
    {
        public string Reference { get; set; } = string.Empty;
        public string Passager { get; set; } = string.Empty;
        public string Voyage { get; set; } = string.Empty;
        public string Place { get; set; } = string.Empty;
        public decimal Montant { get; set; }
        public string Statut { get; set; } = string.Empty;
    }

    public class NouvelleReservationViewModel : ViewModelBase
    {
        private string _nomPassager = string.Empty;
        private string _telephonePassager = string.Empty;
        private string _voyageSelectionne = "Yaoundé → Douala (07:30)";
        private string _placeSelectionnee = "A01";
        private decimal _montant = 5000;
        private string _messageStatut = string.Empty;
        private int _compteurReference = 101;

        public NouvelleReservationViewModel()
        {
            VoyagesDisponibles = new ObservableCollection<string>
            {
                "Yaoundé → Douala (07:30)",
                "Yaoundé → Bafoussam (09:00)",
                "Douala → Bafoussam (08:00)"
            };

            PlacesDisponibles = new ObservableCollection<string>
            {
                "A01", "A02", "A03", "A04", "B01", "B02", "B03", "B04"
            };

            ReservationsCrees = new ObservableCollection<ReservationCreneeItem>();

            ValiderReservationCommand = new RelayCommand(_ => ValiderReservation());
            EffacerFormulaireCommand = new RelayCommand(_ => EffacerFormulaire());
        }

        public ObservableCollection<string> VoyagesDisponibles { get; }
        public ObservableCollection<string> PlacesDisponibles { get; }
        public ObservableCollection<ReservationCreneeItem> ReservationsCrees { get; }

        public string NomPassager
        {
            get => _nomPassager;
            set => SetProperty(ref _nomPassager, value);
        }

        public string TelephonePassager
        {
            get => _telephonePassager;
            set => SetProperty(ref _telephonePassager, value);
        }

        public string VoyageSelectionne
        {
            get => _voyageSelectionne;
            set => SetProperty(ref _voyageSelectionne, value);
        }

        public string PlaceSelectionnee
        {
            get => _placeSelectionnee;
            set => SetProperty(ref _placeSelectionnee, value);
        }

        public decimal Montant
        {
            get => _montant;
            set => SetProperty(ref _montant, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public ICommand ValiderReservationCommand { get; }
        public ICommand EffacerFormulaireCommand { get; }

        private void ValiderReservation()
        {
            if (string.IsNullOrWhiteSpace(NomPassager))
            {
                MessageStatut = "Renseignez le nom du passager.";
                return;
            }

            if (string.IsNullOrWhiteSpace(VoyageSelectionne) || string.IsNullOrWhiteSpace(PlaceSelectionnee))
            {
                MessageStatut = "Sélectionnez un voyage et une place.";
                return;
            }

            string reference = $"RES-{DateTime.Today:yyyyMMdd}-{_compteurReference++}";

            ReservationsCrees.Insert(0, new ReservationCreneeItem
            {
                Reference = reference,
                Passager = NomPassager.Trim(),
                Voyage = VoyageSelectionne,
                Place = PlaceSelectionnee,
                Montant = Montant,
                Statut = "EnAttentePaiement"
            });

            MessageStatut = $"Réservation {reference} enregistrée localement pour {NomPassager.Trim()}.";
            NomPassager = string.Empty;
            TelephonePassager = string.Empty;
        }

        private void EffacerFormulaire()
        {
            NomPassager = string.Empty;
            TelephonePassager = string.Empty;
            MessageStatut = "Formulaire réinitialisé.";
        }
    }
}