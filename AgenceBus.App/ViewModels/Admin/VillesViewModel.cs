using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class VilleLigneItem
    {
        public string NomVille { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string Statut { get; set; } = string.Empty;
    }

    public class VillesViewModel : ViewModelBase
    {
        private string _nomVille = string.Empty;
        private string _region = "Centre";
        private string _statutSelectionne = "Actif";
        private string _messageStatut = string.Empty;
        private VilleLigneItem? _villeSelectionnee;

        public VillesViewModel()
        {
            VillesListe = new ObservableCollection<VilleLigneItem>
            {
                new() { NomVille = "Yaoundé", Region = "Centre", Statut = "Actif" },
                new() { NomVille = "Douala", Region = "Littoral", Statut = "Actif" },
                new() { NomVille = "Bafoussam", Region = "Ouest", Statut = "Actif" }
            };

            RegionsDisponibles = new ObservableCollection<string>
            {
                "Centre",
                "Littoral",
                "Ouest",
                "Adamaoua",
                "Est",
                "Extrême-Nord",
                "Nord",
                "Nord-Ouest",
                "Sud",
                "Sud-Ouest"
            };

            StatutsDisponibles = new ObservableCollection<string>
            {
                "Actif",
                "Inactif"
            };

            AjouterVilleCommand = new RelayCommand(_ => AjouterVille());
            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<VilleLigneItem> VillesListe { get; }
        public ObservableCollection<string> RegionsDisponibles { get; }
        public ObservableCollection<string> StatutsDisponibles { get; }

        public string NomVille
        {
            get => _nomVille;
            set => SetProperty(ref _nomVille, value);
        }

        public string Region
        {
            get => _region;
            set => SetProperty(ref _region, value);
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

        public VilleLigneItem? VilleSelectionnee
        {
            get => _villeSelectionnee;
            set => SetProperty(ref _villeSelectionnee, value);
        }

        public ICommand AjouterVilleCommand { get; }
        public ICommand ActualiserCommand { get; }

        private void AjouterVille()
        {
            if (string.IsNullOrWhiteSpace(NomVille))
            {
                MessageStatut = "Renseignez le nom de la ville.";
                return;
            }

            VillesListe.Add(new VilleLigneItem
            {
                NomVille = NomVille.Trim(),
                Region = Region,
                Statut = StatutSelectionne
            });

            NomVille = string.Empty;
            MessageStatut = "Ville ajoutée à la liste locale.";
        }

        private void Actualiser()
        {
            MessageStatut = $"Liste actualisée ({VillesListe.Count} villes).";
        }
    }
}