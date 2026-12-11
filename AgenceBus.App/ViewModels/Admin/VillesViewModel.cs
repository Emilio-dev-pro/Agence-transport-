using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>
    /// Villes : nom et position sur la carte de simulation. Un clic sur la
    /// carte place la ville (création ou modification).
    /// </summary>
    public class VillesViewModel : GestionViewModel<Ville>
    {
        private string _nom = string.Empty;
        private string _x = string.Empty;
        private string _y = string.Empty;
        private List<Ville> _villesCarte = new();

        public VillesViewModel()
        {
            ClicCarteCommand = new RelayCommand(p => { if (p is Point pt) Placer(pt); });
            SupprimerCommand = new AsyncCommand(Supprimer, () => Selection != null);
        }

        public string NomVille { get => _nom; set => SetProperty(ref _nom, value); }
        public string X { get => _x; set => SetProperty(ref _x, value); }
        public string Y { get => _y; set => SetProperty(ref _y, value); }

        /// <summary>Villes affichées sur la carte (la sélection et le point en cours de placement inclus).</summary>
        public List<Ville> VillesCarte { get => _villesCarte; private set => SetProperty(ref _villesCarte, value); }
        public int? VilleMiseEnAvantId => IdEnEdition ?? 0;

        public ICommand ClicCarteCommand { get; }
        public ICommand SupprimerCommand { get; }

        protected override string TitreCreation => "Ajouter une ville (cliquez sur la carte pour la placer)";
        protected override int IdDe(Ville v) => v.Id;
        protected override string Nom(Ville? v) => v?.Nom ?? string.Empty;

        protected override Task<List<Ville>> Lire()
            => Donnees.Avec(db => new VilleService(db).Lister(string.IsNullOrWhiteSpace(Recherche) ? null : Recherche.Trim()));

        protected override string Resume(List<Ville> l)
        {
            int nonPlacees = l.Count(v => v.PosX == 0 && v.PosY == 0);
            MettreAJourCarte(l);
            return $"{l.Count} ville(s)" + (nonPlacees > 0 ? $" · {nonPlacees} pas encore placée(s) sur la carte" : "");
        }

        protected override void Remplir(Ville v)
        {
            NomVille = v.Nom;
            X = v.PosX.ToString();
            Y = v.PosY.ToString();
        }

        protected override void Vider()
        {
            NomVille = X = Y = string.Empty;
            MettreAJourCarte(Liste.ToList());
        }

        protected override void SelectionChangee()
        {
            OnPropertyChanged(nameof(VilleMiseEnAvantId));
            MettreAJourCarte(Liste.ToList());
        }

        // La ville en cours de saisie apparaît en rouge à sa (nouvelle) position
        private void MettreAJourCarte(List<Ville> villes)
        {
            var liste = villes.Where(v => v.Id != IdEnEdition).ToList();
            if (int.TryParse(X, out int x) && int.TryParse(Y, out int y))
                liste.Add(new Ville { Id = IdEnEdition ?? 0, Nom = string.IsNullOrWhiteSpace(NomVille) ? "(nouvelle ville)" : NomVille, PosX = x, PosY = y });
            VillesCarte = liste;
            OnPropertyChanged(nameof(VilleMiseEnAvantId));
        }

        private void Placer(Point p)
        {
            X = ((int)p.X).ToString();
            Y = ((int)p.Y).ToString();
            MettreAJourCarte(Liste.ToList());
            MessageSucces = EnModification
                ? $"Nouvelle position ({X}, {Y}) : cliquez sur « Enregistrer les modifications »."
                : $"Position ({X}, {Y}) choisie : saisissez le nom puis cliquez sur « Ajouter ».";
        }

        protected override async Task<int> Sauver(int? id)
        {
            if (!int.TryParse(X, out int x) || !int.TryParse(Y, out int y))
                throw new InvalidOperationException("Cliquez sur la carte pour placer la ville.");
            return await Donnees.Avec(async db =>
            {
                var service = new VilleService(db);
                if (id == null)
                    return (await service.Creer(NomVille, x, y, Donnees.Moi)).Id;
                await service.Modifier(id.Value, NomVille, x, y, Donnees.Moi);
                return id.Value;
            });
        }

        private async Task Supprimer()
        {
            if (Selection is not Ville v || !Dialogues.Confirmer($"Supprimer la ville {v.Nom} ?"))
                return;
            await Agir(() => Donnees.Avec(db => new VilleService(db).Supprimer(v.Id, Donnees.Moi)), $"{v.Nom} supprimée.");
        }
    }
}
