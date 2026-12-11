using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>Un arrêt intermédiaire en saisie.</summary>
    public class ArretLigne : ViewModelBase
    {
        private Choix<int?>? _ville;
        private string _km = string.Empty;
        private string _minutes = string.Empty;

        public Choix<int?>? Ville { get => _ville; set => SetProperty(ref _ville, value); }
        public string Km { get => _km; set => SetProperty(ref _km, value); }
        public string Minutes { get => _minutes; set => SetProperty(ref _minutes, value); }
    }

    /// <summary>
    /// Trajets et tarifs : départ, arrivée, distance, durée, arrêts
    /// intermédiaires (dans l'ordre), et le prix par classe de bus
    /// (Economy / Comfort / Premium). Aperçu du tracé sur la carte.
    /// </summary>
    public class TrajetsViewModel : GestionViewModel<Trajet>
    {
        private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

        private Choix<int?>? _depart;
        private Choix<int?>? _arrivee;
        private string _distance = string.Empty;
        private string _duree = string.Empty;
        private string _prixEconomy = string.Empty;
        private string _prixComfort = string.Empty;
        private string _prixPremium = string.Empty;
        private List<PointTrajetDto> _apercu = new();
        private Dictionary<int, Ville> _villes = new();
        private bool _inclureInactifs = true;

        public TrajetsViewModel()
        {
            AjouterArretCommand = new RelayCommand(_ => { Arrets.Add(new ArretLigne()); MettreAJourApercu(); });
            RetirerArretCommand = new RelayCommand(p => { if (p is ArretLigne a) { Arrets.Remove(a); MettreAJourApercu(); } });
            MonterArretCommand = new RelayCommand(p => Deplacer(p as ArretLigne, -1));
            DescendreArretCommand = new RelayCommand(p => Deplacer(p as ArretLigne, 1));
            EtatCommand = new AsyncCommand(BasculerEtat, () => Selection != null);
            SupprimerCommand = new AsyncCommand(Supprimer, () => Selection != null);
            Arrets.CollectionChanged += (_, e) =>
            {
                if (e.NewItems != null)
                    foreach (ArretLigne a in e.NewItems)
                        a.PropertyChanged += (_, _) => MettreAJourApercu();
            };
        }

        public ObservableCollection<Choix<int?>> Villes { get; } = new();
        public ObservableCollection<ArretLigne> Arrets { get; } = new();

        public Choix<int?>? Depart { get => _depart; set { if (SetProperty(ref _depart, value)) MettreAJourApercu(); } }
        public Choix<int?>? Arrivee { get => _arrivee; set { if (SetProperty(ref _arrivee, value)) MettreAJourApercu(); } }
        public string Distance { get => _distance; set => SetProperty(ref _distance, value); }
        public string Duree { get => _duree; set => SetProperty(ref _duree, value); }
        public string PrixEconomy { get => _prixEconomy; set => SetProperty(ref _prixEconomy, value); }
        public string PrixComfort { get => _prixComfort; set => SetProperty(ref _prixComfort, value); }
        public string PrixPremium { get => _prixPremium; set => SetProperty(ref _prixPremium, value); }
        public List<PointTrajetDto> Apercu { get => _apercu; private set => SetProperty(ref _apercu, value); }
        public bool InclureInactifs { get => _inclureInactifs; set { if (SetProperty(ref _inclureInactifs, value)) _ = Recharger(); } }

        public string LibelleEtat => Selection?.Actif == false ? "Réactiver le trajet" : "Désactiver (plus de nouveaux voyages)";

        public ICommand AjouterArretCommand { get; }
        public ICommand RetirerArretCommand { get; }
        public ICommand MonterArretCommand { get; }
        public ICommand DescendreArretCommand { get; }
        public ICommand EtatCommand { get; }
        public ICommand SupprimerCommand { get; }

        protected override string TitreCreation => "Nouveau trajet";
        protected override int IdDe(Trajet t) => t.Id;
        protected override string Nom(Trajet? t) => t?.Libelle ?? string.Empty;

        protected override async Task ChargerReferences()
        {
            List<Ville> villes = await Donnees.Avec(db => new VilleService(db).Lister());
            _villes = villes.ToDictionary(v => v.Id);
            Villes.Clear();
            foreach (Ville v in villes)
                Villes.Add(new Choix<int?>(v.Id, v.Nom));
        }

        protected override Task<List<Trajet>> Lire()
            => Donnees.Avec(db => new TrajetService(db).ListerTrajets(string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim(), InclureInactifs));

        protected override string Resume(List<Trajet> l)
        {
            int sansTarif = l.Count(t => t.Actif && t.Tarifs.Count < 3);
            return $"{l.Count} trajet(s)" + (sansTarif > 0 ? $" · {sansTarif} trajet(s) actif(s) sans tarif pour toutes les classes" : "");
        }

        private string Prix(Trajet t, TypeBus type) => t.Tarifs.FirstOrDefault(x => x.TypeBus == type)?.Prix.ToString("0.##", Fr) ?? string.Empty;
        private Choix<int?>? ChoixVille(int id) => Villes.FirstOrDefault(v => v.Valeur == id);

        protected override void Remplir(Trajet t)
        {
            _depart = ChoixVille(t.VilleDepartId);
            _arrivee = ChoixVille(t.VilleArriveeId);
            OnPropertyChanged(nameof(Depart));
            OnPropertyChanged(nameof(Arrivee));
            Distance = t.DistanceKm.ToString("0.##", Fr);
            Duree = t.DureeMinutes.ToString();
            PrixEconomy = Prix(t, TypeBus.Economy);
            PrixComfort = Prix(t, TypeBus.Comfort);
            PrixPremium = Prix(t, TypeBus.Premium);
            Arrets.Clear();
            foreach (ArretTrajet a in t.Arrets.OrderBy(a => a.Ordre))
                Arrets.Add(new ArretLigne { Ville = ChoixVille(a.VilleId), Km = a.DistanceDepuisDepartKm.ToString("0.##", Fr), Minutes = a.MinutesDepuisDepart.ToString() });
            MettreAJourApercu();
        }

        protected override void Vider()
        {
            _depart = _arrivee = null;
            OnPropertyChanged(nameof(Depart));
            OnPropertyChanged(nameof(Arrivee));
            Distance = Duree = PrixEconomy = PrixComfort = PrixPremium = string.Empty;
            Arrets.Clear();
            MettreAJourApercu();
        }

        protected override void SelectionChangee() => OnPropertyChanged(nameof(LibelleEtat));

        private void Deplacer(ArretLigne? a, int sens)
        {
            if (a == null)
                return;
            int i = Arrets.IndexOf(a), j = i + sens;
            if (i < 0 || j < 0 || j >= Arrets.Count)
                return;
            Arrets.Move(i, j);
            MettreAJourApercu();
        }

        // Tracé départ -> arrêts -> arrivée avec les positions des villes
        private void MettreAJourApercu()
        {
            var points = new List<PointTrajetDto>();
            void Ajouter(int? id, TypePointTrajet type)
            {
                if (id is int v && _villes.TryGetValue(v, out Ville? ville))
                    points.Add(new PointTrajetDto { VilleId = ville.Id, Ville = ville.Nom, X = ville.PosX, Y = ville.PosY, Type = type });
            }
            Ajouter(Depart?.Valeur, TypePointTrajet.Depart);
            foreach (ArretLigne a in Arrets)
                Ajouter(a.Ville?.Valeur, TypePointTrajet.Arret);
            Ajouter(Arrivee?.Valeur, TypePointTrajet.Arrivee);
            Apercu = points;
        }

        private static decimal Decimal(string texte, string champ)
            => decimal.TryParse(texte.Trim().Replace(" ", "").Replace('.', ','), NumberStyles.Number, Fr, out decimal d)
                ? d : throw new InvalidOperationException($"{champ} : nombre invalide.");

        private static decimal? PrixOuNull(string texte, TypeBus type)
            => string.IsNullOrWhiteSpace(texte) ? null : Decimal(texte, $"Prix {type}");

        protected override async Task<int> Sauver(int? id)
        {
            int dep = Depart?.Valeur ?? throw new InvalidOperationException("Choisissez la ville de départ.");
            int arr = Arrivee?.Valeur ?? throw new InvalidOperationException("Choisissez la ville d'arrivée.");
            decimal km = Decimal(Distance, "Distance");
            if (!int.TryParse(Duree.Trim(), out int minutes))
                throw new InvalidOperationException("Durée : nombre de minutes (ex. 240 pour 4 h).");

            var arrets = new List<ArretSaisie>();
            foreach (ArretLigne a in Arrets)
            {
                int ville = a.Ville?.Valeur ?? throw new InvalidOperationException("Choisissez la ville de chaque arrêt (ou retirez l'arrêt vide).");
                if (!int.TryParse(a.Minutes.Trim(), out int m))
                    throw new InvalidOperationException($"Arrêt {a.Ville.Libelle} : minutes depuis le départ invalides.");
                arrets.Add(new ArretSaisie { VilleId = ville, DistanceDepuisDepartKm = Decimal(a.Km, $"Arrêt {a.Ville.Libelle} (km)"), MinutesDepuisDepart = m });
            }

            var grille = new Dictionary<TypeBus, decimal?>
            {
                [TypeBus.Economy] = PrixOuNull(PrixEconomy, TypeBus.Economy),
                [TypeBus.Comfort] = PrixOuNull(PrixComfort, TypeBus.Comfort),
                [TypeBus.Premium] = PrixOuNull(PrixPremium, TypeBus.Premium)
            };

            int trajetId = await Donnees.Avec(async db =>
            {
                var service = new TrajetService(db);
                return id == null
                    ? (await service.CreerTrajet(dep, arr, km, minutes, arrets, Donnees.Moi)).Id
                    : (await service.ModifierTrajet(id.Value, dep, arr, km, minutes, arrets, Donnees.Moi)).Id;
            });
            await Donnees.Avec(db => new TarifService(db).DefinirGrille(trajetId, grille, Donnees.Moi));
            return trajetId;
        }

        private async Task BasculerEtat()
        {
            if (Selection is not Trajet t)
                return;
            await Agir(() => Donnees.Avec(db => new TrajetService(db).ChangerEtat(t.Id, !t.Actif, Donnees.Moi)),
                t.Actif ? $"{t.Libelle} désactivé." : $"{t.Libelle} réactivé.");
        }

        private async Task Supprimer()
        {
            if (Selection is not Trajet t || !Dialogues.Confirmer($"Supprimer le trajet {t.Libelle} et ses tarifs ?"))
                return;
            await Agir(() => Donnees.Avec(db => new TrajetService(db).SupprimerTrajet(t.Id, Donnees.Moi)), $"{t.Libelle} supprimé.");
        }
    }
}
