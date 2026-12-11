using System.Windows;

namespace AgenceBus.App.Views.Admin.Dialogs;

// Rôle : Création / modification d'un voyage (trajet, date, bus, chauffeur).
// Ouverte par DialogueViewModel.Afficher(new VoyageEditDialog(), vm).
public partial class VoyageEditDialog : Window
{
    public VoyageEditDialog()
    {
        InitializeComponent();
    }
}
