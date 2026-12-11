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
    /// <summary>
    /// Personnel et comptes : fiche (nom, poste, embauche) puis compte de
    /// connexion (identifiant, mot de passe, rôle selon le poste).
    /// Les chauffeurs se gèrent dans l'écran Chauffeurs (pas de compte).
    /// </summary>
    public class PersonnelViewModel : GestionViewModel<Personnel>
    {
        private string _nom = string.Empty;
        private string _prenom = string.Empty;
        private string _telephone = string.Empty;
        private Choix<PostePersonnel?>? _poste;
        private DateTime? _dateEmbauche = DateTime.Today;
        private Choix<PostePersonnel?>? _filtrePoste;

        public PersonnelViewModel()
        {
            Postes = Choix<PostePersonnel?>.DeEnum().Where(p => p.Valeur != PostePersonnel.Chauffeur).ToList();
            PostesFiltre = Choix<PostePersonnel?>.DeEnum("Tous les postes");
            _filtrePoste = PostesFiltre[0];
            CreerCompteCommand = new AsyncCommand(CreerCompte, () => Selection is { Utilisateur: null, Poste: not PostePersonnel.Chauffeur, Actif: true });
            MotDePasseCommand = new AsyncCommand(ReinitialiserMotDePasse, () => Selection?.Utilisateur != null);
            CompteActifCommand = new AsyncCommand(BasculerCompte, () => Selection?.Utilisateur != null);
            FicheActiveCommand = new AsyncCommand(BasculerFiche, () => Selection != null);
        }

        public List<Choix<PostePersonnel?>> Postes { get; }
        public List<Choix<PostePersonnel?>> PostesFiltre { get; }

        public string NomPersonnel { get => _nom; set => SetProperty(ref _nom, value); }
        public string Prenom { get => _prenom; set => SetProperty(ref _prenom, value); }
        public string Telephone { get => _telephone; set => SetProperty(ref _telephone, value); }
        public Choix<PostePersonnel?>? Poste { get => _poste; set => SetProperty(ref _poste, value); }
        public DateTime? DateEmbauche { get => _dateEmbauche; set => SetProperty(ref _dateEmbauche, value); }
        public Choix<PostePersonnel?>? FiltrePoste { get => _filtrePoste; set { if (SetProperty(ref _filtrePoste, value)) _ = Recharger(); } }

        public string InfoCompte => Selection switch
        {
            null => string.Empty,
            { Poste: PostePersonnel.Chauffeur } => "Chauffeur : pas de compte de connexion (gérer dans l'écran Chauffeurs).",
            { Utilisateur: null } => "Pas encore de compte de connexion : cliquez sur « Créer le compte ».",
            { Utilisateur: { } u } => $"Compte « {u.NomUtilisateur} » - rôle {Libelles.De(u.Role)} - {(u.Actif ? "actif" : "DÉSACTIVÉ")}"
        };
        public string LibelleCompteActif => Selection?.Utilisateur?.Actif == false ? "Réactiver le compte" : "Désactiver le compte";
        public string LibelleFicheActive => Selection?.Actif == false ? "Réintégrer" : "Départ de l'agence";

        public ICommand CreerCompteCommand { get; }
        public ICommand MotDePasseCommand { get; }
        public ICommand CompteActifCommand { get; }
        public ICommand FicheActiveCommand { get; }

        protected override string TitreCreation => "Ajouter un membre du personnel";
        protected override int IdDe(Personnel p) => p.Id;
        protected override string Nom(Personnel? p) => p?.NomComplet ?? string.Empty;

        protected override Task<List<Personnel>> Lire()
            => Donnees.Avec(db => new PersonnelService(db).Lister(string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim(), FiltrePoste?.Valeur, true));

        protected override string Resume(List<Personnel> l)
            => $"{l.Count} personne(s) · {l.Count(p => p.Utilisateur != null)} compte(s) de connexion · {l.Count(p => !p.Actif)} parti(s)";

        protected override void Remplir(Personnel p)
        {
            NomPersonnel = p.Nom;
            Prenom = p.Prenom;
            Telephone = p.Telephone;
            DateEmbauche = p.DateEmbauche;
            Poste = Postes.FirstOrDefault(x => x.Valeur == p.Poste) ?? new Choix<PostePersonnel?>(p.Poste, Libelles.De(p.Poste));
        }

        protected override void Vider()
        {
            NomPersonnel = Prenom = Telephone = string.Empty;
            DateEmbauche = DateTime.Today;
            Poste = Postes.First(p => p.Valeur == PostePersonnel.CaissierReservation);
        }

        protected override void SelectionChangee()
        {
            OnPropertyChanged(nameof(InfoCompte));
            OnPropertyChanged(nameof(LibelleCompteActif));
            OnPropertyChanged(nameof(LibelleFicheActive));
        }

        protected override async Task<int> Sauver(int? id)
        {
            PostePersonnel poste = Poste?.Valeur ?? throw new InvalidOperationException("Choisissez le poste.");
            return await Donnees.Avec(async db =>
            {
                var service = new PersonnelService(db);
                if (id == null)
                    return (await service.Creer(NomPersonnel, Prenom, Telephone, poste, DateEmbauche ?? DateTime.Today, Donnees.Moi)).Id;
                await service.Modifier(id.Value, NomPersonnel, Prenom, Telephone, poste, DateEmbauche ?? DateTime.Today, Donnees.Moi);
                return id.Value;
            });
        }

        private static RoleUtilisateur RoleDuPoste(PostePersonnel poste) => poste switch
        {
            PostePersonnel.Admin => RoleUtilisateur.Admin,
            PostePersonnel.CaissierPaiement => RoleUtilisateur.CaissierPaiement,
            _ => RoleUtilisateur.CaissierReservation
        };

        private async Task CreerCompte()
        {
            if (Selection is not Personnel p)
                return;
            string propose = (p.Prenom.Length > 0 ? p.Prenom[..1] : "") + p.Nom;
            string? identifiant = Dialogues.DemanderTexte("Créer le compte",
                $"Identifiant de connexion pour {p.NomComplet} ({Libelles.De(p.Poste)}) :", propose.ToLowerInvariant().Replace(" ", ""), obligatoire: true);
            if (identifiant == null)
                return;
            string? mdp = Dialogues.DemanderTexte("Créer le compte",
                $"Mot de passe initial (au moins {UtilisateurService.LongueurMinMotDePasse} caractères) - à communiquer à la personne :",
                obligatoire: true, motDePasse: true);
            if (mdp == null)
                return;
            await Agir(() => Donnees.Avec(db => new UtilisateurService(db).Creer(p.Id, identifiant.Trim(), mdp, RoleDuPoste(p.Poste), Donnees.Moi)),
                $"Compte « {identifiant.Trim()} » créé pour {p.NomComplet}.");
        }

        private async Task ReinitialiserMotDePasse()
        {
            if (Selection?.Utilisateur is not Utilisateur u)
                return;
            string? mdp = Dialogues.DemanderTexte("Réinitialiser le mot de passe",
                $"Nouveau mot de passe pour « {u.NomUtilisateur} » :", obligatoire: true, motDePasse: true);
            if (mdp == null)
                return;
            await Agir(() => Donnees.Avec(db => new UtilisateurService(db).ChangerMotDePasse(u.Id, mdp, Donnees.Moi)),
                $"Mot de passe de « {u.NomUtilisateur} » changé.");
        }

        private async Task BasculerCompte()
        {
            if (Selection?.Utilisateur is not Utilisateur u)
                return;
            await Agir(() => Donnees.Avec(db => new UtilisateurService(db).ChangerEtat(u.Id, !u.Actif, Donnees.Moi)),
                u.Actif ? $"Compte « {u.NomUtilisateur} » désactivé : connexion impossible." : $"Compte « {u.NomUtilisateur} » réactivé.");
        }

        private async Task BasculerFiche()
        {
            if (Selection is not Personnel p)
                return;
            if (p.Actif && !Dialogues.Confirmer($"Enregistrer le départ de {p.NomComplet} ?\nSon compte de connexion sera aussi désactivé."))
                return;
            await Agir(() => Donnees.Avec(db => new PersonnelService(db).ChangerEtat(p.Id, !p.Actif, Donnees.Moi)),
                p.Actif ? $"{p.NomComplet} ne fait plus partie du personnel actif." : $"{p.NomComplet} réintégré.");
        }
    }
}
