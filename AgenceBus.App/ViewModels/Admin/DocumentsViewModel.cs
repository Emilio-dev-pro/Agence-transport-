using System;
using System.Collections.ObjectModel;
using System.Windows;
using AgenceBus.App.Helpers;

namespace AgenceBus.App.ViewModels.Admin
{
    public class DocumentsViewModel : ViewModelBase
    {
        private string _rechercheDocument = string.Empty;
        private object? _documentSelectionne;

        public string RechercheDocument
        {
            get => _rechercheDocument;
            set => SetProperty(ref _rechercheDocument, value);
        }

        public object? DocumentSelectionne
        {
            get => _documentSelectionne;
            set => SetProperty(ref _documentSelectionne, value);
        }

        public ObservableCollection<object> Documents { get; } = new();

        public RelayCommand RechercherCommand { get; }
        public RelayCommand ReimprimerCommand { get; }

        public DocumentsViewModel()
        {
            RechercherCommand = new RelayCommand(_ => Rechercher());
            ReimprimerCommand = new RelayCommand(_ => Reimprimer());
        }

        private void Rechercher()
        {
            // Logique de filtrage des documents à brancher sur le service / dépôt
        }

        private void Reimprimer()
        {
            if (DocumentSelectionne == null)
            {
                MessageBox.Show("Veuillez sélectionner un document à réimprimer.", "Factures et reçus");
                return;
            }

            MessageBox.Show("Réimpression envoyée.", "Factures et reçus");
        }
    }
}