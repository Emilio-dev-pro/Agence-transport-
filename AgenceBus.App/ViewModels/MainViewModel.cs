using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels
{
    public class MenuItemViewModel
    {
        public string Titre { get; set; } = string.Empty;
        public string CleEcran { get; set; } = string.Empty;
    }

    public class MainViewModel : ViewModelBase
    {
        private readonly NavigationService _navigationService;
        private ViewModelBase? _currentViewModel;
        private string _nomUtilisateurConnecte = "Utilisateur";
        private string _roleActuel = "Admin";

        public event Action? DemandeDeconnexion;

        public MainViewModel(string nomUtilisateur = "admin", string role = "Admin")
        {
            _nomUtilisateurConnecte = nomUtilisateur;
            _roleActuel = role;
            _navigationService = new NavigationService(vm => CurrentViewModel = vm);

            Menus = new ObservableCollection<MenuItemViewModel>();
            SelectionnerMenuCommand = new RelayCommand(param => SelectionnerMenu(param as string));
            DeconnexionCommand = new RelayCommand(_ => DemandeDeconnexion?.Invoke());

            ChargerMenuSelonRole();
        }

        public ObservableCollection<MenuItemViewModel> Menus { get; }

        public ViewModelBase? CurrentViewModel
        {
            get => _currentViewModel;
            set => SetProperty(ref _currentViewModel, value);
        }

        public string NomUtilisateurConnecte
        {
            get => _nomUtilisateurConnecte;
            set => SetProperty(ref _nomUtilisateurConnecte, value);
        }

        public string RoleActuel
        {
            get => _roleActuel;
            set => SetProperty(ref _roleActuel, value);
        }

        public ICommand SelectionnerMenuCommand { get; }
        public ICommand DeconnexionCommand { get; }

        private void ChargerMenuSelonRole()
        {
            Menus.Clear();

            if (string.Equals(RoleActuel, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                Menus.Add(new MenuItemViewModel { Titre = "Tableau de bord", CleEcran = "Dashboard" });
                Menus.Add(new MenuItemViewModel { Titre = "Voyages", CleEcran = "Voyages" });
                Menus.Add(new MenuItemViewModel { Titre = "Trajets", CleEcran = "Trajets" });
                Menus.Add(new MenuItemViewModel { Titre = "Villes", CleEcran = "Villes" });
                Menus.Add(new MenuItemViewModel { Titre = "Bus", CleEcran = "Bus" });
                Menus.Add(new MenuItemViewModel { Titre = "Chauffeurs", CleEcran = "Chauffeurs" });
                Menus.Add(new MenuItemViewModel { Titre = "Personnel & Comptes", CleEcran = "Personnel" });
                Menus.Add(new MenuItemViewModel { Titre = "Réservations", CleEcran = "ReservationsAdmin" });
                Menus.Add(new MenuItemViewModel { Titre = "Factures & Reçus", CleEcran = "Documents" });
                Menus.Add(new MenuItemViewModel { Titre = "Rapports", CleEcran = "Rapports" });
                Menus.Add(new MenuItemViewModel { Titre = "Journal d'activité", CleEcran = "Journal" });
                Menus.Add(new MenuItemViewModel { Titre = "Paramètres agence", CleEcran = "Parametres" });
            }
            else if (string.Equals(RoleActuel, "CaissierReservation", StringComparison.OrdinalIgnoreCase))
            {
                Menus.Add(new MenuItemViewModel { Titre = "Voyages disponibles", CleEcran = "VoyagesDisponibles" });
                Menus.Add(new MenuItemViewModel { Titre = "Nouvelle réservation", CleEcran = "NouvelleReservation" });
                Menus.Add(new MenuItemViewModel { Titre = "Mes réservations", CleEcran = "MesReservations" });
            }
            else if (string.Equals(RoleActuel, "CaissierPaiement", StringComparison.OrdinalIgnoreCase))
            {
                Menus.Add(new MenuItemViewModel { Titre = "Rechercher / Encaisser", CleEcran = "Encaissement" });
                Menus.Add(new MenuItemViewModel { Titre = "Reçus", CleEcran = "Recus" });
                Menus.Add(new MenuItemViewModel { Titre = "Ma clôture de caisse", CleEcran = "ClotureCaisse" });
            }

            if (Menus.Count > 0)
            {
                SelectionnerMenu(Menus[0].CleEcran);
            }
        }

        private void SelectionnerMenu(string? cleEcran)
{
    if (string.IsNullOrWhiteSpace(cleEcran))
        return;

    if (cleEcran == "Bus")
    {
        _navigationService.NavigateTo(new Admin.BusViewModel());
        return;
    }
    if (cleEcran == "Chauffeurs")
{
    _navigationService.NavigateTo(new Admin.ChauffeursViewModel());
    return;
}
if (cleEcran == "Personnel")
{
    _navigationService.NavigateTo(new Admin.PersonnelViewModel());
    return;
}
if (cleEcran == "Villes")
{
    _navigationService.NavigateTo(new Admin.VillesViewModel());
    return;
}
if (cleEcran == "Trajets")
{
    _navigationService.NavigateTo(new Admin.TrajetsViewModel());
    return;
}
if (cleEcran == "Voyages")
{
    _navigationService.NavigateTo(new Admin.VoyagesViewModel());
    return;
}
if (cleEcran == "Dashboard")
{
    _navigationService.NavigateTo(new Admin.DashboardViewModel());
    return;
}
if (cleEcran == "VoyagesDisponibles")
{
    _navigationService.NavigateTo(new Reservation.VoyagesDisponiblesViewModel());
    return;
}
if (cleEcran == "NouvelleReservation")
{
    _navigationService.NavigateTo(new Reservation.NouvelleReservationViewModel());
    return;
}
if (cleEcran == "MesReservations")
{
    _navigationService.NavigateTo(new Reservation.MesReservationsViewModel());
    return;
}
if (cleEcran == "Encaissement")
{
    _navigationService.NavigateTo(new Paiement.EncaissementViewModel());
    return;
}
if (cleEcran == "ClotureCaisse")
{
    _navigationService.NavigateTo(new Paiement.ClotureCaisseViewModel());
    return;
}
// Exemple à adapter selon les valeurs exactes de CleEcran dans ta liste Menus :
if (cleEcran == "Réservations" || cleEcran == "MesReservations")
{
    _navigationService.NavigateTo(new Reservation.MesReservationsViewModel());
    return;
}

if (cleEcran == "Factures & Reçus"|| cleEcran == "Documents" || cleEcran == "Recus")
{
    _navigationService.NavigateTo(new Admin.DocumentsViewModel());
    return;
}
if (cleEcran == "Réservations" || cleEcran == "ReservationsAdmin")
{
    _navigationService.NavigateTo(new Admin.ReservationsAdminViewModel());
    return;
}

if (cleEcran == "Factures & Reçus" || cleEcran == "Documents" || cleEcran == "Recus")
{
    _navigationService.NavigateTo(new Admin.DocumentsViewModel());
    return;
}

if (cleEcran == "Rapports")
{
    _navigationService.NavigateTo(new Admin.RapportsViewModel());
    return;
}

if (cleEcran == "Journal d'activité" || cleEcran == "Journal")
{
    _navigationService.NavigateTo(new Admin.JournalViewModel());
    return;
}

if (cleEcran == "Paramètres agence" || cleEcran == "Parametres")
{
    _navigationService.NavigateTo(new Admin.ParametresViewModel());
    return;
}

    // Pour les autres écrans pas encore créés :
    _navigationService.NavigateTo(null);
}
    }
}