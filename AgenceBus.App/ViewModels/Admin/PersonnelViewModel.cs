using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class PersonnelLigneItem
    {
        public string NomComplet { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Statut { get; set; } = string.Empty;
    }

    public class PersonnelViewModel : ViewModelBase
    {
        private string _nomComplet = string.Empty;
        private string _login = string.Empty;
        private string _roleSelectionne = "CaissierReservation";
        private string _statutSelectionne = "Actif";
        private string _messageStatut = string.Empty;
        private PersonnelLigneItem? _membreSelectionne;

        public PersonnelViewModel()
        {
            PersonnelListe = new ObservableCollection<PersonnelLigneItem>
            {
                new() { NomComplet = "Alice Mbarga", Login = "admin.alice", Role = "Admin", Statut = "Actif" },
                new() { NomComplet = "Eric Fotso", Login = "res.eric", Role = "CaissierReservation", Statut = "Actif" },
                new() { NomComplet = "Nadia Bello", Login = "pay.nadia", Role = "CaissierPaiement", Statut = "Actif" }
            };

            RolesDisponibles = new ObservableCollection<string>
            {
                "Admin",
                "CaissierReservation",
                "CaissierPaiement"
            };

            StatutsDisponibles = new ObservableCollection<string>
            {
                "Actif",
                "Inactif"
            };

            AjouterMembreCommand = new RelayCommand(_ => AjouterMembre());
            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<PersonnelLigneItem> PersonnelListe { get; }
        public ObservableCollection<string> RolesDisponibles { get; }
        public ObservableCollection<string> StatutsDisponibles { get; }

        public string NomComplet
        {
            get => _nomComplet;
            set => SetProperty(ref _nomComplet, value);
        }

        public string Login
        {
            get => _login;
            set => SetProperty(ref _login, value);
        }

        public string RoleSelectionne
        {
            get => _roleSelectionne;
            set => SetProperty(ref _roleSelectionne, value);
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

        public PersonnelLigneItem? MembreSelectionne
        {
            get => _membreSelectionne;
            set => SetProperty(ref _membreSelectionne, value);
        }

        public ICommand AjouterMembreCommand { get; }
        public ICommand ActualiserCommand { get; }

        private void AjouterMembre()
        {
            if (string.IsNullOrWhiteSpace(NomComplet) || string.IsNullOrWhiteSpace(Login))
            {
                MessageStatut = "Renseignez au moins le nom complet et l'identifiant (login).";
                return;
            }

            PersonnelListe.Add(new PersonnelLigneItem
            {
                NomComplet = NomComplet.Trim(),
                Login = Login.Trim().ToLowerInvariant(),
                Role = RoleSelectionne,
                Statut = StatutSelectionne
            });

            NomComplet = string.Empty;
            Login = string.Empty;
            MessageStatut = "Membre du personnel ajouté à la liste locale.";
        }

        private void Actualiser()
        {
            MessageStatut = $"Liste actualisée ({PersonnelListe.Count} membres).";
        }
    }
}