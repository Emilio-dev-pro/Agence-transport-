using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Models;
using AgenceBus.Core.Services;
using Microsoft.Win32;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>
    /// Paramètres de l'agence : coordonnées et logo (imprimés sur les factures
    /// et reçus), taux de taxe, délais d'expiration des réservations, marge
    /// entre deux voyages d'un même bus.
    /// </summary>
    public class ParametresViewModel : EcranViewModel
    {
        private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

        private string _nomAgence = string.Empty;
        private string _adresse = string.Empty;
        private string _telephone = string.Empty;
        private string _email = string.Empty;
        private string _contribuable = string.Empty;
        private string _registre = string.Empty;
        private string _devise = "FCFA";
        private string _tauxTaxe = string.Empty;
        private string _delaiExpiration = string.Empty;
        private string _delaiDerniereMinute = string.Empty;
        private string _marge = string.Empty;
        private string _conditions = string.Empty;
        private byte[]? _logo;
        private bool _logoChange;
        private BitmapImage? _apercuLogo;

        public ParametresViewModel()
        {
            EnregistrerParametresCommand = new AsyncCommand(Enregistrer);
            ChoisirLogoCommand = new RelayCommand(_ => ChoisirLogo());
            RetirerLogoCommand = new RelayCommand(_ => { _logo = null; _logoChange = true; ApercuLogo = null; }, _ => _logo != null);
        }

        public string NomAgence { get => _nomAgence; set => SetProperty(ref _nomAgence, value); }
        public string AdresseAgence { get => _adresse; set => SetProperty(ref _adresse, value); }
        public string TelephoneAgence { get => _telephone; set => SetProperty(ref _telephone, value); }
        public string Email { get => _email; set => SetProperty(ref _email, value); }
        public string NumeroContribuable { get => _contribuable; set => SetProperty(ref _contribuable, value); }
        public string RegistreCommerce { get => _registre; set => SetProperty(ref _registre, value); }
        public string Devise { get => _devise; set => SetProperty(ref _devise, value); }
        public string TauxTaxe { get => _tauxTaxe; set => SetProperty(ref _tauxTaxe, value); }
        public string DelaiExpiration { get => _delaiExpiration; set => SetProperty(ref _delaiExpiration, value); }
        public string DelaiDerniereMinute { get => _delaiDerniereMinute; set => SetProperty(ref _delaiDerniereMinute, value); }
        public string MargeEntreVoyages { get => _marge; set => SetProperty(ref _marge, value); }
        public string ConditionsGenerales { get => _conditions; set => SetProperty(ref _conditions, value); }
        public BitmapImage? ApercuLogo { get => _apercuLogo; private set => SetProperty(ref _apercuLogo, value); }

        public ICommand EnregistrerParametresCommand { get; }
        public ICommand ChoisirLogoCommand { get; }
        public ICommand RetirerLogoCommand { get; }

        public override async Task Charger()
        {
            await Lecture(async () =>
            {
                ParametreAgence p = await Donnees.Avec(db => new ParametreService(db).Obtenir());
                NomAgence = p.NomAgence;
                AdresseAgence = p.Adresse;
                TelephoneAgence = p.Telephone;
                Email = p.Email;
                NumeroContribuable = p.NumeroContribuable;
                RegistreCommerce = p.RegistreCommerce;
                Devise = p.Devise;
                TauxTaxe = p.TauxTaxe.ToString("0.##", Fr);
                DelaiExpiration = p.DelaiExpirationAvantDepartHeures.ToString();
                DelaiDerniereMinute = p.DelaiDernierMinuteMinutes.ToString();
                MargeEntreVoyages = p.MargeEntreVoyagesHeures.ToString();
                ConditionsGenerales = p.ConditionsGenerales;
                _logo = p.Logo;
                ApercuLogo = Image(_logo);
            });
        }

        private static BitmapImage? Image(byte[]? octets)
        {
            if (octets is not { Length: > 0 })
                return null;
            try
            {
                var img = new BitmapImage();
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.StreamSource = new MemoryStream(octets);
                img.EndInit();
                img.Freeze();
                return img;
            }
            catch
            {
                return null;
            }
        }

        private void ChoisirLogo()
        {
            var dlg = new OpenFileDialog { Title = "Logo de l'agence", Filter = "Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg" };
            if (dlg.ShowDialog() != true)
                return;
            byte[] octets = File.ReadAllBytes(dlg.FileName);
            BitmapImage? img = Image(octets);
            if (img == null)
            {
                MessageErreur = "Ce fichier n'est pas une image valide.";
                return;
            }
            _logo = octets;
            _logoChange = true;
            ApercuLogo = img;
            MessageSucces = "Nouveau logo choisi : cliquez sur « Enregistrer » pour l'appliquer aux prochains documents.";
        }

        private static int Entier(string texte, string champ)
            => int.TryParse(texte.Trim(), out int n) ? n : throw new InvalidOperationException($"{champ} : nombre entier attendu.");

        private async Task Enregistrer()
        {
            await Executer(async () =>
            {
                if (!decimal.TryParse(TauxTaxe.Trim().Replace('.', ','), NumberStyles.Number, Fr, out decimal taux))
                    throw new InvalidOperationException("Taux de taxe : nombre attendu (ex. 19,25).");
                var saisie = new ParametreAgence
                {
                    NomAgence = NomAgence,
                    Adresse = AdresseAgence,
                    Telephone = TelephoneAgence,
                    Email = Email,
                    NumeroContribuable = NumeroContribuable,
                    RegistreCommerce = RegistreCommerce,
                    Devise = Devise,
                    TauxTaxe = taux,
                    DelaiExpirationAvantDepartHeures = Entier(DelaiExpiration, "Délai d'expiration"),
                    DelaiDernierMinuteMinutes = Entier(DelaiDerniereMinute, "Délai de dernière minute"),
                    MargeEntreVoyagesHeures = Entier(MargeEntreVoyages, "Marge entre voyages"),
                    ConditionsGenerales = ConditionsGenerales,
                    Logo = _logo
                };
                await Donnees.Avec(db => new ParametreService(db).Enregistrer(saisie, _logoChange, Donnees.Moi));
                _logoChange = false;
            }, "Paramètres enregistrés : ils s'appliquent aux prochaines réservations et aux prochains documents.");
        }
    }
}
