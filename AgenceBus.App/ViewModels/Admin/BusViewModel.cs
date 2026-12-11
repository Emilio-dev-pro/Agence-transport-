using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>Flotte de bus : ajout, modification, maintenance, retrait.</summary>
    public class BusViewModel : GestionViewModel<Bus>
    {
        private string _immatriculation = string.Empty;
        private Choix<TypeBus?>? _type;
        private string _capacite = string.Empty;
        private Choix<StatutBus?>? _statut;
        private Choix<TypeBus?>? _filtreType;
        private bool _inclureRetires;

        public BusViewModel()
        {
            Types = Choix<TypeBus?>.DeEnum();
            TypesFiltre = Choix<TypeBus?>.DeEnum("Tous les types");
            StatutsBus = Choix<StatutBus?>.DeEnum();
            _filtreType = TypesFiltre[0];
            MaintenanceCommand = new AsyncCommand(BasculerMaintenance, () => Selection is { Actif: true });
            RetirerCommand = new AsyncCommand(BasculerActif, () => Selection != null);
        }

        public List<Choix<TypeBus?>> Types { get; }
        public List<Choix<TypeBus?>> TypesFiltre { get; }
        public List<Choix<StatutBus?>> StatutsBus { get; }

        public string Immatriculation { get => _immatriculation; set => SetProperty(ref _immatriculation, value); }
        public Choix<TypeBus?>? Type
        {
            get => _type;
            set
            {
                // Création : la capacité suit la classe choisie (sauf si l'administrateur l'a changée)
                if (SetProperty(ref _type, value) && !EnModification && value?.Valeur is TypeBus t
                    && (string.IsNullOrWhiteSpace(Capacite) || Capacite is "70" or "50" or "40"))
                    Capacite = CapaciteParDefaut(t).ToString();
            }
        }
        public string Capacite { get => _capacite; set => SetProperty(ref _capacite, value); }
        public Choix<StatutBus?>? Statut { get => _statut; set => SetProperty(ref _statut, value); }
        public Choix<TypeBus?>? FiltreType { get => _filtreType; set { if (SetProperty(ref _filtreType, value)) _ = Recharger(); } }
        public bool InclureRetires { get => _inclureRetires; set { if (SetProperty(ref _inclureRetires, value)) _ = Recharger(); } }

        public string LibelleMaintenance => Selection?.Statut == StatutBus.EnMaintenance ? "Remettre en service" : "Mettre en maintenance";
        public string LibelleRetrait => Selection?.Actif == false ? "Réactiver le bus" : "Retirer de la flotte";

        public ICommand MaintenanceCommand { get; }
        public ICommand RetirerCommand { get; }

        protected override string TitreCreation => "Ajouter un bus";
        protected override int IdDe(Bus b) => b.Id;
        protected override string Nom(Bus? b) => b?.Immatriculation ?? string.Empty;

        private static int CapaciteParDefaut(TypeBus t) => t switch { TypeBus.Economy => 70, TypeBus.Comfort => 50, _ => 40 };

        protected override Task<List<Bus>> Lire()
            => Donnees.Avec(db => new BusService(db).Lister(string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim(),
                FiltreType?.Valeur, null, InclureRetires));

        protected override string Resume(List<Bus> b)
            => $"{b.Count} bus · {b.Count(x => x.Actif && x.Statut == StatutBus.Disponible)} disponible(s) · "
               + $"{b.Count(x => x.Statut == StatutBus.EnMaintenance)} en maintenance · {b.Where(x => x.Actif).Sum(x => x.Capacite)} places au total";

        protected override void Remplir(Bus b)
        {
            Immatriculation = b.Immatriculation;
            _type = Types.First(t => t.Valeur == b.Type);
            OnPropertyChanged(nameof(Type));
            Capacite = b.Capacite.ToString();
            Statut = StatutsBus.First(s => s.Valeur == b.Statut);
        }

        protected override void Vider()
        {
            Immatriculation = string.Empty;
            Type = Types[0];
            Capacite = CapaciteParDefaut(TypeBus.Economy).ToString();
            Statut = StatutsBus[0];
        }

        protected override void SelectionChangee()
        {
            OnPropertyChanged(nameof(LibelleMaintenance));
            OnPropertyChanged(nameof(LibelleRetrait));
        }

        protected override async Task<int> Sauver(int? id)
        {
            if (!int.TryParse(Capacite.Trim(), out int capacite))
                throw new InvalidOperationException("La capacité doit être un nombre de places (ex. 70).");
            TypeBus type = Type?.Valeur ?? TypeBus.Economy;
            StatutBus statut = Statut?.Valeur ?? StatutBus.Disponible;
            return await Donnees.Avec(async db =>
            {
                var service = new BusService(db);
                if (id == null)
                    return (await service.Creer(Immatriculation, type, capacite, statut, Donnees.Moi)).Id;
                await service.Modifier(id.Value, Immatriculation, type, capacite, statut, Donnees.Moi);
                return id.Value;
            });
        }

        private async Task BasculerMaintenance()
        {
            if (Selection is not Bus b)
                return;
            StatutBus nouveau = b.Statut == StatutBus.EnMaintenance ? StatutBus.Disponible : StatutBus.EnMaintenance;
            await Agir(() => Donnees.Avec(db => new BusService(db).ChangerStatut(b.Id, nouveau, Donnees.Moi)),
                $"{b.Immatriculation} : {Libelles.De(nouveau).ToLowerInvariant()}.");
        }

        private async Task BasculerActif()
        {
            if (Selection is not Bus b)
                return;
            if (b.Actif && !Dialogues.Confirmer($"Retirer le bus {b.Immatriculation} de la flotte ?\nIl ne pourra plus être affecté à un voyage."))
                return;
            await Agir(() => Donnees.Avec(db => new BusService(db).ChangerEtat(b.Id, !b.Actif, Donnees.Moi)),
                b.Actif ? $"{b.Immatriculation} retiré de la flotte." : $"{b.Immatriculation} réactivé.");
        }
    }
}
