using System.Windows;
using AgenceBus.App.ViewModels;

namespace AgenceBus.App
{
    public partial class MainWindow : Window
    {
        public string RoleUtilisateur { get; }

        public MainWindow() : this("Admin")
        {
        }

        public MainWindow(string role)
        {
            InitializeComponent();
            RoleUtilisateur = string.IsNullOrWhiteSpace(role) ? "Admin" : role;

            var mainVm = new MainViewModel();
            DataContext = mainVm;
        }

        private void Deconnexion_Click(object sender, RoutedEventArgs e)
        {
            var loginWindow = new AgenceBus.App.Views.LoginWindow();
            loginWindow.Show();
            Close();
        }
    }
}