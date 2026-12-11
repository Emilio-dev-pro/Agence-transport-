using System;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels
{
    public class LoginViewModel : ViewModelBase
    {
        private string _nomUtilisateur = string.Empty;
        private string _motDePasse = string.Empty;
        private string _messageErreur = string.Empty;

        public event Action<string>? ConnexionReussie;

        public LoginViewModel()
        {
            ConnexionCommand = new RelayCommand(_ => SeConnecter());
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

        public ICommand ConnexionCommand { get; }

        private void SeConnecter()
        {
            MessageErreur = string.Empty;

            if (string.IsNullOrWhiteSpace(NomUtilisateur) || string.IsNullOrWhiteSpace(MotDePasse))
            {
                MessageErreur = "Veuillez saisir votre nom d'utilisateur et votre mot de passe.";
                return;
            }

            // Simulation temporaire tant que UtilisateurService (Membre 4) n'est pas branché :
            // "admin" -> Admin, "caissier1" -> CaissierReservation, "caissier2" -> CaissierPaiement
            string login = NomUtilisateur.Trim().ToLowerInvariant();
            string role = login switch
            {
                "admin" => "Admin",
                "caissier1" => "CaissierReservation",
                "caissier2" => "CaissierPaiement",
                _ => string.Empty
            };

            if (string.IsNullOrEmpty(role))
            {
                MessageErreur = "Identifiants incorrects. (Test : admin, caissier1 ou caissier2)";
                return;
            }

            ConnexionReussie?.Invoke(role);
        }
    }
}