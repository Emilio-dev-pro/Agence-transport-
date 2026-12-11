using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AgenceBus.App.Helpers
{
    /// <summary>
    /// Propriété attachée : double-clic sur une ligne d'un tableau = exécuter
    /// une commande (ex. ouvrir le PDF, modifier l'élément).
    /// Usage : helpers:DoubleClic.Commande="{Binding OuvrirCommand}"
    /// </summary>
    public static class DoubleClic
    {
        public static readonly DependencyProperty CommandeProperty =
            DependencyProperty.RegisterAttached("Commande", typeof(ICommand), typeof(DoubleClic),
                new PropertyMetadata(null, (d, e) =>
                {
                    if (d is not Control c)
                        return;
                    c.MouseDoubleClick -= SurDoubleClic;
                    if (e.NewValue != null)
                        c.MouseDoubleClick += SurDoubleClic;
                }));

        public static ICommand? GetCommande(DependencyObject d) => (ICommand?)d.GetValue(CommandeProperty);
        public static void SetCommande(DependencyObject d, ICommand? value) => d.SetValue(CommandeProperty, value);

        private static void SurDoubleClic(object sender, MouseButtonEventArgs e)
        {
            // Seulement sur une ligne (pas sur l'en-tête ni la barre de défilement)
            for (DependencyObject? o = e.OriginalSource as DependencyObject; o != null; o = VisualTreeHelper.GetParent(o))
            {
                if (o is DataGridRow or ListBoxItem)
                {
                    ICommand? cmd = GetCommande((DependencyObject)sender);
                    if (cmd?.CanExecute(null) == true)
                        cmd.Execute(null);
                    return;
                }
                if (o is System.Windows.Controls.Primitives.DataGridColumnHeader or System.Windows.Controls.Primitives.ScrollBar)
                    return;
            }
        }
    }
}
