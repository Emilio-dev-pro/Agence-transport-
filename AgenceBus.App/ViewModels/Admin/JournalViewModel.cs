using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>Journal d'activité : qui a fait quoi et quand (connexions, ventes, paiements, annulations...).</summary>
    public class JournalViewModel : EcranViewModel
    {
        private string _filtreAction = string.Empty;
        private DateTime? _du = DateTime.Today.AddDays(-7);
        private DateTime? _au;
        private Choix<int?>? _utilisateur;
        private string _messageStatut = string.Empty;
        private bool _pret;

        public JournalViewModel()
        {
            ActualiserJournalCommand = new AsyncCommand(ChargerJournal);
        }

        public ObservableCollection<JournalLigneDto> EntreesJournal { get; } = new();
        public ObservableCollection<Choix<int?>> Utilisateurs { get; } = new();

        public string FiltreAction { get => _filtreAction; set { if (SetProperty(ref _filtreAction, value)) _ = Recharger(); } }
        public DateTime? Du { get => _du; set { if (SetProperty(ref _du, value)) _ = Recharger(); } }
        public DateTime? Au { get => _au; set { if (SetProperty(ref _au, value)) _ = Recharger(); } }
        public Choix<int?>? Utilisateur { get => _utilisateur; set { if (SetProperty(ref _utilisateur, value)) _ = Recharger(); } }
        public string MessageStatut { get => _messageStatut; private set => SetProperty(ref _messageStatut, value); }

        public ICommand ActualiserJournalCommand { get; }

        public override async Task Charger()
        {
            await Lecture(async () =>
            {
                List<Utilisateur> comptes = await Donnees.Avec(db => new UtilisateurService(db).Lister());
                Utilisateurs.Add(new Choix<int?>(null, "Tous les utilisateurs"));
                foreach (Utilisateur u in comptes)
                    Utilisateurs.Add(new Choix<int?>(u.Id, $"{u.NomUtilisateur} ({u.Personnel.NomComplet})"));
                _utilisateur = Utilisateurs[0];
                OnPropertyChanged(nameof(Utilisateur));
            });
            _pret = true;
            await ChargerJournal();
        }

        private async Task Recharger()
        {
            if (_pret)
                await ChargerJournal();
        }

        private readonly Serie _serie = new();

        private Task ChargerJournal() => _serie.Lancer(ChargerJournalMaintenant);

        private async Task ChargerJournalMaintenant()
        {
            await Lecture(async () =>
            {
                List<JournalLigneDto> lignes = await Donnees.Avec(db => new JournalService(db).Lister(Du, Au, Utilisateur?.Valeur,
                    string.IsNullOrWhiteSpace(FiltreAction) ? null : FiltreAction.Trim()));
                EntreesJournal.Clear();
                foreach (JournalLigneDto l in lignes)
                    EntreesJournal.Add(l);
                MessageStatut = $"{lignes.Count} action(s)" + (lignes.Count >= 500 ? " (les 500 plus récentes)" : "");
            });
        }
    }
}
