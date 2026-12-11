using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>
    /// Rapports : recettes sur une période (par jour, trajet ou caissier),
    /// et clôtures de caisse d'une journée (une par caissier paiement, PDF).
    /// </summary>
    public class RapportsViewModel : EcranViewModel
    {
        private DateTime? _dateDebut = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        private DateTime? _dateFin = DateTime.Today;
        private Choix<RegroupementRecettes?>? _regroupement;
        private DateTime? _jourCloture = DateTime.Today;
        private ClotureCaisseDto? _clotureSelectionnee;
        private string _totaux = string.Empty;
        private bool _pret;

        public RapportsViewModel()
        {
            Regroupements = new List<Choix<RegroupementRecettes?>>
            {
                new(RegroupementRecettes.Jour, "Par jour"),
                new(RegroupementRecettes.Trajet, "Par trajet"),
                new(RegroupementRecettes.Caissier, "Par caissier")
            };
            _regroupement = Regroupements[0];
            GenererRapportCommand = new AsyncCommand(ChargerRecettes);
            ImprimerClotureCommand = new AsyncCommand(ImprimerCloture, () => ClotureSelectionnee != null);
        }

        public List<Choix<RegroupementRecettes?>> Regroupements { get; }
        public ObservableCollection<RecetteLigneDto> LignesRapport { get; } = new();
        public ObservableCollection<ClotureCaisseDto> Clotures { get; } = new();

        public DateTime? DateDebut { get => _dateDebut; set { if (SetProperty(ref _dateDebut, value)) _ = Recharger(); } }
        public DateTime? DateFin { get => _dateFin; set { if (SetProperty(ref _dateFin, value)) _ = Recharger(); } }
        public Choix<RegroupementRecettes?>? Regroupement { get => _regroupement; set { if (SetProperty(ref _regroupement, value)) _ = Recharger(); } }
        public DateTime? JourCloture { get => _jourCloture; set { if (SetProperty(ref _jourCloture, value)) _ = ChargerClotures(); } }
        public ClotureCaisseDto? ClotureSelectionnee { get => _clotureSelectionnee; set => SetProperty(ref _clotureSelectionnee, value); }
        public string Totaux { get => _totaux; private set => SetProperty(ref _totaux, value); }

        public ICommand GenererRapportCommand { get; }
        public ICommand ImprimerClotureCommand { get; }

        public override async Task Charger()
        {
            _pret = true;
            await ChargerRecettes();
            await ChargerClotures();
        }

        private async Task Recharger()
        {
            if (_pret)
                await ChargerRecettes();
        }

        private readonly Serie _serieRecettes = new();
        private readonly Serie _serieClotures = new();

        private Task ChargerRecettes() => _serieRecettes.Lancer(ChargerRecettesMaintenant);
        private Task ChargerClotures() => _serieClotures.Lancer(ChargerCloturesMaintenant);

        private async Task ChargerRecettesMaintenant()
        {
            DateTime du = (DateDebut ?? DateTime.Today).Date, au = (DateFin ?? DateTime.Today).Date;
            RegroupementRecettes regroupement = Regroupement?.Valeur ?? RegroupementRecettes.Jour;
            await Lecture(async () =>
            {
                if (au < du)
                    throw new InvalidOperationException("La date de fin est avant la date de début.");
                List<RecetteLigneDto> lignes = await Donnees.Avec(db => new RapportService(db).ObtenirRecettes(du, au, regroupement));
                LignesRapport.Clear();
                foreach (RecetteLigneDto l in lignes)
                    LignesRapport.Add(l);
                Totaux = $"Total du {du:dd/MM/yyyy} au {au:dd/MM/yyyy} : {Libelles.Montant(lignes.Sum(l => l.Total))} "
                         + $"({lignes.Sum(l => l.NbPaiements)} paiement(s) - espèces {Libelles.Montant(lignes.Sum(l => l.TotalEspeces))}, "
                         + $"Mobile Money {Libelles.Montant(lignes.Sum(l => l.TotalMobileMoney))})";
            });
        }

        private async Task ChargerCloturesMaintenant()
        {
            DateTime jour = (JourCloture ?? DateTime.Today).Date;
            await Lecture(async () =>
            {
                List<ClotureCaisseDto> clotures = await Donnees.Avec(db => new RapportService(db).ObtenirCloturesDuJour(jour));
                Clotures.Clear();
                foreach (ClotureCaisseDto c in clotures)
                    Clotures.Add(c);
                ClotureSelectionnee = Clotures.FirstOrDefault();
            });
        }

        private async Task ImprimerCloture()
        {
            ClotureCaisseDto? c = ClotureSelectionnee;
            if (c == null)
                return;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => new DocumentService(db).GenererClotureCaisse(c.UtilisateurId, c.Date))))
                Pdf.Ouvrir(pdf, $"Cloture-{c.Caissier}-{c.Date:yyyyMMdd}");
        }
    }
}
