using System.Configuration;
using System.Data;
using System.Windows;
using System;
namespace AgenceBus.App
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += (_, args) =>
            {
                MessageBox.Show(
                    args.Exception.ToString(),
                    "Erreur au démarrage / exécution",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                args.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                if (args.ExceptionObject is Exception ex)
                {
                    MessageBox.Show(
                        ex.ToString(),
                        "Erreur critique non gérée",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            };

            base.OnStartup(e);
        }
    }
}