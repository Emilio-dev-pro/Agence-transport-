using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using AgenceBus.App.Controls;
using AgenceBus.App.Helpers;
using AgenceBus.App.Views.Admin.Dialogs;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>
    /// Voyages (admin) : liste filtrée, programmation / modification,
    /// départ, arrivée, annulation, liste des passagers ; pour le voyage
    /// sélectionné : carte avec la position simulée du bus et plan des sièges
    /// (mis à jour toutes les 5 s).
    /// </summary>
    public class VoyagesViewModel : EcranViewModel
    {
        private DateTime? _du = DateTime.Today.AddDays(-1);
        private DateTime? _au = DateTime.Today.AddDays(14);
        private Choix<int?>? _trajet;
        private Choix<StatutVoyage?>? _statut;
        private string _recherche = string.Empty;
        private VoyageListItemDto? _voyageSelectionne;
        private List<PointTrajetDto> _points = new();
        private Point? _positionBus;
        private string _infoCarte = string.Empty;
        private string _messageStatut = string.Empty;
        private bool _pret;

        /// <param name="gestion">Vrai pour l'administrateur (programmer, départ, arrivée, annuler) ;
        /// faux pour les caissiers (consultation des voyages et de la carte).</param>
        public VoyagesViewModel(bool gestion = true)
        {
            PeutGerer = gestion;
            Statuts = Choix<StatutVoyage?>.DeEnum("Tous les statuts");
            _statut = Statuts[0];

            ActualiserCommand = new AsyncCommand(ChargerListe);
            AjouterVoyageCommand = new AsyncCommand(() => Editer(null), () => PeutGerer);
            ModifierVoyageCommand = new AsyncCommand(() => Editer(VoyageSelectionne?.Id),
                () => PeutGerer && VoyageSelectionne?.Statut == StatutVoyage.Planifie);
            DepartCommand = new AsyncCommand(() => ChangerStatut(StatutVoyage.EnCours),
                () => PeutGerer && VoyageSelectionne?.Statut == StatutVoyage.Planifie);
            ArriveeCommand = new AsyncCommand(() => ChangerStatut(StatutVoyage.Termine),
                () => PeutGerer && VoyageSelectionne?.Statut == StatutVoyage.EnCours);
            AnnulerVoyageCommand = new AsyncCommand(Annuler,
                () => PeutGerer && VoyageSelectionne?.Statut == StatutVoyage.Planifie);
            ListePassagersCommand = new AsyncCommand(ListePassagers, () => PeutImprimerPassagers && VoyageSelectionne != null);
        }

        public bool PeutGerer { get; }

        /// <summary>Liste des passagers (PDF) : administrateur et caissier réservation (README).</summary>
        public bool PeutImprimerPassagers => PeutGerer || AgenceBus.Core.Session.SessionManager.Role == RoleUtilisateur.CaissierReservation;
        public string TitreEcran => PeutGerer ? "Gestion des Voyages" : "Voyages et carte";

        public ObservableCollection<VoyageListItemDto> VoyagesListe { get; } = new();
        public ObservableCollection<Choix<int?>> Trajets { get; } = new();
        public List<Choix<StatutVoyage?>> Statuts { get; }
        public PlanSieges Plan { get; } = new();

        public DateTime? Du { get => _du; set { if (SetProperty(ref _du, value)) _ = Recharger(); } }
        public DateTime? Au { get => _au; set { if (SetProperty(ref _au, value)) _ = Recharger(); } }
        public Choix<int?>? Trajet { get => _trajet; set { if (SetProperty(ref _trajet, value)) _ = Recharger(); } }
        public Choix<StatutVoyage?>? Statut { get => _statut; set { if (SetProperty(ref _statut, value)) _ = Recharger(); } }
        public string Recherche { get => _recherche; set { if (SetProperty(ref _recherche, value)) _ = Recharger(); } }
        public string MessageStatut { get => _messageStatut; private set => SetProperty(ref _messageStatut, value); }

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
                OnPropertyChanged(nameof(ASelection));
                if (value?.Id != ancien)
                {
                    Plan.Vider();
                    PointsCarte = new List<PointTrajetDto>();
                    PositionBus = null;
                    InfoCarte = string.Empty;
                    _ = ChargerDetail();
                }
            }
        }

        public bool ASelection => VoyageSelectionne != null;

        public List<PointTrajetDto> PointsCarte { get => _points; private set => SetProperty(ref _points, value); }
        public Point? PositionBus { get => _positionBus; private set => SetProperty(ref _positionBus, value); }
        public string InfoCarte { get => _infoCarte; private set => SetProperty(ref _infoCarte, value); }

        public ICommand ActualiserCommand { get; }
        public ICommand AjouterVoyageCommand { get; }
        public ICommand ModifierVoyageCommand { get; }
        public ICommand DepartCommand { get; }
        public ICommand ArriveeCommand { get; }
        public ICommand AnnulerVoyageCommand { get; }
        public ICommand ListePassagersCommand { get; }

        public override async Task Charger()
        {
            await Lecture(async () =>
            {
                List<Trajet> trajets = await Donnees.Avec(db => new TrajetService(db).ListerTrajets(inclureInactifs: true));
                Trajets.Clear();
                Trajets.Add(new Choix<int?>(null, "Tous les trajets"));
                foreach (Trajet t in trajets)
                    Trajets.Add(new Choix<int?>(t.Id, t.Libelle));
                _trajet = Trajets[0];
                OnPropertyChanged(nameof(Trajet));
            });
            _pret = true;
            await ChargerListe();
            if (VoyageSelectionne == null)
                VoyageSelectionne = VoyagesListe.FirstOrDefault(v => v.Statut == StatutVoyage.EnCours) ?? VoyagesListe.FirstOrDefault();
            ActiverRafraichissement();
        }

        private async Task Recharger()
        {
            if (_pret)
                await ChargerListe();
        }

        private Task<List<VoyageListItemDto>> Lire()
            => Donnees.Avec(db => new VoyageService(db).ListerVoyages(new VoyageFilter
            {
                DepartDu = Du,
                DepartAu = Au,
                TrajetId = Trajet?.Valeur,
                Statut = Statut?.Valeur,
                Recherche = string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim()
            }));

        private readonly Serie _serie = new();

        private Task ChargerListe() => _serie.Lancer(() => Lecture(async () => Afficher(await Lire())));

        protected override async Task Rafraichir()
        {
            Afficher(await Lire());
            await ChargerDetail();
        }

        private void Afficher(List<VoyageListItemDto> liste)
        {
            int? garde = VoyageSelectionne?.Id;
            RemplacerListe(VoyagesListe, liste);
            _voyageSelectionne = VoyagesListe.FirstOrDefault(v => v.Id == garde);
            OnPropertyChanged(nameof(VoyageSelectionne));
            OnPropertyChanged(nameof(ASelection));
            CommandManager.InvalidateRequerySuggested();

            int places = liste.Where(v => v.Statut != StatutVoyage.Annule).Sum(v => v.PlacesOccupees);
            MessageStatut = $"{liste.Count} voyage(s) · {liste.Count(v => v.Statut == StatutVoyage.EnCours)} en cours · "
                            + $"{places} place(s) vendue(s) ou réservée(s)";
        }

        /// <summary>Carte (position simulée du bus) et plan des sièges du voyage sélectionné.</summary>
        private async Task ChargerDetail()
        {
            if (VoyageSelectionne == null)
                return;
            int id = VoyageSelectionne.Id;
            try
            {
                (CarteVoyageDto carte, List<SiegeDto> sieges) = await Donnees.Avec(async db =>
                    (await new CarteService(db).ObtenirCarteVoyage(id), await new SeatService(db).ObtenirPlanSieges(id)));
                if (VoyageSelectionne?.Id != id)
                    return;

                if (PointsCarte.Count != carte.Points.Count)
                    PointsCarte = carte.Points;
                bool afficherBus = carte.Statut is StatutVoyage.EnCours or StatutVoyage.Planifie or StatutVoyage.Termine;
                PositionBus = afficherBus && carte.Points.Count >= 2 ? new Point(carte.PositionBusX, carte.PositionBusY) : null;
                InfoCarte = carte.Statut switch
                {
                    StatutVoyage.EnCours => $"En route : {carte.Progression:P0} du trajet - dernier point atteint : {carte.DernierPointAtteint}"
                                            + $" - arrivée prévue à {carte.DateHeureArriveePrevue:HH:mm}",
                    StatutVoyage.Planifie => $"Au départ de {carte.DernierPointAtteint} - départ le {carte.DateHeureDepart:dd/MM à HH:mm}",
                    StatutVoyage.Termine => "Voyage terminé : bus arrivé.",
                    _ => "Voyage annulé."
                } + $"  ({carte.DistanceTotaleKm:N0} km, {Libelles.Duree(carte.DureeMinutes)})";

                Plan.Charger(sieges);
            }
            catch (Exception ex)
            {
                InfoCarte = Erreurs.Traduire(ex);
            }
        }

        private async Task Editer(int? voyageId)
        {
            var vm = new VoyageEditionViewModel(voyageId);
            if (!DialogueViewModel.Afficher(new VoyageEditDialog(), vm))
                return;
            MessageSucces = voyageId == null ? "Voyage programmé : il est maintenant en vente." : "Voyage modifié.";
            await ChargerListe();
        }

        private async Task ChangerStatut(StatutVoyage statut)
        {
            VoyageListItemDto? v = VoyageSelectionne;
            if (v == null)
                return;
            string question = statut == StatutVoyage.EnCours
                ? $"Confirmer le DÉPART du voyage {v.Trajet} de {v.DateHeureDepart:HH:mm} (bus {v.BusImmatriculation}) ?\n"
                  + "Les réservations non payées de ce voyage expireront."
                : $"Confirmer l'ARRIVÉE du voyage {v.Trajet} (bus {v.BusImmatriculation}) ?";
            if (!Dialogues.Confirmer(question))
                return;
            if (await Executer(() => Donnees.Avec(db => new VoyageService(db).ChangerStatut(v.Id, statut, Donnees.Moi)),
                    statut == StatutVoyage.EnCours ? "Départ enregistré : le bus est en route." : "Arrivée enregistrée."))
            {
                Afficher(await Lire());
                await ChargerDetail();
            }
        }

        private async Task Annuler()
        {
            VoyageListItemDto? v = VoyageSelectionne;
            if (v == null)
                return;
            string? motif = Dialogues.DemanderTexte("Annuler le voyage",
                $"Annuler le voyage {v.Trajet} du {v.DateHeureDepart:dd/MM/yyyy HH:mm} ?\n"
                + $"{v.PlacesOccupees} place(s) réservée(s) : toutes les réservations seront annulées.\n\nMotif :",
                obligatoire: true);
            if (motif == null)
                return;
            int annulees = 0;
            if (await Executer(async () => annulees = await Donnees.Avec(db => new VoyageService(db).AnnulerVoyage(v.Id, Donnees.Moi, motif))))
            {
                MessageSucces = $"Voyage annulé ({annulees} réservation(s) annulée(s)).";
                Afficher(await Lire());
                await ChargerDetail();
            }
        }

        private async Task ListePassagers()
        {
            VoyageListItemDto? v = VoyageSelectionne;
            if (v == null)
                return;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => new DocumentService(db).GenererManifeste(v.Id))))
                Pdf.Ouvrir(pdf, $"Passagers-voyage-{v.Id}");
        }
    }
}
