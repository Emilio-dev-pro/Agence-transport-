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
    /// <summary>Chauffeurs : fiche personnel + permis ; disponibilité ; alerte permis bientôt expiré.</summary>
    public class ChauffeursViewModel : GestionViewModel<Chauffeur>
    {
        private string _nom = string.Empty;
        private string _prenom = string.Empty;
        private string _telephone = string.Empty;
        private DateTime? _dateEmbauche = DateTime.Today;
        private string _permis = string.Empty;
        private DateTime? _expirationPermis = DateTime.Today.AddYears(2);
        private bool _inclureInactifs;

        public ChauffeursViewModel()
        {
            DisponibiliteCommand = new AsyncCommand(BasculerDisponibilite, () => Selection != null);
        }

        public string NomChauffeur { get => _nom; set => SetProperty(ref _nom, value); }
        public string Prenom { get => _prenom; set => SetProperty(ref _prenom, value); }
        public string Telephone { get => _telephone; set => SetProperty(ref _telephone, value); }
        public DateTime? DateEmbauche { get => _dateEmbauche; set => SetProperty(ref _dateEmbauche, value); }
        public string Permis { get => _permis; set => SetProperty(ref _permis, value); }
        public DateTime? ExpirationPermis { get => _expirationPermis; set => SetProperty(ref _expirationPermis, value); }
        public bool InclureInactifs { get => _inclureInactifs; set { if (SetProperty(ref _inclureInactifs, value)) _ = Recharger(); } }

        public bool EmbaucheModifiable => !EnModification;
        public string LibelleDisponibilite => Selection?.Statut == StatutChauffeur.Indisponible ? "Rendre disponible" : "Rendre indisponible (congé, maladie...)";
        public ICommand DisponibiliteCommand { get; }

        protected override string TitreCreation => "Ajouter un chauffeur";
        protected override int IdDe(Chauffeur c) => c.Id;
        protected override string Nom(Chauffeur? c) => c?.Personnel.NomComplet ?? string.Empty;

        protected override Task<List<Chauffeur>> Lire()
            => Donnees.Avec(db => new ChauffeurService(db).Lister(string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim(), null, InclureInactifs));

        protected override string Resume(List<Chauffeur> l)
        {
            int bientot = l.Count(c => c.DateExpirationPermis < DateTime.Today.AddDays(60));
            return $"{l.Count} chauffeur(s) · {l.Count(c => c.Statut == StatutChauffeur.Actif)} disponible(s)"
                   + (bientot > 0 ? $" · ATTENTION : {bientot} permis expire(nt) dans moins de 60 jours" : "");
        }

        protected override void Remplir(Chauffeur c)
        {
            NomChauffeur = c.Personnel.Nom;
            Prenom = c.Personnel.Prenom;
            Telephone = c.Personnel.Telephone;
            DateEmbauche = c.Personnel.DateEmbauche;
            Permis = c.NumeroPermis;
            ExpirationPermis = c.DateExpirationPermis;
        }

        protected override void Vider()
        {
            NomChauffeur = Prenom = Telephone = Permis = string.Empty;
            DateEmbauche = DateTime.Today;
            ExpirationPermis = DateTime.Today.AddYears(2);
        }

        protected override void SelectionChangee()
        {
            OnPropertyChanged(nameof(EmbaucheModifiable));
            OnPropertyChanged(nameof(LibelleDisponibilite));
        }

        protected override async Task<int> Sauver(int? id)
        {
            if (ExpirationPermis is not DateTime expiration)
                throw new InvalidOperationException("Indiquez la date d'expiration du permis.");
            return await Donnees.Avec(async db =>
            {
                var service = new ChauffeurService(db);
                if (id == null)
                    return (await service.Creer(NomChauffeur, Prenom, Telephone, DateEmbauche ?? DateTime.Today, Permis, expiration, Donnees.Moi)).Id;
                await service.Modifier(id.Value, NomChauffeur, Prenom, Telephone, Permis, expiration, Donnees.Moi);
                return id.Value;
            });
        }

        private async Task BasculerDisponibilite()
        {
            if (Selection is not Chauffeur c)
                return;
            StatutChauffeur nouveau = c.Statut == StatutChauffeur.Actif ? StatutChauffeur.Indisponible : StatutChauffeur.Actif;
            await Agir(() => Donnees.Avec(db => new ChauffeurService(db).ChangerStatut(c.Id, nouveau, Donnees.Moi)),
                $"{c.Personnel.NomComplet} : {Libelles.De(nouveau).ToLowerInvariant()}.");
        }
    }
}
