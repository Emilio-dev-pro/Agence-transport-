using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>Une barre du graphique "recettes du mois par trajet".</summary>
    public record BarreRecette(string Libelle, decimal Total, double Largeur, string Texte);

    /// <summary>Tableau de bord de l'administrateur, mis à jour toutes les 5 s.</summary>
    public class DashboardViewModel : EcranViewModel
    {
        private DashboardStatsDto? _stats;
        private string _messageStatut = string.Empty;
        private VoyageListItemDto? _departSelectionne;

        public DashboardViewModel()
        {
            ActualiserCommand = new AsyncCommand(ChargerStats);
            OuvrirVoyagesCommand = new RelayCommand(_ => MainViewModel.Courant?.Naviguer("Voyages"));
        }

        public ObservableCollection<VoyageListItemDto> ProchainsDeparts { get; } = new();
        public ObservableCollection<VoyageListItemDto> VoyagesDuJour { get; } = new();
        public ObservableCollection<BarreRecette> RecettesParTrajet { get; } = new();
        public ObservableCollection<BarreRecette> RecettesParCaissier { get; } = new();

        public int NbVoyagesJour => _stats?.VoyagesDuJour.Count ?? 0;
        public int NbVoyagesEnCours => _stats?.NbVoyagesEnCours ?? 0;
        public string TauxOccupation => $"{_stats?.TauxOccupationMoyenJour ?? 0:0.#} %";
        public int NbReservationsJour => _stats?.NbReservationsJour ?? 0;
        public int NbReservationsEnAttente => _stats?.NbReservationsEnAttente ?? 0;
        public decimal MontantEnAttente => _stats?.MontantEnAttente ?? 0;
        public int NbPaiementsJour => _stats?.NbPaiementsJour ?? 0;
        public decimal RecettesJour => _stats?.RecettesJour ?? 0;
        public decimal RecettesMois => _stats?.RecettesMois ?? 0;
        public string Date => DateTime.Now.ToString("dddd dd MMMM yyyy");

        public VoyageListItemDto? DepartSelectionne { get => _departSelectionne; set => SetProperty(ref _departSelectionne, value); }
        public string MessageStatut { get => _messageStatut; private set => SetProperty(ref _messageStatut, value); }

        public ICommand ActualiserCommand { get; }
        public ICommand OuvrirVoyagesCommand { get; }

        public override async Task Charger()
        {
            await ChargerStats();
            ActiverRafraichissement();
        }

        private Task<DashboardStatsDto> Lire() => Donnees.Avec(db => new RapportService(db).ObtenirTableauDeBord());

        private async Task ChargerStats() => await Lecture(async () => Afficher(await Lire()));

        protected override async Task Rafraichir() => Afficher(await Lire());

        private void Afficher(DashboardStatsDto s)
        {
            _stats = s;
            Remplacer(ProchainsDeparts, s.ProchainsDeparts);
            Remplacer(VoyagesDuJour, s.VoyagesDuJour);

            Barres(RecettesParTrajet, s.RecettesMoisParTrajet, 6);
            Barres(RecettesParCaissier, s.RecettesMoisParCaissier, 4);

            foreach (string p in new[] { nameof(NbVoyagesJour), nameof(NbVoyagesEnCours), nameof(TauxOccupation), nameof(NbReservationsJour),
                         nameof(NbReservationsEnAttente), nameof(MontantEnAttente), nameof(NbPaiementsJour), nameof(RecettesJour), nameof(RecettesMois), nameof(Date) })
                OnPropertyChanged(p);
            MessageStatut = $"Mis à jour à {DateTime.Now:HH:mm:ss}";
        }

        private static void Barres(ObservableCollection<BarreRecette> cible, System.Collections.Generic.List<RecetteLigneDto> lignes, int nombre)
        {
            cible.Clear();
            decimal max = lignes.Count == 0 ? 0 : lignes.Max(r => r.Total);
            foreach (RecetteLigneDto r in lignes.OrderByDescending(r => r.Total).Take(nombre))
                cible.Add(new BarreRecette(r.Libelle, r.Total, max == 0 ? 0 : (double)(r.Total / max) * 380,
                    $"{Libelles.Montant(r.Total)} ({r.NbPaiements})"));
        }

        private static void Remplacer<T>(ObservableCollection<T> cible, System.Collections.Generic.IEnumerable<T> source)
        {
            cible.Clear();
            foreach (T x in source)
                cible.Add(x);
        }
    }
}
