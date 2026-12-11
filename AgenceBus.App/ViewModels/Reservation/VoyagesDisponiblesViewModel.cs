using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Reservation
{
    /// <summary>
    /// Voyages ouverts à la vente (planifiés, départ futur, places libres),
    /// mis à jour toutes les 5 s. "Réserver" ouvre la réservation sur ce voyage.
    /// </summary>
    public class VoyagesDisponiblesViewModel : EcranViewModel
    {
        private Choix<int?>? _villeDepart;
        private Choix<int?>? _villeArrivee;
        private DateTime? _du = DateTime.Today;
        private DateTime? _au = DateTime.Today.AddDays(7);
        private Choix<TypeBus?>? _classe;
        private string _recherche = string.Empty;
        private VoyageListItemDto? _voyageSelectionne;
        private string _messageStatut = string.Empty;
        private bool _pret;

        public VoyagesDisponiblesViewModel()
        {
            Classes = Choix<TypeBus?>.DeEnum("Toutes les classes");
            _classe = Classes[0];
            ActualiserCommand = new AsyncCommand(ChargerVoyages);
            ReserverCommand = new RelayCommand(_ => Reserver(), _ => VoyageSelectionne != null);
            ListePassagersCommand = new AsyncCommand(ListePassagers, () => VoyageSelectionne != null);
        }

        public ObservableCollection<Choix<int?>> Villes { get; } = new();
        public List<Choix<TypeBus?>> Classes { get; }
        public ObservableCollection<VoyageListItemDto> VoyagesListe { get; } = new();

        public Choix<int?>? VilleDepart { get => _villeDepart; set { if (SetProperty(ref _villeDepart, value)) _ = Recharger(); } }
        public Choix<int?>? VilleArrivee { get => _villeArrivee; set { if (SetProperty(ref _villeArrivee, value)) _ = Recharger(); } }
        public DateTime? Du { get => _du; set { if (SetProperty(ref _du, value)) _ = Recharger(); } }
        public DateTime? Au { get => _au; set { if (SetProperty(ref _au, value)) _ = Recharger(); } }
        public Choix<TypeBus?>? Classe { get => _classe; set { if (SetProperty(ref _classe, value)) _ = Recharger(); } }
        public string Recherche { get => _recherche; set { if (SetProperty(ref _recherche, value)) _ = Recharger(); } }

        public VoyageListItemDto? VoyageSelectionne
        {
            get => _voyageSelectionne;
            set => SetProperty(ref _voyageSelectionne, value);
        }

        public string MessageStatut { get => _messageStatut; private set => SetProperty(ref _messageStatut, value); }

        public ICommand ActualiserCommand { get; }
        public ICommand ReserverCommand { get; }
        public ICommand ListePassagersCommand { get; }

        public override async Task Charger()
        {
            await Lecture(async () =>
            {
                List<Ville> villes = await Donnees.Avec(db => new VilleService(db).Lister());
                Villes.Clear();
                Villes.Add(new Choix<int?>(null, "Toutes"));
                foreach (Ville v in villes)
                    Villes.Add(new Choix<int?>(v.Id, v.Nom));
                _villeDepart = Villes[0];
                _villeArrivee = Villes[0];
                OnPropertyChanged(nameof(VilleDepart));
                OnPropertyChanged(nameof(VilleArrivee));
            });
            _pret = true;
            await ChargerVoyages();
            ActiverRafraichissement();
        }

        private async Task Recharger()
        {
            if (_pret)
                await ChargerVoyages();
        }

        private async Task<List<VoyageListItemDto>> Lire()
            => await Donnees.Avec(db => new VoyageService(db).ListerVoyages(new VoyageFilter
            {
                SeulementReservables = true,
                VilleDepartId = VilleDepart?.Valeur,
                VilleArriveeId = VilleArrivee?.Valeur,
                DepartDu = Du,
                DepartAu = Au,
                TypeBus = Classe?.Valeur,
                Recherche = string.IsNullOrWhiteSpace(Recherche) ? null : Recherche
            }));

        private readonly Serie _serie = new();

        private Task ChargerVoyages() => _serie.Lancer(() => Lecture(async () => Afficher(await Lire())));

        protected override async Task Rafraichir() => Afficher(await Lire());

        private void Afficher(List<VoyageListItemDto> voyages)
        {
            int? garde = VoyageSelectionne?.Id;
            VoyagesListe.Clear();
            foreach (VoyageListItemDto v in voyages)
                VoyagesListe.Add(v);
            VoyageSelectionne = VoyagesListe.FirstOrDefault(v => v.Id == garde);
            MessageStatut = $"{voyages.Count} voyage(s) en vente - mis à jour à {DateTime.Now:HH:mm:ss}";
        }

        private void Reserver()
        {
            if (VoyageSelectionne != null)
                MainViewModel.Courant?.Naviguer("NouvelleReservation", VoyageSelectionne.Id);
        }

        private async Task ListePassagers()
        {
            if (VoyageSelectionne == null)
                return;
            int id = VoyageSelectionne.Id;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => new DocumentService(db).GenererManifeste(id))))
                Pdf.Ouvrir(pdf, $"Passagers-voyage-{id}");
        }
    }
}
