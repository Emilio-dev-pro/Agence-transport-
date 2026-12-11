using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Reservation
{
    public class VoyageDisponibleItem
    {
        public string Trajet { get; set; } = string.Empty;
        public string DateDepart { get; set; } = string.Empty;
        public string HeureDepart { get; set; } = string.Empty;
        public string BusImmatriculation { get; set; } = string.Empty;
        public int PlacesRestantes { get; set; }
        public decimal Tarif { get; set; }
        public string Statut { get; set; } = string.Empty;
    }

    public class VoyagesDisponiblesViewModel : ViewModelBase
    {
        private string _filtreTrajet = string.Empty;
        private string _messageStatut = string.Empty;
        private VoyageDisponibleItem? _voyageSelectionne;

        public VoyagesDisponiblesViewModel()
        {
            VoyagesListe = new ObservableCollection<VoyageDisponibleItem>
            {
                new()
                {
                    Trajet = "Yaoundé → Douala",
                    DateDepart = DateTime.Today.AddDays(1).ToString("dd/MM/yyyy"),
                    HeureDepart = "07:30",
                    BusImmatriculation = "CE-204-CD",
                    PlacesRestantes = 18,
                    Tarif = 5000,
                    Statut = "Programmé"
                },
                new()
                {
                    Trajet = "Yaoundé → Bafoussam",
                    DateDepart = DateTime.Today.AddDays(1).ToString("dd/MM/yyyy"),
                    HeureDepart = "09:00",
                    BusImmatriculation = "LT-101-AB",
                    PlacesRestantes = 27,
                    Tarif = 6500,
                    Statut = "Programmé"
                },
                new()
                {
                    Trajet = "Douala → Bafoussam",
                    DateDepart = DateTime.Today.AddDays(2).ToString("dd/MM/yyyy"),
                    HeureDepart = "08:00",
                    BusImmatriculation = "LT-309-EF",
                    PlacesRestantes = 12,
                    Tarif = 6000,
                    Statut = "Programmé"
                }
            };

            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<VoyageDisponibleItem> VoyagesListe { get; }

        public string FiltreTrajet
        {
            get => _filtreTrajet;
            set => SetProperty(ref _filtreTrajet, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public VoyageDisponibleItem? VoyageSelectionne
        {
            get => _voyageSelectionne;
            set => SetProperty(ref _voyageSelectionne, value);
        }

        public ICommand ActualiserCommand { get; }

        private void Actualiser()
        {
            MessageStatut = $"Liste actualisée ({VoyagesListe.Count} voyages disponibles).";
        }
    }
}