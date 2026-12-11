using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Services;

namespace AgenceBus.App.ViewModels.Admin
{
    /// <summary>
    /// Factures et reçus : recherche et réimpression (PDF enregistré à l'émission).
    /// Admin : les deux ; caissier réservation : factures ; caissier paiement : reçus.
    /// </summary>
    public class DocumentsViewModel : EcranViewModel
    {
        private readonly TypeDocument? _typeImpose;
        private string _rechercheDocument = string.Empty;
        private Choix<TypeDocument?>? _type;
        private DateTime? _du = DateTime.Today.AddDays(-30);
        private DateTime? _au;
        private DocumentListItemDto? _documentSelectionne;
        private string _messageStatut = string.Empty;
        private bool _pret;

        public DocumentsViewModel(TypeDocument? typeImpose)
        {
            _typeImpose = typeImpose;
            Types = new List<Choix<TypeDocument?>>
            {
                new(null, "Factures et reçus"),
                new(TypeDocument.Facture, "Factures"),
                new(TypeDocument.Recu, "Reçus")
            };
            _type = Types.First(t => t.Valeur == typeImpose);

            ActualiserCommand = new AsyncCommand(ChargerListe);
            OuvrirCommand = new AsyncCommand(Ouvrir, () => DocumentSelectionne != null);
        }

        public string Titre => _typeImpose switch
        {
            TypeDocument.Facture => "Factures",
            TypeDocument.Recu => "Reçus de paiement",
            _ => "Factures et reçus"
        };

        public bool ChoixType => _typeImpose == null;
        public List<Choix<TypeDocument?>> Types { get; }
        public ObservableCollection<DocumentListItemDto> Documents { get; } = new();

        public string RechercheDocument { get => _rechercheDocument; set { if (SetProperty(ref _rechercheDocument, value)) _ = Recharger(); } }
        public Choix<TypeDocument?>? Type { get => _type; set { if (SetProperty(ref _type, value)) _ = Recharger(); } }
        public DateTime? Du { get => _du; set { if (SetProperty(ref _du, value)) _ = Recharger(); } }
        public DateTime? Au { get => _au; set { if (SetProperty(ref _au, value)) _ = Recharger(); } }
        public string MessageStatut { get => _messageStatut; private set => SetProperty(ref _messageStatut, value); }

        public DocumentListItemDto? DocumentSelectionne
        {
            get => _documentSelectionne;
            set => SetProperty(ref _documentSelectionne, value);
        }

        public ICommand ActualiserCommand { get; }
        public ICommand OuvrirCommand { get; }

        public override async Task Charger()
        {
            _pret = true;
            await ChargerListe();
        }

        private async Task Recharger()
        {
            if (_pret)
                await ChargerListe();
        }

        private readonly Serie _serie = new();

        private Task ChargerListe() => _serie.Lancer(ChargerListeMaintenant);

        private async Task ChargerListeMaintenant()
        {
            await Lecture(async () =>
            {
                List<DocumentListItemDto> liste = await Donnees.Avec(db => new DocumentService(db).ListerDocuments(
                    string.IsNullOrWhiteSpace(RechercheDocument) ? null : RechercheDocument.Trim(),
                    _typeImpose ?? Type?.Valeur, Du, Au));
                Documents.Clear();
                foreach (DocumentListItemDto d in liste)
                    Documents.Add(d);
                MessageStatut = $"{liste.Count} document(s) - double-cliquez pour ouvrir le PDF";
            });
        }

        private async Task Ouvrir()
        {
            DocumentListItemDto? d = DocumentSelectionne;
            if (d == null)
                return;
            byte[]? pdf = null;
            if (await Executer(async () => pdf = await Donnees.Avec(db => d.Type == TypeDocument.Facture
                    ? new DocumentService(db).ObtenirFacturePdf(d.DocumentId)
                    : new DocumentService(db).ObtenirRecuPdf(d.DocumentId))))
                Pdf.Ouvrir(pdf, d.Numero);
        }
    }
}
