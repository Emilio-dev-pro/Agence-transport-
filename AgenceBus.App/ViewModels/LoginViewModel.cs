using System;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Data;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;
using AgenceBus.Core.Session;

namespace AgenceBus.App.ViewModels
{
    public class LoginViewModel : ViewModelBase
    {
        // La base n'est préparée qu'une fois par lancement de l'application
        private static bool _basePrete;

        private string _nomUtilisateur = string.Empty;
        private string _motDePasse = string.Empty;
        private string _messageErreur = string.Empty;
        private string _messageInfo = string.Empty;
        private bool _occupe;
        private bool _baseInaccessible;

        /// <summary>Connexion acceptée : la session est ouverte (SessionManager).</summary>
        public event Action? ConnexionReussie;

        public LoginViewModel()
        {
            ConnexionCommand = new AsyncCommand(SeConnecter, () => !Occupe && !BaseInaccessible);
            ReessayerCommand = new AsyncCommand(PreparerBase, () => !Occupe);
        }

        public string NomUtilisateur
        {
            get => _nomUtilisateur;
            set => SetProperty(ref _nomUtilisateur, value);
        }

        public string MotDePasse
        {
            get => _motDePasse;
            set => SetProperty(ref _motDePasse, value);
        }

        public string MessageErreur
        {
            get => _messageErreur;
            set => SetProperty(ref _messageErreur, value);
        }

        public string MessageInfo
        {
            get => _messageInfo;
            set => SetProperty(ref _messageInfo, value);
        }

        public bool Occupe
        {
            get => _occupe;
            set => SetProperty(ref _occupe, value);
        }

        public bool BaseInaccessible
        {
            get => _baseInaccessible;
            set => SetProperty(ref _baseInaccessible, value);
        }

        /// <summary>Base utilisée (affichée en bas de l'écran de connexion).</summary>
        public string InfoBase
        {
            get
            {
                try { return $"Base : {AppDbContext.Settings.NomBase} sur {AppDbContext.Settings.Serveur}"; }
                catch { return "Base : configuration absente"; }
            }
        }

        public ICommand ConnexionCommand { get; }
        public ICommand ReessayerCommand { get; }

        /// <summary>Vérifie la connexion à MySQL et crée les comptes par défaut s'il n'y en a aucun.</summary>
        public async Task PreparerBase()
        {
            if (_basePrete)
                return;
            Occupe = true;
            MessageErreur = string.Empty;
            try
            {
                bool comptesCrees = await DbInitializer.InitialiserAsync();
                _basePrete = true;
                BaseInaccessible = false;
                if (comptesCrees)
                {
                    MessageInfo = "Premier démarrage : comptes créés. "
                                  + $"{DbInitializer.AdminNomUtilisateur} / {DbInitializer.AdminMotDePasse}, "
                                  + $"{DbInitializer.Caissier1NomUtilisateur} / {DbInitializer.Caissier1MotDePasse}, "
                                  + $"{DbInitializer.Caissier2NomUtilisateur} / {DbInitializer.Caissier2MotDePasse}. "
                                  + "Changez ces mots de passe.";
                }
                OnPropertyChanged(nameof(InfoBase));
            }
            catch (Exception ex)
            {
                BaseInaccessible = true;
                MessageErreur = Erreurs.Traduire(ex);
            }
            finally
            {
                Occupe = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private async Task SeConnecter()
        {
            MessageErreur = string.Empty;
            if (string.IsNullOrWhiteSpace(NomUtilisateur) || string.IsNullOrEmpty(MotDePasse))
            {
                MessageErreur = "Saisissez votre nom d'utilisateur et votre mot de passe.";
                return;
            }

            Occupe = true;
            try
            {
                Utilisateur? utilisateur = await Donnees.Avec(db =>
                    new UtilisateurService(db).Authentifier(NomUtilisateur, MotDePasse));
                if (utilisateur == null)
                {
                    MessageErreur = "Nom d'utilisateur ou mot de passe incorrect, ou compte désactivé.";
                    return;
                }

                SessionManager.Ouvrir(utilisateur);
                ConnexionReussie?.Invoke();
            }
            catch (Exception ex)
            {
                MessageErreur = Erreurs.Traduire(ex);
            }
            finally
            {
                Occupe = false;
            }
        }
    }
}
