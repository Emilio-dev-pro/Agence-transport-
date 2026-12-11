using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using AgenceBus.Core.Enums;

namespace AgenceBus.App.Helpers
{
    /// <summary>Libellés français des états et types (jamais les noms techniques à l'écran).</summary>
    public static class Libelles
    {
        public static string De(object? valeur) => valeur switch
        {
            StatutVoyage.Planifie => "Planifié",
            StatutVoyage.EnCours => "En cours",
            StatutVoyage.Termine => "Terminé",
            StatutVoyage.Annule => "Annulé",
            StatutReservation.EnAttentePaiement => "À payer",
            StatutReservation.Payee => "Payée",
            StatutReservation.Annulee => "Annulée",
            StatutReservation.Expiree => "Expirée",
            ModePaiement.Especes => "Espèces",
            ModePaiement.MobileMoney => "Mobile Money",
            StatutBus.Disponible => "Disponible",
            StatutBus.EnMaintenance => "En maintenance",
            StatutChauffeur.Actif => "Actif",
            StatutChauffeur.Indisponible => "Indisponible",
            PostePersonnel.Admin => "Administrateur",
            PostePersonnel.CaissierReservation => "Caissier réservation",
            PostePersonnel.CaissierPaiement => "Caissier paiement",
            PostePersonnel.Chauffeur => "Chauffeur",
            RoleUtilisateur r => AgenceBus.Core.Session.SessionManager.LibelleRole(r),
            TypeBus t => t.ToString(),
            bool b => b ? "Actif" : "Inactif",
            null => string.Empty,
            _ => valeur.ToString() ?? string.Empty
        };

        public static string Montant(decimal montant) =>
            montant.ToString(montant == decimal.Truncate(montant) ? "N0" : "N2", CultureInfo.GetCultureInfo("fr-FR"))
                   .Replace(' ', ' ').Replace(' ', ' ') + " FCFA";

        public static string Duree(int minutes) => minutes >= 60 ? $"{minutes / 60} h {minutes % 60:00}" : $"{minutes} min";
    }

    /// <summary>Une valeur et son libellé, pour les listes déroulantes ("Tous" = null).</summary>
    public class Choix<T>
    {
        public Choix(T? valeur, string libelle)
        {
            Valeur = valeur;
            Libelle = libelle;
        }

        public T? Valeur { get; }
        public string Libelle { get; }
        public override string ToString() => Libelle;

        public static List<Choix<T>> DeEnum(string? libelleTous = null)
        {
            var liste = new List<Choix<T>>();
            if (libelleTous != null)
                liste.Add(new Choix<T>(default, libelleTous));
            Type type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            liste.AddRange(Enum.GetValues(type).Cast<object>().Select(v => new Choix<T>((T)v, Libelles.De(v))));
            return liste;
        }
    }

    /// <summary>Convertisseur XAML : enum -> libellé français.</summary>
    public class LibelleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => Libelles.De(value);
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Convertisseur XAML : montant -> "12 500 FCFA".</summary>
    public class MontantConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is decimal d ? Libelles.Montant(d) : string.Empty;
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Convertisseur XAML : vrai -> visible ; "Inverse" en paramètre pour l'inverse. Accepte aussi null/texte vide.</summary>
    public class VisibiliteConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool vrai = value switch
            {
                bool b => b,
                string s => !string.IsNullOrWhiteSpace(s),
                int i => i != 0,
                null => false,
                _ => true
            };
            if ("Inverse".Equals(parameter))
                vrai = !vrai;
            return vrai ? Visibility.Visible : Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}

namespace AgenceBus.App.Helpers
{
    /// <summary>Convertisseur XAML : tarifs d'un trajet -> prix de la classe donnée en paramètre ("Economy"...).</summary>
    public class TarifConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is IEnumerable<AgenceBus.Core.Models.Tarif> tarifs
                && Enum.TryParse(parameter as string, out TypeBus type))
            {
                var t = tarifs.FirstOrDefault(x => x.TypeBus == type);
                return t == null ? "-" : Libelles.Montant(t.Prix);
            }
            return string.Empty;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
