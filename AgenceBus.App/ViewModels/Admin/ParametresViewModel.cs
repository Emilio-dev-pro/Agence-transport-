using System.Windows;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class ParametresViewModel : ViewModelBase
    {
        private string _nomAgence = "AgenceBus";
        private string _telephoneAgence = string.Empty;
        private string _adresseAgence = string.Empty;
        private string _devise = "FCFA";

        public string NomAgence
        {
            get => _nomAgence;
            set => SetProperty(ref _nomAgence, value);
        }

        public string TelephoneAgence
        {
            get => _telephoneAgence;
            set => SetProperty(ref _telephoneAgence, value);
        }

        public string AdresseAgence
        {
            get => _adresseAgence;
            set => SetProperty(ref _adresseAgence, value);
        }

        public string Devise
        {
            get => _devise;
            set => SetProperty(ref _devise, value);
        }

        public RelayCommand EnregistrerParametresCommand { get; }

        public ParametresViewModel()
        {
            EnregistrerParametresCommand = new RelayCommand(_ => EnregistrerParametres());
        }

        private void EnregistrerParametres()
        {
            MessageBox.Show("Paramètres de l'agence enregistrés.", "Paramètres");
        }
    }
}