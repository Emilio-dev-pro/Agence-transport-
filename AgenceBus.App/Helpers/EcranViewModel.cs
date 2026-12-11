using System.Collections.Generic;
using System;
using System.Threading.Tasks;
using System.Windows;

namespace AgenceBus.App.Helpers
{
    /// <summary>
    /// Base des écrans : indicateur "occupé", messages de succès / d'erreur
    /// affichés dans l'écran, rafraîchissement automatique facultatif.
    /// Les règles de gestion restent dans les services : l'écran ne fait
    /// qu'appeler, afficher et traduire les erreurs.
    /// </summary>
    public abstract class EcranViewModel : ViewModelBase
    {
        private int _enCours;
        private bool _remplacement;

        /// <summary>
        /// Vrai pendant le remplacement d'une liste (rafraîchissement). La grille
        /// liée "désélectionne" alors un instant (SelectedItem = null) : les
        /// propriétés de sélection doivent ignorer ce changement, sinon la saisie
        /// en cours (montant remis, passagers...) serait effacée toutes les 5 s.
        /// </summary>
        protected bool EnRemplacement => _remplacement;

        /// <summary>Remplace le contenu d'une liste affichée sans perdre la sélection ni la saisie.</summary>
        protected void RemplacerListe<T>(System.Collections.ObjectModel.ObservableCollection<T> cible, IEnumerable<T> elements)
        {
            _remplacement = true;
            try
            {
                cible.Clear();
                foreach (T e in elements)
                    cible.Add(e);
            }
            finally
            {
                _remplacement = false;
            }
        }
        private string _messageSucces = string.Empty;
        private string _messageErreur = string.Empty;
        private RefreshTimer? _minuteur;
        private bool _rafraichissementEnCours;

        /// <summary>Vrai pendant une action ou un chargement (boutons désactivés).</summary>
        public bool Occupe => _enCours > 0;

        public string MessageSucces
        {
            get => _messageSucces;
            set
            {
                if (SetProperty(ref _messageSucces, value))
                    OnPropertyChanged(nameof(AMessageSucces));
            }
        }

        public string MessageErreur
        {
            get => _messageErreur;
            set
            {
                if (SetProperty(ref _messageErreur, value))
                    OnPropertyChanged(nameof(AMessageErreur));
            }
        }

        public bool AMessageSucces => !string.IsNullOrEmpty(MessageSucces);
        public bool AMessageErreur => !string.IsNullOrEmpty(MessageErreur);

        /// <summary>Appelé quand l'écran s'affiche (premier chargement).</summary>
        public virtual Task Charger() => Task.CompletedTask;

        /// <summary>Rafraîchissement automatique (toutes les 5 s) : à redéfinir si besoin.</summary>
        protected virtual Task Rafraichir() => Task.CompletedTask;

        /// <summary>Démarre le minuteur de rafraîchissement (écrans "temps réel").</summary>
        protected void ActiverRafraichissement(int secondes = 5)
        {
            _minuteur ??= new RefreshTimer(async () =>
            {
                // Pas de rafraîchissement pendant une action ou si le précédent n'est pas fini
                if (Occupe || _rafraichissementEnCours)
                    return;
                _rafraichissementEnCours = true;
                try { await Rafraichir(); }
                catch { /* silencieux : la prochaine action affichera l'erreur */ }
                finally { _rafraichissementEnCours = false; }
            }, secondes);
            _minuteur.Start();
        }

        /// <summary>Appelé quand on quitte l'écran.</summary>
        public virtual void Quitter() => _minuteur?.Stop();

        /// <summary>
        /// Exécute une ACTION (enregistrer, encaisser, annuler...) : refusée si
        /// une autre action est en cours (pas de double clic), efface les
        /// messages, affiche l'erreur traduite si elle échoue. Renvoie vrai si réussi.
        /// </summary>
        protected async Task<bool> Executer(Func<Task> action, string? succes = null)
        {
            if (_actionEnCours)
                return false;
            _actionEnCours = true;
            MessageErreur = string.Empty;
            MessageSucces = string.Empty;
            try
            {
                return await Lancer(action, succes);
            }
            finally
            {
                _actionEnCours = false;
            }
        }

        private bool _actionEnCours;

        /// <summary>
        /// LECTURE (recharger une liste, un plan...) : jamais bloquée par une
        /// action, ne touche pas au message de succès (ex. "Réservation
        /// enregistrée" reste affiché après le rechargement).
        /// </summary>
        protected Task<bool> Lecture(Func<Task> lecture) => Lancer(lecture, null);

        private async Task<bool> Lancer(Func<Task> action, string? succes)
        {
            _enCours++;
            OnPropertyChanged(nameof(Occupe));
            try
            {
                await action();
                if (succes != null)
                    MessageSucces = succes;
                return true;
            }
            catch (Exception ex)
            {
                MessageErreur = Erreurs.Traduire(ex);
                return false;
            }
            finally
            {
                _enCours--;
                OnPropertyChanged(nameof(Occupe));
                CommandManagerHelper.Rafraichir();
            }
        }
    }

    /// <summary>
    /// Chargements en série : si un chargement est demandé pendant qu'un autre
    /// tourne (filtres changés vite), on relance une fois à la fin, avec les
    /// derniers filtres. Aucune demande n'est perdue, aucun résultat périmé.
    /// </summary>
    public class Serie
    {
        private bool _enCours;
        private bool _relancer;

        public async Task Lancer(Func<Task> chargement)
        {
            if (_enCours)
            {
                _relancer = true;
                return;
            }
            _enCours = true;
            try
            {
                do
                {
                    _relancer = false;
                    await chargement();
                }
                while (_relancer);
            }
            finally
            {
                _enCours = false;
            }
        }
    }

    internal static class CommandManagerHelper
    {
        public static void Rafraichir()
            => Application.Current?.Dispatcher.BeginInvoke(new Action(System.Windows.Input.CommandManager.InvalidateRequerySuggested));
    }
}
