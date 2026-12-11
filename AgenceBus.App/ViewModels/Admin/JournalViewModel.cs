using System.Collections.ObjectModel;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class JournalViewModel : ViewModelBase
    {
        private string _filtreAction = string.Empty;

        public string FiltreAction
        {
            get => _filtreAction;
            set => SetProperty(ref _filtreAction, value);
        }

        public ObservableCollection<object> EntreesJournal { get; } = new();

        public RelayCommand ActualiserJournalCommand { get; }

        public JournalViewModel()
        {
            ActualiserJournalCommand = new RelayCommand(_ => ActualiserJournal());
        }

        private void ActualiserJournal()
        {
            // Logique de chargement des entrées du journal d'activité
        }
    }
}