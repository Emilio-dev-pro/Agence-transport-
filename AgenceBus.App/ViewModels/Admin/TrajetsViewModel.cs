using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class TrajetLigneItem
    {
        public string VilleDepart { get; set; } = string.Empty;
        public string VilleArrivee { get; set; } = string.Empty;
        public int DistanceKm { get; set; }
        public decimal TarifBase { get; set; }
        public string Statut { get; set; } = string.Empty;
    }

    public class TrajetsViewModel : ViewModelBase
    {
        private string _villeDepart = "Yaoundé";
        private string _villeArrivee = "Douala";
        private int _distanceKm = 250;
        private decimal _tarifBase = 5000;
        private string _statutSelectionne = "Actif";
        private string _messageStatut = string.Empty;
        private TrajetLigneItem? _trajetSelectionne;

        public TrajetsViewModel()
        {
            TrajetsListe = new ObservableCollection<TrajetLigneItem>
            {
                new() { VilleDepart = "Yaoundé", VilleArrivee = "Douala", DistanceKm = 250, TarifBase = 5000, Statut = "Actif" },
                new() { VilleDepart = "Yaoundé", VilleArrivee = "Bafoussam", DistanceKm = 310, TarifBase = 6500, Statut = "Actif" },
                new() { VilleDepart = "Douala", VilleArrivee = "Bafoussam", DistanceKm = 270, TarifBase = 6000, Statut = "Actif" }
            };

            VillesDisponibles = new ObservableCollection<string> { "Yaoundé", "Douala", "Bafoussam" };
            StatutsDisponibles = new ObservableCollection<string> { "Actif", "Inactif" };

            AjouterTrajetCommand = new RelayCommand(_ => AjouterTrajet());
            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<TrajetLigneItem> TrajetsListe { get; }
        public ObservableCollection<string> VillesDisponibles { get; }
        public ObservableCollection<string> StatutsDisponibles { get; }

        public string VilleDepart
        {
            get => _villeDepart;
            set => SetProperty(ref _villeDepart, value);
        }

        public string VilleArrivee
        {
            get => _villeArrivee;
            set => SetProperty(ref _villeArrivee, value);
        }

        public int DistanceKm
        {
            get => _distanceKm;
            set => SetProperty(ref _distanceKm, value);
        }

        public decimal TarifBase
        {
            get => _tarifBase;
            set => SetProperty(ref _tarifBase, value);
        }

        public string StatutSelectionne
        {
            get => _statutSelectionne;
            set => SetProperty(ref _statutSelectionne, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public TrajetLigneItem? TrajetSelectionne
        {
            get => _trajetSelectionne;
            set => SetProperty(ref _trajetSelectionne, value);
        }

        public ICommand AjouterTrajetCommand { get; }
        public ICommand ActualiserCommand { get; }

        private void AjouterTrajet()
        {
            if (string.IsNullOrWhiteSpace(VilleDepart) || string.IsNullOrWhiteSpace(VilleArrivee))
            {
                MessageStatut = "Sélectionnez une ville de départ et une ville d'arrivée.";
                return;
            }

            if (string.Equals(VilleDepart.Trim(), VilleArrivee.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                MessageStatut = "La ville de départ et la ville d'arrivée doivent être différentes.";
                return;
            }

            if (DistanceKm <= 0 || TarifBase <= 0)
            {
                MessageStatut = "Renseignez une distance et un tarif de base supérieurs à 0.";
                return;
            }

            TrajetsListe.Add(new TrajetLigneItem
            {
                VilleDepart = VilleDepart.Trim(),
                VilleArrivee = VilleArrivee.Trim(),
                DistanceKm = DistanceKm,
                TarifBase = TarifBase,
                Statut = StatutSelectionne
            });

            MessageStatut = "Trajet ajouté à la liste locale.";
        }

        private void Actualiser()
        {
            MessageStatut = $"Liste actualisée ({TrajetsListe.Count} trajets).";
        }
    }
}