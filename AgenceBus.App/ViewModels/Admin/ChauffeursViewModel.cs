using System.Collections.ObjectModel;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class ChauffeurLigneItem
    {
        public string NomComplet { get; set; } = string.Empty;
        public string NumeroPermis { get; set; } = string.Empty;
        public string Telephone { get; set; } = string.Empty;
        public string Statut { get; set; } = string.Empty;
    }

    public class ChauffeursViewModel : ViewModelBase
    {
        private string _nomComplet = string.Empty;
        private string _numeroPermis = string.Empty;
        private string _telephone = string.Empty;
        private string _statutSelectionne = "Disponible";
        private string _messageStatut = string.Empty;
        private ChauffeurLigneItem? _chauffeurSelectionne;

        public ChauffeursViewModel()
        {
            ChauffeursListe = new ObservableCollection<ChauffeurLigneItem>
            {
                new() { NomComplet = "Paul Kamga", NumeroPermis = "PRM-2021-8841", Telephone = "+237 670 11 22 33", Statut = "Disponible" },
                new() { NomComplet = "Jean-Marc Ndongo", NumeroPermis = "PRM-2020-4519", Telephone = "+237 695 44 55 66", Statut = "EnService" },
                new() { NomComplet = "Samuel Tchoumi", NumeroPermis = "PRM-2022-9032", Telephone = "+237 655 77 88 99", Statut = "Disponible" }
            };

            StatutsDisponibles = new ObservableCollection<string> { "Disponible", "EnService", "Indisponible" };

            AjouterChauffeurCommand = new RelayCommand(_ => AjouterChauffeur());
            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<ChauffeurLigneItem> ChauffeursListe { get; }
        public ObservableCollection<string> StatutsDisponibles { get; }

        public string NomComplet
        {
            get => _nomComplet;
            set => SetProperty(ref _nomComplet, value);
        }

        public string NumeroPermis
        {
            get => _numeroPermis;
            set => SetProperty(ref _numeroPermis, value);
        }

        public string Telephone
        {
            get => _telephone;
            set => SetProperty(ref _telephone, value);
        }

        public string StatutSelectionne
        {
            get => _statutSelectionne;
            set => SetProperty(ref _statutSelectionne, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public ChauffeurLigneItem? ChauffeurSelectionne
        {
            get => _chauffeurSelectionne;
            set => SetProperty(ref _chauffeurSelectionne, value);
        }

        public ICommand AjouterChauffeurCommand { get; }
        public ICommand ActualiserCommand { get; }

        private void AjouterChauffeur()
        {
            if (string.IsNullOrWhiteSpace(NomComplet) || string.IsNullOrWhiteSpace(NumeroPermis))
            {
                MessageStatut = "Renseignez au moins le nom complet et le numéro de permis.";
                return;
            }

            ChauffeursListe.Add(new ChauffeurLigneItem
            {
                NomComplet = NomComplet.Trim(),
                NumeroPermis = NumeroPermis.Trim().ToUpperInvariant(),
                Telephone = Telephone.Trim(),
                Statut = StatutSelectionne
            });

            NomComplet = string.Empty;
            NumeroPermis = string.Empty;
            Telephone = string.Empty;
            MessageStatut = "Chauffeur ajouté à la liste locale.";
        }

        private void Actualiser()
        {
            MessageStatut = $"Liste actualisée ({ChauffeursListe.Count} chauffeurs).";
        }
    }
}