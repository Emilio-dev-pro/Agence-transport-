using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Paiement
{
    public class ClotureResumeLigneItem
    {
        public string ModePaiement { get; set; } = string.Empty;
        public int NombreOperations { get; set; }
        public decimal MontantTotal { get; set; }
    }

    public class ClotureCaisseViewModel : ViewModelBase
    {
        private decimal _montantEspecesCompte = 5000;
        private string _commentaireCloture = string.Empty;
        private string _statutCloture = "Ouverte";
        private string _messageStatut = string.Empty;

        public ClotureCaisseViewModel()
        {
            ResumeParMode = new ObservableCollection<ClotureResumeLigneItem>
            {
                new() { ModePaiement = "Espèces", NombreOperations = 1, MontantTotal = 5000 },
                new() { ModePaiement = "Mobile Money", NombreOperations = 1, MontantTotal = 6500 },
                new() { ModePaiement = "Carte bancaire", NombreOperations = 0, MontantTotal = 0 }
            };

            CloturerCaisseCommand = new RelayCommand(_ => CloturerCaisse());
            ActualiserCommand = new RelayCommand(_ => Actualiser());
        }

        public ObservableCollection<ClotureResumeLigneItem> ResumeParMode { get; }

        public decimal TotalEspecesAttendu =>
            ResumeParMode.FirstOrDefault(x => x.ModePaiement == "Espèces")?.MontantTotal ?? 0;

        public decimal TotalMobileMoney =>
            ResumeParMode.FirstOrDefault(x => x.ModePaiement == "Mobile Money")?.MontantTotal ?? 0;

        public decimal TotalCarte =>
            ResumeParMode.FirstOrDefault(x => x.ModePaiement == "Carte bancaire")?.MontantTotal ?? 0;

        public decimal TotalGeneral => ResumeParMode.Sum(x => x.MontantTotal);

        public decimal MontantEspecesCompte
        {
            get => _montantEspecesCompte;
            set
            {
                if (SetProperty(ref _montantEspecesCompte, value))
                {
                    OnPropertyChanged(nameof(EcartEspeces));
                }
            }
        }

        public decimal EcartEspeces => MontantEspecesCompte - TotalEspecesAttendu;

        public string CommentaireCloture
        {
            get => _commentaireCloture;
            set => SetProperty(ref _commentaireCloture, value);
        }

        public string StatutCloture
        {
            get => _statutCloture;
            set => SetProperty(ref _statutCloture, value);
        }

        public string MessageStatut
        {
            get => _messageStatut;
            set => SetProperty(ref _messageStatut, value);
        }

        public ICommand CloturerCaisseCommand { get; }
        public ICommand ActualiserCommand { get; }

        private void CloturerCaisse()
        {
            StatutCloture = "Clôturée";
            MessageStatut =
                $"Caisse clôturée le {DateTime.Now:dd/MM/yyyy à HH:mm} — Total : {TotalGeneral} FCFA (Écart espèces : {EcartEspeces} FCFA).";
        }

        private void Actualiser()
        {
            OnPropertyChanged(nameof(TotalEspecesAttendu));
            OnPropertyChanged(nameof(TotalMobileMoney));
            OnPropertyChanged(nameof(TotalCarte));
            OnPropertyChanged(nameof(TotalGeneral));
            OnPropertyChanged(nameof(EcartEspeces));
            MessageStatut = $"Totaux actualisés — Total général : {TotalGeneral} FCFA.";
        }
    }
}