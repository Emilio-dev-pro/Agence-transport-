using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace AgenceBus.App.Helpers
{
    /// <summary>
    /// Commande asynchrone : désactivée pendant son exécution (pas de double
    /// clic qui créerait deux réservations).
    /// </summary>
    public class AsyncCommand : ICommand
    {
        private readonly Func<object?, Task> _execute;
        private readonly Func<object?, bool>? _canExecute;
        private bool _enCours;

        public AsyncCommand(Func<object?, Task> execute, Func<object?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public AsyncCommand(Func<Task> execute, Func<bool>? canExecute = null)
            : this(_ => execute(), canExecute == null ? null : _ => canExecute())
        {
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) => !_enCours && (_canExecute == null || _canExecute(parameter));

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter))
                return;
            _enCours = true;
            CommandManager.InvalidateRequerySuggested();
            try
            {
                await _execute(parameter);
            }
            catch (Exception ex)
            {
                Dialogues.Erreur(Erreurs.Traduire(ex));
            }
            finally
            {
                _enCours = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }
}
