using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace AgenceBus.App.Helpers
{
    public class StatutToCouleurConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string statut = value?.ToString()?.ToLowerInvariant() ?? string.Empty;

            return statut switch
            {
                "payee" or "disponible" or "actif" or "termine" or "emise"
                    => new SolidColorBrush(Color.FromRgb(21, 128, 61)),   // Vert
                "enattentepaiement" or "planifie" or "encours"
                    => new SolidColorBrush(Color.FromRgb(180, 83, 9)),    // Orange
                "annulee" or "annule" or "expiree" or "enmaintenance" or "indisponible"
                    => new SolidColorBrush(Color.FromRgb(185, 28, 28)),   // Rouge
                _   => new SolidColorBrush(Color.FromRgb(107, 114, 128))  // Gris par défaut
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}