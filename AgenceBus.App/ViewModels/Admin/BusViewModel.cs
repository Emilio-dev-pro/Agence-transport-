using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class BusLigneItem
    {
        public string Immatriculation { get; set; } = string.Empty;
        public string TypeBus { get; set; } = string.Empty;
        public int Capacite { get; set; }
        public string Statut { get; set; } = string.Empty;
    }

    public class BusViewModel : ViewModelBase
    {
        private string _nouvelleImmatriculation = string.Empty;
        private string _nouveauType = "Comfort";
        private int _nouvelleCapacite = 50;
        private string _messageStatut = string.Empty;
        private BusLigneItem? _busSelectionne;

        public BusViewModel()
        {
            BusListe = new ObservableCollection<BusLigneItem>
            {
                new() { Immatriculation = "LT-101-AB", TypeBus = "Economy", Capacite = 70, Statut = "Disponible" },
                new() { Immatriculation = "CE-204-CD", TypeBus = "Comfort", Capacite = 50, Statut = "Disponible" },
                new() { Immatriculation = "LT-309-EF", TypeBus = "Premium", Capacite = 50, Statut = "EnMaintenance" }
            };

            TypesBusDisponibles = new ObservableCollection<string> { "Economy", "Comfort", "Premium" };

            AjouterBusCommand = new RelayCommand(_ => AjouterBus());
            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<BusLigneItem> BusListe { get; }
        public ObservableCollection<string> TypesBusDisponibles { get; }

        public string NouvelleImmatriculation
        {
            get => _nouvelleImmatriculation;
            set => SetProperty(ref _nouvelleImmatriculation, value);
        }

        public string NouveauType
        {
            get => _nouveauType;
            set => SetProperty(ref _nouveauType, value);
        }

        public int NouvelleCapacite
        {
            get => _nouvelleCapacite;
            set => SetProperty(ref _nouvelleCapacite, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public BusLigneItem? BusSelectionne
        {
            get => _busSelectionne;
            set => SetProperty(ref _busSelectionne, value);
        }

        public ICommand AjouterBusCommand { get; }
        public ICommand ActualiserCommand { get; }

        private void AjouterBus()
        {
            if (string.IsNullOrWhiteSpace(NouvelleImmatriculation) || NouvelleCapacite <= 0)
            {
                MessageStatut = "Renseignez une immatriculation et une capacité supérieure à 0.";
                return;
            }

            BusListe.Add(new BusLigneItem
            {
                Immatriculation = NouvelleImmatriculation.Trim().ToUpperInvariant(),
                TypeBus = NouveauType,
                Capacite = NouvelleCapacite,
                Statut = "Disponible"
            });

            NouvelleImmatriculation = string.Empty;
            MessageStatut = "Bus ajouté à la liste locale (en attente de la liaison avec BusService).";
        }

        private void Actualiser()
        {
            MessageStatut = $"Liste actualisée ({BusListe.Count} bus).";
        }
    }
}