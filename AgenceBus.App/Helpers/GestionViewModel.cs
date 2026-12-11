using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace AgenceBus.App.Helpers
{
    /// <summary>
    /// Base des écrans de gestion (bus, chauffeurs, personnel, villes, trajets) :
    /// une liste + un formulaire. Cliquer une ligne remplit le formulaire
    /// (modification) ; "Nouveau" le vide (création) ; "Enregistrer" appelle
    /// le service, qui fait toutes les vérifications.
    /// </summary>
    public abstract class GestionViewModel<T> : EcranViewModel where T : class
    {
        private T? _selection;
        private int? _idEnEdition;
        private string _recherche = string.Empty;
        private string _messageStatut = string.Empty;
        protected bool Pret { get; private set; }
        private readonly Serie _serie = new();

        protected GestionViewModel()
        {
            NouveauCommand = new RelayCommand(_ => Nouveau());
            EnregistrerCommand = new AsyncCommand(Enregistrer, () => !Occupe);
            ActualiserCommand = new AsyncCommand(ChargerListe);
        }

        public ObservableCollection<T> Liste { get; } = new();

        public T? Selection
        {
            get => _selection;
            set
            {
                if (!SetProperty(ref _selection, value))
                    return;
                if (value != null)
                {
                    _idEnEdition = IdDe(value);
                    Remplir(value);
                }
                NotifierEdition();
                SelectionChangee();
            }
        }

        public string Recherche { get => _recherche; set { if (SetProperty(ref _recherche, value)) _ = Recharger(); } }
        public string MessageStatut { get => _messageStatut; protected set => SetProperty(ref _messageStatut, value); }

        /// <summary>Id de l'élément modifié (null = création).</summary>
        protected int? IdEnEdition => _idEnEdition;
        public bool EnModification => _idEnEdition != null;
        public bool ASelection => Selection != null;
        public string TitreFormulaire => EnModification ? $"Modifier : {Nom(Selection)}" : TitreCreation;
        public string LibelleEnregistrer => EnModification ? "Enregistrer les modifications" : "Ajouter";

        protected abstract string TitreCreation { get; }

        public ICommand NouveauCommand { get; }
        public ICommand EnregistrerCommand { get; }
        public ICommand ActualiserCommand { get; }

        protected abstract int IdDe(T element);
        protected abstract string Nom(T? element);
        protected abstract Task<List<T>> Lire();
        protected abstract void Remplir(T element);
        protected abstract void Vider();

        /// <summary>Crée (id null) ou modifie l'élément. Renvoie l'id enregistré.</summary>
        protected abstract Task<int> Sauver(int? id);

        protected virtual void SelectionChangee() { }
        protected virtual Task ChargerReferences() => Task.CompletedTask;

        public override async Task Charger()
        {
            await Lecture(ChargerReferences);
            Pret = true;
            await ChargerListe();
            if (Selection == null)
                Nouveau();
        }

        protected async Task Recharger()
        {
            if (Pret)
                await ChargerListe();
        }

        protected Task ChargerListe() => _serie.Lancer(() => Lecture(async () => Afficher(await Lire())));

        protected void Afficher(List<T> elements, int? selectionner = null)
        {
            int? garde = selectionner ?? _idEnEdition;
            Liste.Clear();
            foreach (T e in elements)
                Liste.Add(e);
            T? trouve = garde == null ? null : Liste.FirstOrDefault(e => IdDe(e) == garde);
            if (trouve != null)
                Selection = trouve;
            else
            {
                _selection = null;
                OnPropertyChanged(nameof(Selection));
                if (garde != null)
                    Nouveau();
            }
            MessageStatut = Resume(elements);
        }

        protected virtual string Resume(List<T> elements) => $"{elements.Count} élément(s)";

        protected void Nouveau()
        {
            _idEnEdition = null;
            _selection = null;
            OnPropertyChanged(nameof(Selection));
            Vider();
            NotifierEdition();
            SelectionChangee();
        }

        private void NotifierEdition()
        {
            OnPropertyChanged(nameof(EnModification));
            OnPropertyChanged(nameof(ASelection));
            OnPropertyChanged(nameof(TitreFormulaire));
            OnPropertyChanged(nameof(LibelleEnregistrer));
            CommandManager.InvalidateRequerySuggested();
        }

        private async Task Enregistrer()
        {
            bool creation = _idEnEdition == null;
            int id = 0;
            if (await Executer(async () => id = await Sauver(_idEnEdition),
                    creation ? "Ajouté avec succès." : "Modifications enregistrées."))
                Afficher(await Lire(), id);
        }

        /// <summary>Action sur l'élément sélectionné (changer d'état...), puis rechargement.</summary>
        protected async Task Agir(Func<Task> action, string succes)
        {
            if (await Executer(action, succes))
                Afficher(await Lire());
        }
    }
}
