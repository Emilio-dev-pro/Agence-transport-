using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AgenceBus.App.Helpers
{
    /// <summary>Boîtes de dialogue simples (confirmation, saisie d'un texte).</summary>
    public static class Dialogues
    {
        // Tests automatisés uniquement (positionné par réflexion) : réponses
        // données à la place de l'utilisateur, aucune fenêtre affichée.
        private static System.Collections.Generic.Queue<string?>? _reponsesTest;

        private static Window? Proprietaire
            => Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
               ?? Application.Current?.MainWindow;

        public static bool Confirmer(string message, string titre = "Confirmation")
        {
            if (_reponsesTest != null)
                return _reponsesTest.Count > 0 && _reponsesTest.Dequeue() == "oui";
            return Afficher(message, titre, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        public static void Info(string message, string titre = "Information")
            => Afficher(message, titre, MessageBoxButton.OK, MessageBoxImage.Information);

        public static void Erreur(string message, string titre = "Erreur")
            => Afficher(message, titre, MessageBoxButton.OK, MessageBoxImage.Warning);

        private static MessageBoxResult Afficher(string message, string titre, MessageBoxButton boutons, MessageBoxImage image)
        {
            if (_reponsesTest != null)
            {
                System.Console.WriteLine($"   [{titre}] {message}");
                return MessageBoxResult.OK;
            }
            Window? w = Proprietaire;
            return w != null && w.IsVisible
                ? MessageBox.Show(w, message, titre, boutons, image)
                : MessageBox.Show(message, titre, boutons, image);
        }

        /// <summary>
        /// Demande un texte (ex. motif d'annulation, nouveau mot de passe).
        /// Renvoie null si l'utilisateur annule.
        /// </summary>
        public static string? DemanderTexte(string titre, string question, string valeur = "",
            bool obligatoire = false, bool motDePasse = false)
        {
            if (_reponsesTest != null)
                return _reponsesTest.Count > 0 ? _reponsesTest.Dequeue() : null;
            var fenetre = new Window
            {
                Title = titre,
                Width = 440,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Proprietaire is { IsVisible: true } p ? p : null,
                ShowInTaskbar = false,
                Background = Brushes.White
            };

            var pile = new StackPanel { Margin = new Thickness(18) };
            pile.Children.Add(new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });

            Control champ;
            if (motDePasse)
                champ = new PasswordBox { Padding = new Thickness(6, 5, 6, 5) };
            else
                champ = new TextBox { Text = valeur, Padding = new Thickness(6, 5, 6, 5) };
            pile.Children.Add(champ);

            var erreur = new TextBlock { Foreground = Brushes.Firebrick, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
            pile.Children.Add(erreur);

            var boutons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            var ok = new Button { Content = "Valider", IsDefault = true, Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(0, 0, 8, 0) };
            var annuler = new Button { Content = "Annuler", IsCancel = true, Padding = new Thickness(14, 6, 14, 6) };
            boutons.Children.Add(ok);
            boutons.Children.Add(annuler);
            pile.Children.Add(boutons);
            fenetre.Content = pile;

            string Lire() => champ is PasswordBox pb ? pb.Password : ((TextBox)champ).Text;
            ok.Click += (_, _) =>
            {
                if (obligatoire && string.IsNullOrWhiteSpace(Lire()))
                {
                    erreur.Text = "Ce champ est obligatoire.";
                    erreur.Visibility = Visibility.Visible;
                    return;
                }
                fenetre.DialogResult = true;
            };
            fenetre.Loaded += (_, _) => champ.Focus();

            return fenetre.ShowDialog() == true ? Lire() : null;
        }
    }
}
