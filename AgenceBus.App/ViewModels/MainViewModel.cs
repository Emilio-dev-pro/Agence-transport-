using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Services;
using AgenceBus.Core.Session;

namespace AgenceBus.App.ViewModels
{
    public class MenuItemViewModel : ViewModelBase
    {
        private bool _estSelectionne;

        public string Titre { get; set; } = string.Empty;
        public string CleEcran { get; set; } = string.Empty;

        /// <summary>Vrai pour l'écran affiché : le menu le met en évidence.</summary>
        public bool EstSelectionne
        {
            get => _estSelectionne;
            set => SetProperty(ref _estSelectionne, value);
        }
    }

    public class MainViewModel : ViewModelBase
    {
        private ViewModelBase? _currentViewModel;
        private readonly RefreshTimer _minuteurExpiration;
        private string _messageExpiration = string.Empty;

        public event Action? DemandeDeconnexion;

        /// <summary>Fenêtre principale ouverte (pour naviguer depuis un écran).</summary>
        public static MainViewModel? Courant { get; private set; }

        public MainViewModel()
        {
            Courant = this;
            Menus = new ObservableCollection<MenuItemViewModel>();
            SelectionnerMenuCommand = new RelayCommand(param => Naviguer(param as string));
            DeconnexionCommand = new RelayCommand(_ => SeDeconnecter());
            ChangerMotDePasseCommand = new AsyncCommand(ChangerMotDePasse);

            // README : expiration des réservations non payées toutes les minutes et au démarrage
            _minuteurExpiration = new RefreshTimer(async () => await ExpirerReservations(), 60);
            _minuteurExpiration.Start();
            _ = ExpirerReservations();

            ChargerMenuSelonRole();
        }

        public ObservableCollection<MenuItemViewModel> Menus { get; }

        public ViewModelBase? CurrentViewModel
        {
            get => _currentViewModel;
            private set => SetProperty(ref _currentViewModel, value);
        }

        public string NomUtilisateurConnecte => SessionManager.NomAffiche;
        public string RoleAffiche => SessionManager.RoleAffiche;

        /// <summary>Dernière expiration automatique (affichée discrètement dans la barre).</summary>
        public string MessageExpiration
        {
            get => _messageExpiration;
            private set => SetProperty(ref _messageExpiration, value);
        }

        public ICommand SelectionnerMenuCommand { get; }
        public ICommand DeconnexionCommand { get; }
        public ICommand ChangerMotDePasseCommand { get; }

        private void ChargerMenuSelonRole()
        {
            Menus.Clear();
            void Ajouter(string titre, string cle) => Menus.Add(new MenuItemViewModel { Titre = titre, CleEcran = cle });

            switch (SessionManager.EstConnecte ? SessionManager.Role : (RoleUtilisateur?)null)
            {
                case RoleUtilisateur.Admin:
                    Ajouter("Tableau de bord", "Dashboard");
                    Ajouter("Voyages", "Voyages");
                    Ajouter("Trajets et tarifs", "Trajets");
                    Ajouter("Villes", "Villes");
                    Ajouter("Bus", "Bus");
                    Ajouter("Chauffeurs", "Chauffeurs");
                    Ajouter("Personnel & Comptes", "Personnel");
                    Ajouter("Réservations", "ReservationsAdmin");
                    Ajouter("Factures & Reçus", "Documents");
                    Ajouter("Rapports", "Rapports");
                    Ajouter("Journal d'activité", "Journal");
                    Ajouter("Paramètres agence", "Parametres");
                    break;
                case RoleUtilisateur.CaissierReservation:
                    Ajouter("Voyages disponibles", "VoyagesDisponibles");
                    Ajouter("Nouvelle réservation", "NouvelleReservation");
                    Ajouter("Mes réservations", "MesReservations");
                    Ajouter("Factures", "Factures");
                    Ajouter("Voyages et carte", "VoyagesCarte");
                    break;
                case RoleUtilisateur.CaissierPaiement:
                    Ajouter("Rechercher / Encaisser", "Encaissement");
                    Ajouter("Reçus", "Recus");
                    Ajouter("Ma clôture de caisse", "ClotureCaisse");
                    Ajouter("Voyages et carte", "VoyagesCarte");
                    break;
            }

            if (Menus.Count > 0)
                Naviguer(Menus[0].CleEcran);
        }

        /// <summary>
        /// Affiche un écran. <paramref name="parametre"/> : par exemple l'id du
        /// voyage à réserver ("NouvelleReservation") ou de la réservation à encaisser.
        /// </summary>
        public async void Naviguer(string? cleEcran, object? parametre = null)
        {
            if (string.IsNullOrWhiteSpace(cleEcran))
                return;

            ViewModelBase? ecran = cleEcran switch
            {
                // Administrateur
                "Dashboard" => new Admin.DashboardViewModel(),
                "Voyages" => new Admin.VoyagesViewModel(),
                "VoyagesCarte" => new Admin.VoyagesViewModel(gestion: false),
                "Trajets" => new Admin.TrajetsViewModel(),
                "Villes" => new Admin.VillesViewModel(),
                "Bus" => new Admin.BusViewModel(),
                "Chauffeurs" => new Admin.ChauffeursViewModel(),
                "Personnel" => new Admin.PersonnelViewModel(),
                "ReservationsAdmin" => new Admin.ReservationsAdminViewModel(),
                "Documents" => new Admin.DocumentsViewModel(null),
                "Rapports" => new Admin.RapportsViewModel(),
                "Journal" => new Admin.JournalViewModel(),
                "Parametres" => new Admin.ParametresViewModel(),

                // Caissier réservation
                "VoyagesDisponibles" => new Reservation.VoyagesDisponiblesViewModel(),
                "NouvelleReservation" => new Reservation.NouvelleReservationViewModel(parametre as int?),
                "MesReservations" => new Reservation.MesReservationsViewModel(),
                "Factures" => new Admin.DocumentsViewModel(TypeDocument.Facture),

                // Caissier paiement
                "Encaissement" => new Paiement.EncaissementViewModel(parametre as string),
                "Recus" => new Admin.DocumentsViewModel(TypeDocument.Recu),
                "ClotureCaisse" => new Paiement.ClotureCaisseViewModel(),

                _ => null
            };

            foreach (MenuItemViewModel menu in Menus)
                menu.EstSelectionne = menu.CleEcran == cleEcran;

            (CurrentViewModel as EcranViewModel)?.Quitter();
            CurrentViewModel = ecran;
            if (ecran is EcranViewModel e)
                await e.Charger();
        }

        private async System.Threading.Tasks.Task ExpirerReservations()
        {
            try
            {
                int n = await Donnees.Avec(db => new ExpirationService(db).ExpirerReservations());
                if (n > 0)
                    MessageExpiration = $"{n} réservation(s) non payée(s) expirée(s) à {DateTime.Now:HH:mm}";
            }
            catch
            {
                // Base momentanément inaccessible : on réessaiera dans une minute
            }
        }

        private async System.Threading.Tasks.Task ChangerMotDePasse()
        {
            string? nouveau = Dialogues.DemanderTexte("Changer mon mot de passe",
                $"Nouveau mot de passe (au moins {UtilisateurService.LongueurMinMotDePasse} caractères) :",
                obligatoire: true, motDePasse: true);
            if (nouveau == null)
                return;
            string? confirmation = Dialogues.DemanderTexte("Changer mon mot de passe",
                "Confirmez le nouveau mot de passe :", obligatoire: true, motDePasse: true);
            if (confirmation == null)
                return;
            if (nouveau != confirmation)
            {
                Dialogues.Erreur("Les deux mots de passe ne sont pas identiques.");
                return;
            }

            await Donnees.Avec(db => new UtilisateurService(db).ChangerMotDePasse(Donnees.Moi, nouveau, Donnees.Moi));
            Dialogues.Info("Votre mot de passe a été changé.");
        }

        private void SeDeconnecter()
        {
            _minuteurExpiration.Stop();
            (CurrentViewModel as EcranViewModel)?.Quitter();
            SessionManager.Fermer();
            if (Courant == this)
                Courant = null;
            DemandeDeconnexion?.Invoke();
        }
    }
}
