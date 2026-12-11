using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Enums;
using AgenceBus.Core.Services;
using AgenceBus.Core.Session;
using ReservationModele = AgenceBus.Core.Models.Reservation;

namespace AgenceBus.App.ViewModels.Reservation
{
    /// <summary>Un passager de la réservation sélectionnée (panneau de détail).</summary>
    public record PassagerLigne(int Siege, string Nom, string Telephone, string Cni);

    /// <summary>
    /// Liste de réservations avec recherche, détail des passagers, annulation
    /// et réimpression des documents. Utilisée par "Mes réservations"
    /// (caissier réservation : seulement les siennes) et par l'administrateur
    /// (toutes). Les droits sont revérifiés par les services.
    /// </summary>
    public abstract class ListeReservationsViewModel : EcranViewModel
    {
        private readonly bool _seulementMoi;
        private string _recherche = string.Empty;
        private Choix<StatutReservation?>? _statut;
        private DateTime? _du;
        private DateTime? _au;
        private ReservationListItemDto? _selection;
        private string _messageStatut = string.Empty;
        private string _detailSelection = string.Empty;
        private bool _pret;

        protected ListeReservationsViewModel(bool seulementMoi, DateTime? du)
        {
            _seulementMoi = seulementMoi;
            _du = du;
            Statuts = Choix<StatutReservation?>.DeEnum("Tous les états");
            _statut = Statuts[0];

            ActualiserCommand = new AsyncCommand(ChargerListe);
            AnnulerReservationCommand = new AsyncCommand(Annuler, () => PeutAnnuler);
            FactureCommand = new AsyncCommand(ReimprimerFacture, () => ReservationSelectionnee?.FactureId != null);
            RecuCommand = new AsyncCommand(ReimprimerRecu, () => PeutVoirRecu && ReservationSelectionnee?.RecuId != null);
        }

        public ObservableCollection<ReservationListItemDto> ReservationsListe { get; } = new();
        public ObservableCollection<PassagerLigne> PassagersSelection { get; } = new();
        public List<Choix<StatutReservation?>> Statuts { get; }

        public string Recherche { get => _recherche; set { if (SetProperty(ref _recherche, value)) _ = Recharger(); } }
        public Choix<StatutReservation?>? Statut { get => _statut; set { if (SetProperty(ref _statut, value)) _ = Recharger(); } }
        public DateTime? Du { get => _du; set { if (SetProperty(ref _du, value)) _ = Recharger(); } }
        public DateTime? Au { get => _au; set { if (SetProperty(ref _au, value)) _ = Recharger(); } }

        public string MessageStatut { get => _messageStatut; private set => SetProperty(ref _messageStatut, value); }
        public string DetailSelection { get => _detailSelection; private set => SetProperty(ref _detailSelection, value); }

        public ReservationListItemDto? ReservationSelectionnee
        {
            get => _selection;
            set
            {
                if (EnRemplacement)
                    return;
                int? ancien = _selection?.Id;
                if (SetProperty(ref _selection, value) && value?.Id != ancien)
                    _ = ChargerDetail();
                OnPropertyChanged(nameof(ASelection));
            }
        }

        public bool ASelection => ReservationSelectionnee != null;

        /// <summary>Le reçu n'est réimprimable que par l'admin et le caissier paiement (README).</summary>
        public bool PeutVoirRecu => SessionManager.Role is RoleUtilisateur.Admin or RoleUtilisateur.CaissierPaiement;

        /// <summary>Caissier réservation : seulement une réservation non payée. Admin : aussi une payée.</summary>
        public bool PeutAnnuler => ReservationSelectionnee is { } r
            && (r.Statut == StatutReservation.EnAttentePaiement
                || (r.Statut == StatutReservation.Payee && SessionManager.Role == RoleUtilisateur.Admin));

        public ICommand ActualiserCommand { get; }
        public ICommand AnnulerReservationCommand { get; }
        public ICommand FactureCommand { get; }
        public ICommand RecuCommand { get; }

        public override async Task Charger()
        {
            _pret = true;
            await ChargerListe();
            ActiverRafraichissement();
        }

        private async Task Recharger()
        {
            if (_pret)
                await ChargerListe();
        }

        private Task<List<ReservationListItemDto>> Lire()
            => Donnees.Avec(db => new ReservationService(db).RechercherReservations(new ReservationCritere
            {
                Texte = string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim(),
                Statut = Statut?.Valeur,
                CreeeDu = Du,
                CreeeAu = Au,
                CreeeParUtilisateurId = _seulementMoi ? Donnees.Moi : null
            }));

        private readonly Serie _serie = new();

        private Task ChargerListe() => _serie.Lancer(() => Lecture(async () => Afficher(await Lire())));

        protected override async Task Rafraichir() => Afficher(await Lire());

        private void Afficher(List<ReservationListItemDto> liste)
        {
            int? garde = ReservationSelectionnee?.Id;
            RemplacerListe(ReservationsListe, liste);
            _selection = ReservationsListe.FirstOrDefault(r => r.Id == garde);
            OnPropertyChanged(nameof(ReservationSelectionnee));
            OnPropertyChanged(nameof(ASelection));
            if (_selection == null)
            {
                PassagersSelection.Clear();
                DetailSelection = string.Empty;
            }

            decimal aPayer = liste.Where(r => r.Statut == StatutReservation.EnAttentePaiement).Sum(r => r.MontantTotal);
            decimal payees = liste.Where(r => r.Statut == StatutReservation.Payee).Sum(r => r.MontantTotal);
            MessageStatut = $"{liste.Count} réservation(s) · payées : {Libelles.Montant(payees)} · en attente : {Libelles.Montant(aPayer)}";
        }

        private async Task ChargerDetail()
        {
            PassagersSelection.Clear();
            DetailSelection = string.Empty;
            if (ReservationSelectionnee == null)
                return;
            int id = ReservationSelectionnee.Id;
            ReservationModele? r = await Donnees.Avec(db => new ReservationService(db).ObtenirReservation(id));
            if (r == null || ReservationSelectionnee?.Id != id)
                return;

            foreach (var p in r.Passagers.OrderBy(p => p.NumeroSiege))
                PassagersSelection.Add(new PassagerLigne(p.NumeroSiege, p.NomComplet, p.Telephone, p.NumeroCNI));

            string etat = r.Statut switch
            {
                StatutReservation.EnAttentePaiement => $"À payer avant le {r.DateExpiration:dd/MM/yyyy HH:mm}",
                StatutReservation.Payee when r.Paiement != null =>
                    $"Payée le {r.Paiement.DatePaiement:dd/MM/yyyy HH:mm} ({Libelles.De(r.Paiement.Mode)}"
                    + (string.IsNullOrEmpty(r.Paiement.ReferenceTransaction) ? ")" : $", réf. {r.Paiement.ReferenceTransaction})"),
                _ => Libelles.De(r.Statut)
            };
            DetailSelection = $"{r.Reference} · client {r.Client.NomComplet} ({r.Client.Telephone}, CNI {r.Client.NumeroCNI})\n"
                              + $"{r.Voyage.Trajet.Libelle}, départ {r.Voyage.DateHeureDepart:dd/MM/yyyy HH:mm}, bus {r.Voyage.Bus.Immatriculation} ({r.Voyage.Bus.Type})\n"
                              + $"{r.NbPassagers} passager(s) · {Libelles.Montant(r.MontantTotal)} · {etat}";
        }

        private async Task Annuler()
        {
            ReservationListItemDto? r = ReservationSelectionnee;
            if (r == null)
                return;
            string avertissement = r.Statut == StatutReservation.Payee
                ? "\n\nAttention : cette réservation est PAYÉE. Le remboursement du client se fait hors application."
                : string.Empty;
            string? motif = Dialogues.DemanderTexte("Annuler la réservation",
                $"Annuler la réservation {r.Reference} ({r.ClientNom}, {r.NbPassagers} place(s), {Libelles.Montant(r.MontantTotal)}) ?"
                + $"\nLes sièges {r.Sieges} seront libérés.{avertissement}\n\nMotif de l'annulation :",
                obligatoire: true);
            if (motif == null)
                return;

            if (await Executer(() => Donnees.Avec(db => new ReservationService(db).AnnulerReservation(r.Id, Donnees.Moi, motif)),
                    $"Réservation {r.Reference} annulée, sièges libérés."))
                Afficher(await Lire());
        }

        private async Task ReimprimerFacture()
        {
            ReservationListItemDto? r = ReservationSelectionnee;
            if (r?.FactureId == null)
                return;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => new DocumentService(db).ObtenirFacturePdf(r.FactureId.Value))))
                Pdf.Ouvrir(pdf, r.NumeroFacture ?? r.Reference);
        }

        private async Task ReimprimerRecu()
        {
            ReservationListItemDto? r = ReservationSelectionnee;
            if (r?.RecuId == null)
                return;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => new DocumentService(db).ObtenirRecuPdf(r.RecuId.Value))))
                Pdf.Ouvrir(pdf, r.NumeroRecu ?? r.Reference);
        }
    }

    /// <summary>Caissier réservation : ses propres réservations des 30 derniers jours.</summary>
    public class MesReservationsViewModel : ListeReservationsViewModel
    {
        public MesReservationsViewModel() : base(seulementMoi: true, du: DateTime.Today.AddDays(-30)) { }
    }
}

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>Administrateur : toutes les réservations, annulation même payée.</summary>
    public class ReservationsAdminViewModel : Reservation.ListeReservationsViewModel
    {
        public ReservationsAdminViewModel() : base(seulementMoi: false, du: DateTime.Today.AddDays(-30)) { }
    }
}
