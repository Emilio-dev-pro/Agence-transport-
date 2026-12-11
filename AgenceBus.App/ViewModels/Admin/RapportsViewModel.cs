using System;
using System.Collections.ObjectModel;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class RapportsViewModel : ViewModelBase
    {
        private DateTime? _dateDebut = DateTime.Today.AddDays(-7);
        private DateTime? _dateFin = DateTime.Today;

        public DateTime? DateDebut
        {
            get => _dateDebut;
            set => SetProperty(ref _dateDebut, value);
        }

        public DateTime? DateFin
        {
            get => _dateFin;
            set => SetProperty(ref _dateFin, value);
        }

        public ObservableCollection<object> LignesRapport { get; } = new();

        public RelayCommand GenererRapportCommand { get; }

        public RapportsViewModel()
        {
            GenererRapportCommand = new RelayCommand(_ => GenererRapport());
        }

        private void GenererRapport()
        {
            // Logique de génération du rapport entre DateDebut et DateFin
        }
    }
}