using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class VoyageLigneItem
    {
        public string Trajet { get; set; } = string.Empty;
        public string DateDepart { get; set; } = string.Empty;
        public string HeureDepart { get; set; } = string.Empty;
        public string BusImmatriculation { get; set; } = string.Empty;
        public string ChauffeurNom { get; set; } = string.Empty;
        public decimal Tarif { get; set; }
        public string Statut { get; set; } = string.Empty;
    }

    public class VoyagesViewModel : ViewModelBase
    {
        private string _trajetSelectionne = "Yaoundé → Douala";
        private DateTime _dateDepart = DateTime.Today.AddDays(1);
        private string _heureDepart = "07:30";
        private string _busSelectionne = "CE-204-CD";
        private string _chauffeurSelectionne = "Paul Kamga";
        private decimal _tarif = 5000;
        private string _statutSelectionne = "Programmé";
        private string _messageStatut = string.Empty;
        private VoyageLigneItem? _voyageSelectionne;

        public VoyagesViewModel()
        {
            VoyagesListe = new ObservableCollection<VoyageLigneItem>
            {
                new()
                {
                    Trajet = "Yaoundé → Douala",
                    DateDepart = DateTime.Today.AddDays(1).ToString("dd/MM/yyyy"),
                    HeureDepart = "07:30",
                    BusImmatriculation = "CE-204-CD",
                    ChauffeurNom = "Paul Kamga",
                    Tarif = 5000,
                    Statut = "Programmé"
                },
                new()
                {
                    Trajet = "Yaoundé → Bafoussam",
                    DateDepart = DateTime.Today.AddDays(1).ToString("dd/MM/yyyy"),
                    HeureDepart = "09:00",
                    BusImmatriculation = "LT-101-AB",
                    ChauffeurNom = "Samuel Tchoumi",
                    Tarif = 6500,
                    Statut = "Programmé"
                },
                new()
                {
                    Trajet = "Douala → Bafoussam",
                    DateDepart = DateTime.Today.ToString("dd/MM/yyyy"),
                    HeureDepart = "11:00",
                    BusImmatriculation = "LT-309-EF",
                    ChauffeurNom = "Jean-Marc Ndongo",
                    Tarif = 6000,
                    Statut = "EnCours"
                }
            };

            TrajetsDisponibles = new ObservableCollection<string>
            {
                "Yaoundé → Douala",
                "Yaoundé → Bafoussam",
                "Douala → Bafoussam"
            };

            BusDisponibles = new ObservableCollection<string>
            {
                "LT-101-AB",
                "CE-204-CD",
                "LT-309-EF"
            };

            ChauffeursDisponibles = new ObservableCollection<string>
            {
                "Paul Kamga",
                "Jean-Marc Ndongo",
                "Samuel Tchoumi"
            };

            StatutsDisponibles = new ObservableCollection<string>
            {
                "Programmé",
                "EnCours",
                "Terminé",
                "Annulé"
            };

            AjouterVoyageCommand = new RelayCommand(_ => AjouterVoyage());
            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<VoyageLigneItem> VoyagesListe { get; }
        public ObservableCollection<string> TrajetsDisponibles { get; }
        public ObservableCollection<string> BusDisponibles { get; }
        public ObservableCollection<string> ChauffeursDisponibles { get; }
        public ObservableCollection<string> StatutsDisponibles { get; }

        public string TrajetSelectionne
        {
            get => _trajetSelectionne;
            set => SetProperty(ref _trajetSelectionne, value);
        }

        public DateTime DateDepart
        {
            get => _dateDepart;
            set => SetProperty(ref _dateDepart, value);
        }

        public string HeureDepart
        {
            get => _heureDepart;
            set => SetProperty(ref _heureDepart, value);
        }

        public string BusSelectionne
        {
            get => _busSelectionne;
            set => SetProperty(ref _busSelectionne, value);
        }

        public string ChauffeurSelectionne
        {
            get => _chauffeurSelectionne;
            set => SetProperty(ref _chauffeurSelectionne, value);
        }

        public decimal Tarif
        {
            get => _tarif;
            set => SetProperty(ref _tarif, value);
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

        public VoyageLigneItem? VoyageSelectionne
        {
            get => _voyageSelectionne;
            set => SetProperty(ref _voyageSelectionne, value);
        }

        public ICommand AjouterVoyageCommand { get; }
        public ICommand ActualiserCommand { get; }

        private void AjouterVoyage()
        {
            if (string.IsNullOrWhiteSpace(TrajetSelectionne) || string.IsNullOrWhiteSpace(HeureDepart))
            {
                MessageStatut = "Sélectionnez un trajet et renseignez l'heure de départ.";
                return;
            }

            if (Tarif <= 0)
            {
                MessageStatut = "Renseignez un tarif supérieur à 0.";
                return;
            }

            VoyagesListe.Add(new VoyageLigneItem
            {
                Trajet = TrajetSelectionne,
                DateDepart = DateDepart.ToString("dd/MM/yyyy"),
                HeureDepart = HeureDepart.Trim(),
                BusImmatriculation = BusSelectionne,
                ChauffeurNom = ChauffeurSelectionne,
                Tarif = Tarif,
                Statut = StatutSelectionne
            });

            MessageStatut = "Voyage ajouté à la liste locale.";
        }

        private void Actualiser()
        {
            MessageStatut = $"Liste actualisée ({VoyagesListe.Count} voyages).";
        }
    }
}