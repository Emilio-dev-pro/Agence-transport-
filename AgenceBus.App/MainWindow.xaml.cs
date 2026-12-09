using System.Windows;
using AgenceBus.App.ViewModels;
using System.Text;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace AgenceBus.App
{
    public partial class MainWindow : Window
    {
        public MainWindow(string nomUtilisateur = "admin", string role = "Admin")
        {
            InitializeComponent();
            DataContext = new MainViewModel(nomUtilisateur, role);
        }
    }
}