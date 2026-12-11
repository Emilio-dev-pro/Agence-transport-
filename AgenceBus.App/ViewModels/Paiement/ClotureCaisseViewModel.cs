using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Paiement
{
    /// <summary>
    /// Clôture de caisse du caissier connecté : paiements du jour, totaux
    /// espèces / Mobile Money, écart avec les espèces comptées, PDF signé.
    /// </summary>
    public class ClotureCaisseViewModel : EcranViewModel
    {
        private DateTime? _date = DateTime.Today;
        private ClotureCaisseDto? _cloture;
        private string _especesComptees = string.Empty;
        private string _messageStatut = string.Empty;

        public ClotureCaisseViewModel()
        {
            ActualiserCommand = new AsyncCommand(ChargerCloture);
            CloturerCaisseCommand = new AsyncCommand(ImprimerCloture, () => _cloture != null);
        }

        public ObservableCollection<ClotureLigneDto> Paiements { get; } = new();

        public DateTime? Date { get => _date; set { if (SetProperty(ref _date, value)) _ = ChargerCloture(); } }

        public decimal TotalGeneral => _cloture?.Total ?? 0;
        public decimal TotalEspeces => _cloture?.TotalEspeces ?? 0;
        public decimal TotalMobileMoney => _cloture?.TotalMobileMoney ?? 0;
        public int NbPaiements => _cloture?.NbPaiements ?? 0;

        public string EspecesComptees
        {
            get => _especesComptees;
            set
            {
                if (SetProperty(ref _especesComptees, value))
                    OnPropertyChanged(nameof(Ecart));
            }
        }

        /// <summary>Écart entre les espèces comptées dans le tiroir et les espèces encaissées (informatif).</summary>
        public string Ecart
        {
            get
            {
                if (string.IsNullOrWhiteSpace(EspecesComptees))
                    return "Saisissez les espèces comptées";
                if (!decimal.TryParse(EspecesComptees.Replace(" ", ""), NumberStyles.Number, CultureInfo.GetCultureInfo("fr-FR"), out decimal compte))
                    return "Montant invalide";
                decimal ecart = compte - TotalEspeces;
                return ecart == 0 ? "Caisse juste (0 FCFA)"
                    : ecart > 0 ? $"Excédent : {Libelles.Montant(ecart)}"
                    : $"Manque : {Libelles.Montant(-ecart)}";
            }
        }

        public string MessageStatut { get => _messageStatut; private set => SetProperty(ref _messageStatut, value); }

        public ICommand ActualiserCommand { get; }
        public ICommand CloturerCaisseCommand { get; }

        public override async Task Charger()
        {
            await ChargerCloture();
            ActiverRafraichissement(15);
        }

        protected override async Task Rafraichir() => Afficher(await Lire());

        private Task<ClotureCaisseDto> Lire()
        {
            DateTime jour = (Date ?? DateTime.Today).Date;
            return Donnees.Avec(db => new RapportService(db).ObtenirClotureCaisse(Donnees.Moi, jour));
        }

        private readonly Serie _serie = new();

        private Task ChargerCloture() => _serie.Lancer(() => Lecture(async () => Afficher(await Lire())));

        private void Afficher(ClotureCaisseDto cloture)
        {
            _cloture = cloture;
            Paiements.Clear();
            foreach (ClotureLigneDto l in cloture.Lignes)
                Paiements.Add(l);
            OnPropertyChanged(nameof(TotalGeneral));
            OnPropertyChanged(nameof(TotalEspeces));
            OnPropertyChanged(nameof(TotalMobileMoney));
            OnPropertyChanged(nameof(NbPaiements));
            OnPropertyChanged(nameof(Ecart));
            MessageStatut = $"{cloture.Caissier} - {cloture.Date:dddd dd MMMM yyyy} - {cloture.NbPaiements} paiement(s)";
        }

        private async Task ImprimerCloture()
        {
            DateTime jour = (Date ?? DateTime.Today).Date;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => new DocumentService(db).GenererClotureCaisse(Donnees.Moi, jour))))
                Pdf.Ouvrir(pdf, $"Cloture-{jour:yyyyMMdd}");
        }
    }
}
