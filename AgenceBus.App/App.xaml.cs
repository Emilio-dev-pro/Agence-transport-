using System.Configuration;
using System.Data;
using System.Windows;
using System;
using System.Globalization;
using System.Threading;
using System.Windows.Markup;
namespace AgenceBus.App
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Dates (jj/mm/aaaa) et nombres en français partout, quelle que
            // soit la langue de Windows du PC.
            var francais = CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.DefaultThreadCurrentCulture = francais;
            CultureInfo.DefaultThreadCurrentUICulture = francais;
            Thread.CurrentThread.CurrentCulture = francais;
            Thread.CurrentThread.CurrentUICulture = francais;
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(francais.IetfLanguageTag)));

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