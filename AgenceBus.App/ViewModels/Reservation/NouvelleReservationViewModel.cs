using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Controls;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Reservation
{
    /// <summary>Un passager à saisir : une ligne par siège choisi.</summary>
    public class PassagerSaisie : ViewModelBase
    {
        private string _nom = string.Empty;
        private string _telephone = string.Empty;
        private string _cni = string.Empty;

        public int Siege { get; init; }
        public string Nom { get => _nom; set => SetProperty(ref _nom, value); }
        public string Telephone { get => _telephone; set => SetProperty(ref _telephone, value); }
        public string Cni { get => _cni; set => SetProperty(ref _cni, value); }
    }

    /// <summary>
    /// Nouvelle réservation (caissier 1) :
    ///   1. trajet (départ, arrivée), date et classe -> voyages réservables
    ///      avec leur bus, leur prix (selon la classe du bus) et leurs places libres ;
    ///   2. plan des sièges du voyage choisi (mis à jour toutes les 5 s) ;
    ///   3. client et un passager par siège ; le total est calculé ;
    ///   4. validation -> réservation + facture PDF ouverte.
    /// </summary>
    public class NouvelleReservationViewModel : EcranViewModel
    {
        private readonly int? _voyageDemande;
        private Choix<int?>? _villeDepart;
        private Choix<int?>? _villeArrivee;
        private DateTime? _date = DateTime.Today;
        private Choix<TypeBus?>? _classe;
        private VoyageListItemDto? _voyageSelectionne;
        private string _tarifsTrajet = string.Empty;
        private string _clientNom = string.Empty;
        private string _clientTelephone = string.Empty;
        private string _clientCni = string.Empty;
        private bool _clientVoyage = true;
        private bool _chargementFiltres;

        public NouvelleReservationViewModel(int? voyageId = null)
        {
            _voyageDemande = voyageId;
            Classes = Choix<TypeBus?>.DeEnum("Toutes les classes");
            _classe = Classes[0];

            RechercherCommand = new AsyncCommand(ChargerVoyages);
            SiegeCliqueCommand = new RelayCommand(p => BasculerSiege(p is int n ? n : 0));
            ValiderCommand = new AsyncCommand(Valider, () => VoyageSelectionne != null && Passagers.Count > 0 && !Occupe);
            EffacerCommand = new RelayCommand(_ => EffacerSaisie());
            InverserCommand = new AsyncCommand(InverserTrajet);
            Passagers.CollectionChanged += (_, _) => NotifierTotal();
        }

        // ---------- Étape 1 : recherche du voyage ----------
        public ObservableCollection<Choix<int?>> Villes { get; } = new();
        public List<Choix<TypeBus?>> Classes { get; }
        public ObservableCollection<VoyageListItemDto> Voyages { get; } = new();

        public Choix<int?>? VilleDepart { get => _villeDepart; set { if (SetProperty(ref _villeDepart, value)) _ = FiltreChange(); } }
        public Choix<int?>? VilleArrivee { get => _villeArrivee; set { if (SetProperty(ref _villeArrivee, value)) _ = FiltreChange(); } }
        public DateTime? Date { get => _date; set { if (SetProperty(ref _date, value)) _ = FiltreChange(); } }
        public Choix<TypeBus?>? Classe { get => _classe; set { if (SetProperty(ref _classe, value)) _ = FiltreChange(); } }

        /// <summary>Prix du trajet choisi pour chaque classe de bus.</summary>
        public string TarifsTrajet { get => _tarifsTrajet; private set => SetProperty(ref _tarifsTrajet, value); }

        public string ResumeRecherche => Voyages.Count == 0
            ? "Aucun voyage réservable pour ces critères."
            : $"{Voyages.Count} voyage(s) réservable(s) - cliquez sur un voyage pour voir ses places.";

        public VoyageListItemDto? VoyageSelectionne
        {
            get => _voyageSelectionne;
            set
            {
                if (EnRemplacement)
                    return;
                int? ancien = _voyageSelectionne?.Id;
                if (!SetProperty(ref _voyageSelectionne, value))
                    return;
                OnPropertyChanged(nameof(AVoyage));
                NotifierTotal();
                if (value?.Id != ancien)
                {
                    Plan.Vider();
                    Passagers.Clear();
                    _ = ChargerPlan();
                }
            }
        }

        public bool AVoyage => VoyageSelectionne != null;

        // ---------- Étape 2 : sièges ----------
        public PlanSieges Plan { get; } = new();
        public ICommand SiegeCliqueCommand { get; }

        // ---------- Étape 3 : client et passagers ----------
        public string ClientNom { get => _clientNom; set { if (SetProperty(ref _clientNom, value)) CopierClient(); } }
        public string ClientTelephone { get => _clientTelephone; set { if (SetProperty(ref _clientTelephone, value)) CopierClient(); } }
        public string ClientCni { get => _clientCni; set { if (SetProperty(ref _clientCni, value)) CopierClient(); } }

        /// <summary>Le client est aussi le premier passager (ses informations sont recopiées).</summary>
        public bool ClientVoyage { get => _clientVoyage; set { if (SetProperty(ref _clientVoyage, value)) CopierClient(); } }

        public ObservableCollection<PassagerSaisie> Passagers { get; } = new();

        public decimal Total => (VoyageSelectionne?.PrixUnitaire ?? 0) * Passagers.Count;
        public string ResumeTotal => VoyageSelectionne == null
            ? "Choisissez un voyage puis des sièges."
            : Passagers.Count == 0
                ? $"Prix du billet : {Libelles.Montant(VoyageSelectionne.PrixUnitaire)} ({VoyageSelectionne.TypeBus}). Cliquez sur les sièges libres du plan."
                : $"{Passagers.Count} passager(s) x {Libelles.Montant(VoyageSelectionne.PrixUnitaire)} = {Libelles.Montant(Total)}";

        public ICommand RechercherCommand { get; }
        public ICommand ValiderCommand { get; }
        public ICommand EffacerCommand { get; }
        public ICommand InverserCommand { get; }

        public override async Task Charger()
        {
            await Lecture(async () =>
            {
                List<Ville> villes = await Donnees.Avec(db => new VilleService(db).Lister());
                _chargementFiltres = true;
                Villes.Clear();
                Villes.Add(new Choix<int?>(null, "Toutes"));
                foreach (Ville v in villes)
                    Villes.Add(new Choix<int?>(v.Id, v.Nom));
                VilleDepart = Villes[0];
                VilleArrivee = Villes[0];

                if (_voyageDemande != null)
                {
                    // Venu de "Voyages disponibles" : on présélectionne ce voyage
                    Voyage? v = await Donnees.Avec(db => new VoyageService(db).ObtenirVoyage(_voyageDemande.Value));
                    if (v != null)
                    {
                        VilleDepart = Villes.FirstOrDefault(c => c.Valeur == v.Trajet.VilleDepartId);
                        VilleArrivee = Villes.FirstOrDefault(c => c.Valeur == v.Trajet.VilleArriveeId);
                        Date = v.DateHeureDepart.Date;
                    }
                }
                _chargementFiltres = false;
            });
            await ChargerVoyages();
            if (_voyageDemande != null)
                VoyageSelectionne = Voyages.FirstOrDefault(v => v.Id == _voyageDemande);
            ActiverRafraichissement();
        }

        private async Task FiltreChange()
        {
            if (!_chargementFiltres)
                await ChargerVoyages();
        }

        private async Task InverserTrajet()
        {
            _chargementFiltres = true;
            (VilleDepart, VilleArrivee) = (VilleArrivee, VilleDepart);
            _chargementFiltres = false;
            await ChargerVoyages();
        }

        private VoyageFilter Filtre() => new()
        {
            SeulementReservables = true,
            VilleDepartId = VilleDepart?.Valeur,
            VilleArriveeId = VilleArrivee?.Valeur,
            DepartDu = Date,
            DepartAu = Date,
            TypeBus = Classe?.Valeur
        };

        private readonly Serie _serieVoyages = new();

        private Task ChargerVoyages() => _serieVoyages.Lancer(ChargerVoyagesMaintenant);

        private async Task ChargerVoyagesMaintenant()
        {
            int? garde = VoyageSelectionne?.Id;
            await Lecture(async () =>
            {
                (List<VoyageListItemDto> voyages, string tarifs) = await Donnees.Avec(async db =>
                {
                    var liste = await new VoyageService(db).ListerVoyages(Filtre());
                    return (liste, await LireTarifs(db));
                });
                Remplacer(voyages);
                TarifsTrajet = tarifs;
            });
            VoyageSelectionne = Voyages.FirstOrDefault(v => v.Id == garde);
            OnPropertyChanged(nameof(ResumeRecherche));
        }

        // "Douala -> Yaoundé : Economy 5 000 FCFA · Comfort 10 000 FCFA · Premium 20 000 FCFA"
        private async Task<string> LireTarifs(Core.Data.AppDbContext db)
        {
            if (VilleDepart?.Valeur == null || VilleArrivee?.Valeur == null)
                return "Choisissez la ville de départ et la ville d'arrivée pour voir les prix par classe.";

            List<Trajet> trajets = await new TrajetService(db).ListerTrajets(inclureInactifs: false);
            Trajet? trajet = trajets.FirstOrDefault(t => t.VilleDepartId == VilleDepart.Valeur && t.VilleArriveeId == VilleArrivee.Valeur);
            if (trajet == null)
                return "Aucun trajet direct entre ces deux villes.";

            Dictionary<TypeBus, decimal?> grille = await new TarifService(db).ObtenirGrille(trajet.Id);
            string prix = string.Join("   ·   ", grille.Select(g => $"{g.Key} : " + (g.Value is decimal d ? Libelles.Montant(d) : "pas de tarif")));
            return $"Prix {trajet.Libelle} ({Libelles.Duree(trajet.DureeMinutes)}) :   {prix}";
        }

        private void Remplacer(List<VoyageListItemDto> voyages)
        {
            // Le voyage choisi et les passagers saisis sont conservés s'il est toujours dans la liste
            RemplacerListe(Voyages, voyages);
        }

        private async Task ChargerPlan()
        {
            if (VoyageSelectionne == null)
                return;
            int id = VoyageSelectionne.Id;
            await Lecture(async () =>
            {
                List<SiegeDto> sieges = await Donnees.Avec(db => new SeatService(db).ObtenirPlanSieges(id));
                if (VoyageSelectionne?.Id == id)
                    Plan.Charger(sieges);
            });
        }

        protected override async Task Rafraichir()
        {
            // Places vendues par les autres caissiers : plan et places libres à jour
            if (VoyageSelectionne == null)
                return;
            int id = VoyageSelectionne.Id;
            List<SiegeDto> sieges = await Donnees.Avec(db => new SeatService(db).ObtenirPlanSieges(id));
            if (VoyageSelectionne?.Id != id)
                return;
            List<int> perdus = Plan.Charger(sieges);
            if (perdus.Count > 0)
            {
                foreach (PassagerSaisie p in Passagers.Where(p => perdus.Contains(p.Siege)).ToList())
                    Passagers.Remove(p);
                MessageErreur = $"Siège(s) {string.Join(", ", perdus)} : vient d'être réservé par un autre caissier, choisissez-en un autre.";
                CopierClient();
            }
        }

        private void BasculerSiege(int numero)
        {
            if (!Plan.Basculer(numero))
            {
                MessageErreur = $"Le siège {numero} est déjà occupé.";
                return;
            }
            MessageErreur = string.Empty;

            PassagerSaisie? existant = Passagers.FirstOrDefault(p => p.Siege == numero);
            if (existant != null)
                Passagers.Remove(existant);
            else
            {
                // Insertion dans l'ordre des sièges
                var nouveau = new PassagerSaisie { Siege = numero };
                int i = 0;
                while (i < Passagers.Count && Passagers[i].Siege < numero)
                    i++;
                Passagers.Insert(i, nouveau);
            }
            CopierClient();
        }

        // Le client voyage : ses informations remplissent le premier passager
        private void CopierClient()
        {
            if (!ClientVoyage || Passagers.Count == 0)
                return;
            PassagerSaisie p = Passagers[0];
            p.Nom = ClientNom;
            p.Telephone = ClientTelephone;
            p.Cni = ClientCni;
        }

        private void NotifierTotal()
        {
            OnPropertyChanged(nameof(Total));
            OnPropertyChanged(nameof(ResumeTotal));
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task Valider()
        {
            if (VoyageSelectionne == null)
                return;
            var demande = new ReservationRequest
            {
                VoyageId = VoyageSelectionne.Id,
                ClientNomComplet = ClientNom,
                ClientTelephone = ClientTelephone,
                ClientNumeroCNI = ClientCni,
                Passagers = Passagers.Select(p => new PassagerRequest
                {
                    NumeroSiege = p.Siege,
                    NomComplet = p.Nom,
                    Telephone = p.Telephone,
                    NumeroCNI = p.Cni
                }).ToList()
            };

            ReservationResult? resultat = null;
            bool ok = await Executer(async () =>
            {
                resultat = await Donnees.Avec(db =>
                    new ReservationService(db, new DocumentService(db)).CreerReservation(demande, Donnees.Moi));
            });

            if (!ok || resultat == null)
            {
                await ChargerPlan(); // un siège a peut-être été pris entre-temps
                return;
            }

            MessageSucces = $"Réservation {resultat.Reference} enregistrée : {Libelles.Montant(resultat.MontantTotal)}, "
                            + $"facture {resultat.NumeroFacture}. À payer au guichet de paiement avant le "
                            + $"{resultat.DateExpiration:dd/MM/yyyy à HH:mm}.";
            Pdf.Ouvrir(resultat.FacturePdf, resultat.NumeroFacture);

            EffacerSaisie(garderMessage: true);
            await ChargerPlan();
            await ChargerVoyages();
        }

        private void EffacerSaisie() => EffacerSaisie(false);

        private void EffacerSaisie(bool garderMessage)
        {
            Plan.ViderSelection();
            Passagers.Clear();
            ClientNom = string.Empty;
            ClientTelephone = string.Empty;
            ClientCni = string.Empty;
            ClientVoyage = true;
            if (!garderMessage)
            {
                MessageSucces = string.Empty;
                MessageErreur = string.Empty;
            }
        }
    }
}
