using System.Windows;
using System.Windows.Controls;

namespace AgenceBus.App.Controls
{
    public partial class MapControl : UserControl
    {
        public static readonly DependencyProperty VilleDepartProperty =
            DependencyProperty.Register(nameof(VilleDepart), typeof(string), typeof(MapControl), new PropertyMetadata("Yaoundé"));

        public static readonly DependencyProperty VilleArriveeProperty =
            DependencyProperty.Register(nameof(VilleArrivee), typeof(string), typeof(MapControl), new PropertyMetadata("Douala"));

        public string VilleDepart
        {
            get => (string)GetValue(VilleDepartProperty);
            set => SetValue(VilleDepartProperty, value);
        }

        public string VilleArrivee
        {
            get => (string)GetValue(VilleArriveeProperty);
            set => SetValue(VilleArriveeProperty, value);
        }

        public MapControl()
        {
            InitializeComponent();
        }
    }
}