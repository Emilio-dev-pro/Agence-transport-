using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>
    /// Programmer / modifier un voyage : choisir le trajet, la date et l'heure ;
    /// l'arrivée est calculée ; seuls les bus et chauffeurs libres sur ce
    /// créneau sont proposés ; le prix vient de la grille tarifaire (classe du bus).
    /// </summary>
    public class VoyageEditionViewModel : DialogueViewModel
    {
        private readonly int? _voyageId;
        private Choix<int?>? _trajet;
        private DateTime? _date = DateTime.Today.AddDays(1);
        private string _heure = "07:00";
        private Choix<int?>? _bus;
        private Choix<int?>? _chauffeur;
        private string _infoCreneau = string.Empty;
        private string _infoPrix = string.Empty;
        private Dictionary<TypeBus, decimal?> _grille = new();
        private Dictionary<int, TypeBus> _typeParBus = new();
        private bool _chargement = true;
        private int _version; // seule la dernière mise à jour du créneau s'affiche

        public VoyageEditionViewModel(int? voyageId = null)
        {
            _voyageId = voyageId;
        }

        public override string Titre => _voyageId == null ? "Programmer un voyage" : "Modifier le voyage";

        public ObservableCollection<Choix<int?>> Trajets { get; } = new();
        public ObservableCollection<Choix<int?>> BusLibres { get; } = new();
        public ObservableCollection<Choix<int?>> ChauffeursLibres { get; } = new();

        public Choix<int?>? Trajet { get => _trajet; set { if (SetProperty(ref _trajet, value)) _ = MettreAJourCreneau(); } }
        public DateTime? Date { get => _date; set { if (SetProperty(ref _date, value)) _ = MettreAJourCreneau(); } }
        public string Heure { get => _heure; set { if (SetProperty(ref _heure, value)) _ = MettreAJourCreneau(); } }

        public Choix<int?>? Bus
        {
            get => _bus;
            set
            {
                if (SetProperty(ref _bus, value))
                    AfficherPrix();
            }
        }

        public Choix<int?>? Chauffeur { get => _chauffeur; set => SetProperty(ref _chauffeur, value); }
        public string InfoCreneau { get => _infoCreneau; private set => SetProperty(ref _infoCreneau, value); }
        public string InfoPrix { get => _infoPrix; private set => SetProperty(ref _infoPrix, value); }

        private DateTime? Depart
        {
            get
            {
                if (Date == null)
                    return null;
                if (!TimeSpan.TryParseExact(Heure.Trim().Replace('h', ':').Replace('H', ':'), new[] { @"hh\:mm", @"h\:mm" },
                        CultureInfo.InvariantCulture, out TimeSpan h))
                    return null;
                return Date.Value.Date + h;
            }
        }

        public override async Task Charger()
        {
            await Lecture(async () =>
            {
                List<Trajet> trajets = await Donnees.Avec(db => new TrajetService(db).ListerTrajets(inclureInactifs: false));
                foreach (Trajet t in trajets)
                    Trajets.Add(new Choix<int?>(t.Id, $"{t.Libelle} ({Libelles.Duree(t.DureeMinutes)})"));

                if (_voyageId != null)
                {
                    Voyage? v = await Donnees.Avec(db => new VoyageService(db).ObtenirVoyage(_voyageId.Value))
                                ?? throw new InvalidOperationException("Voyage introuvable.");
                    if (!Trajets.Any(t => t.Valeur == v.TrajetId))
                        Trajets.Add(new Choix<int?>(v.TrajetId, v.Trajet.Libelle));
                    _trajet = Trajets.First(t => t.Valeur == v.TrajetId);
                    _date = v.DateHeureDepart.Date;
                    _heure = v.DateHeureDepart.ToString("HH:mm");
                    OnPropertyChanged(nameof(Trajet));
                    OnPropertyChanged(nameof(Date));
                    OnPropertyChanged(nameof(Heure));
                    _chargement = false;
                    await MettreAJourCreneau(v.BusId, v.ChauffeurId);
                    return;
                }
            });
            _chargement = false;
            if (_voyageId == null)
                await MettreAJourCreneau();
        }

        /// <summary>Recalcule l'arrivée et les bus / chauffeurs libres sur ce créneau.</summary>
        private async Task MettreAJourCreneau(int? busVoulu = null, int? chauffeurVoulu = null)
        {
            if (_chargement)
                return;
            int version = ++_version;
            busVoulu ??= Bus?.Valeur;
            chauffeurVoulu ??= Chauffeur?.Valeur;
            BusLibres.Clear();
            ChauffeursLibres.Clear();
            InfoPrix = string.Empty;

            if (Trajet?.Valeur is not int trajetId)
            {
                InfoCreneau = "Choisissez un trajet.";
                return;
            }
            if (Depart is not DateTime depart)
            {
                InfoCreneau = "Saisissez la date et l'heure de départ (ex. 07:30).";
                return;
            }

            try
            {
                await Donnees.Avec(async db =>
                {
                    var voyages = new VoyageService(db);
                    DateTime arrivee = await voyages.CalculerArrivee(trajetId, depart);
                    List<Bus> bus = await voyages.BusDisponibles(depart, arrivee, _voyageId);
                    List<Chauffeur> chauffeurs = await voyages.ChauffeursDisponibles(depart, arrivee, _voyageId);
                    Dictionary<TypeBus, decimal?> grille = await new TarifService(db).ObtenirGrille(trajetId);
                    if (version != _version)
                        return; // une saisie plus récente a déjà relancé le calcul
                    _grille = grille;

                    _typeParBus = bus.ToDictionary(b => b.Id, b => b.Type);
                    foreach (Bus b in bus)
                    {
                        string prix = _grille.TryGetValue(b.Type, out decimal? p) && p != null ? Libelles.Montant(p.Value) : "pas de tarif !";
                        BusLibres.Add(new Choix<int?>(b.Id, $"{b.Immatriculation} - {b.Type}, {b.Capacite} places - {prix}"));
                    }
                    foreach (Chauffeur c in chauffeurs)
                        ChauffeursLibres.Add(new Choix<int?>(c.Id, $"{c.Personnel.NomComplet} (permis {c.NumeroPermis})"));

                    InfoCreneau = $"Arrivée prévue : {arrivee:dddd dd/MM/yyyy à HH:mm}.  "
                                  + $"{bus.Count} bus et {chauffeurs.Count} chauffeur(s) libres sur ce créneau.";
                    if (depart <= DateTime.Now)
                        InfoCreneau = "Attention : le départ doit être dans le futur. " + InfoCreneau;
                });
            }
            catch (Exception ex)
            {
                InfoCreneau = Erreurs.Traduire(ex);
            }
            if (version != _version)
                return;

            Bus = BusLibres.FirstOrDefault(b => b.Valeur == busVoulu);
            Chauffeur = ChauffeursLibres.FirstOrDefault(c => c.Valeur == chauffeurVoulu);
            AfficherPrix();
        }

        private void AfficherPrix()
        {
            if (Bus?.Valeur is int id && _typeParBus.TryGetValue(id, out TypeBus type))
                InfoPrix = _grille.TryGetValue(type, out decimal? p) && p != null
                    ? $"Prix par place ({type}) : {Libelles.Montant(p.Value)} - tiré de la grille tarifaire du trajet."
                    : $"Aucun tarif {type} pour ce trajet : définissez-le dans « Trajets et tarifs ».";
            else
                InfoPrix = "Le prix par place dépend de la classe du bus choisi (grille tarifaire du trajet).";
        }

        protected override async Task Enregistrer()
        {
            if (Trajet?.Valeur is not int trajetId)
                throw new InvalidOperationException("Choisissez un trajet.");
            if (Depart is not DateTime depart)
                throw new InvalidOperationException("Heure de départ invalide (format HH:mm, ex. 07:30).");
            if (Bus?.Valeur is not int busId)
                throw new InvalidOperationException("Choisissez un bus libre sur ce créneau.");
            if (Chauffeur?.Valeur is not int chauffeurId)
                throw new InvalidOperationException("Choisissez un chauffeur libre sur ce créneau.");

            var saisie = new VoyageSaisie { TrajetId = trajetId, BusId = busId, ChauffeurId = chauffeurId, DateHeureDepart = depart };
            await Donnees.Avec(async db =>
            {
                var service = new VoyageService(db);
                if (_voyageId == null)
                    await service.CreerVoyage(saisie, Donnees.Moi);
                else
                    await service.ModifierVoyage(_voyageId.Value, saisie, Donnees.Moi);
            });
        }
    }
}
