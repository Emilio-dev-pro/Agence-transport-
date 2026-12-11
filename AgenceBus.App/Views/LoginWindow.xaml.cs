using System.Windows;
using System.Windows.Controls;
using AgenceBus.App.ViewModels;

namespace AgenceBus.App.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();

            var viewModel = new LoginViewModel();
            viewModel.ConnexionReussie += OnConnexionReussie;
            DataContext = viewModel;

            Loaded += async (_, _) =>
            {
                NomBox.Focus();
                await viewModel.PreparerBase();
            };
        }

        private void OnConnexionReussie()
        {
            var mainWindow = new MainWindow();
            Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            Close();
        }

        private void MotDePasseBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is LoginViewModel vm && sender is PasswordBox pb)
            {
                vm.MotDePasse = pb.Password;
            }
        }
    }
}
