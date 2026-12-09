using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class ProchainDepartItem
    {
        public string Trajet { get; set; } = string.Empty;
        public string Heure { get; set; } = string.Empty;
        public string Bus { get; set; } = string.Empty;
        public string Statut { get; set; } = string.Empty;
    }

    public class DashboardViewModel : ViewModelBase
    {
        private int _busDisponiblesCount = 2;
        private int _voyagesProgrammesCount = 3;
        private int _chauffeursDisponiblesCount = 2;
        private int _reservationsJourCount = 24;
        private string _messageStatut = "Données d'aperçu chargées.";

        public DashboardViewModel()
        {
            ProchainsDeparts = new ObservableCollection<ProchainDepartItem>
            {
                new() { Trajet = "Yaoundé → Douala", Heure = "07:30", Bus = "CE-204-CD", Statut = "Programmé" },
                new() { Trajet = "Yaoundé → Bafoussam", Heure = "09:00", Bus = "LT-101-AB", Statut = "Programmé" },
                new() { Trajet = "Douala → Bafoussam", Heure = "11:00", Bus = "LT-309-EF", Statut = "EnCours" }
            };

            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<ProchainDepartItem> ProchainsDeparts { get; }

        public int BusDisponiblesCount
        {
            get => _busDisponiblesCount;
            set => SetProperty(ref _busDisponiblesCount, value);
        }

        public int VoyagesProgrammesCount
        {
            get => _voyagesProgrammesCount;
            set => SetProperty(ref _voyagesProgrammesCount, value);
        }

        public int ChauffeursDisponiblesCount
        {
            get => _chauffeursDisponiblesCount;
            set => SetProperty(ref _chauffeursDisponiblesCount, value);
        }

        public int ReservationsJourCount
        {
            get => _reservationsJourCount;
            set => SetProperty(ref _reservationsJourCount, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public ICommand ActualiserCommand { get; }

        private void Actualiser()
        {
            MessageStatut = $"Tableau de bord mis à jour à {DateTime.Now:HH:mm:ss}.";
        }
    }
}