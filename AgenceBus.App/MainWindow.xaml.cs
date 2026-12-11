using System.Windows;
using AgenceBus.App.ViewModels;
using AgenceBus.App.Views;

namespace AgenceBus.App
{
    public partial class MainWindow : Window
    {
        private bool _deconnexion;

        /// <summary>Ouvre la fenêtre pour l'utilisateur de la session (SessionManager).</summary>
        public MainWindow()
        {
            InitializeComponent();

            var mainVm = new MainViewModel();
            mainVm.DemandeDeconnexion += SeDeconnecter;
            DataContext = mainVm;

            // Fermer la fenêtre avec la croix = quitter l'application
            Closed += (_, _) =>
            {
                if (!_deconnexion)
                    Application.Current.Shutdown();
            };
        }

        private void SeDeconnecter()
        {
            // Ouvrir l'écran de connexion AVANT de fermer cette fenêtre,
            // sinon l'application s'arrête (plus aucune fenêtre ouverte).
            _deconnexion = true;
            var login = new LoginWindow();
            Application.Current.MainWindow = login;
            login.Show();
            Close();
        }
    }
}
