using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace AgenceBus.App.Helpers
{
    /// <summary>
    /// Base des fenêtres de saisie (créer / modifier) : "Enregistrer" appelle
    /// le service ; la fenêtre ne se ferme que si l'enregistrement réussit,
    /// sinon l'erreur s'affiche dans la fenêtre.
    /// </summary>
    public abstract class DialogueViewModel : EcranViewModel
    {
        public event Action<bool>? DemandeFermeture;

        protected DialogueViewModel()
        {
            EnregistrerCommand = new AsyncCommand(async () =>
            {
                if (await Executer(Enregistrer))
                    DemandeFermeture?.Invoke(true);
            }, () => !Occupe);
            AnnulerCommand = new RelayCommand(_ => DemandeFermeture?.Invoke(false));
        }

        public abstract string Titre { get; }
        public ICommand EnregistrerCommand { get; }
        public ICommand AnnulerCommand { get; }

        protected abstract Task Enregistrer();

        /// <summary>Ouvre la fenêtre (modale) et renvoie vrai si l'enregistrement a réussi.</summary>
        public static bool Afficher(Window fenetre, DialogueViewModel vm)
        {
            fenetre.DataContext = vm;
            fenetre.Owner = Application.Current?.MainWindow is { IsVisible: true } m ? m : null;
            fenetre.WindowStartupLocation = fenetre.Owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
            fenetre.ShowInTaskbar = false;
            vm.DemandeFermeture += ok =>
            {
                try { fenetre.DialogResult = ok; }
                catch (InvalidOperationException) { fenetre.Close(); }
            };
            fenetre.Loaded += async (_, _) => await vm.Charger();
            return fenetre.ShowDialog() == true;
        }
    }
}
