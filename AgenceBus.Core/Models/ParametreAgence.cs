// Propriétaire : Membre 1
// Table ParametreAgence : UNE seule ligne (Id = 1), partagée par tous les PC.
// Créée au premier démarrage par DbInitializer si elle n'existe pas.
// Les valeurs par défaut ci-dessous sont celles du plan du projet.

namespace AgenceBus.Core.Models;

public class ParametreAgence
{
    public int Id { get; set; }

    // En-tête des factures et reçus
    public string NomAgence { get; set; } = string.Empty;
    public string Adresse { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NumeroContribuable { get; set; } = string.Empty;
    public string RegistreCommerce { get; set; } = string.Empty;
    public byte[]? Logo { get; set; }
    public string Devise { get; set; } = "FCFA";

    // Taux en pourcentage (ex. 19.25). Les tarifs sont TTC.
    public decimal TauxTaxe { get; set; }

    // Une réservation non payée expire ce nombre d'heures avant le départ
    public int DelaiExpirationAvantDepartHeures { get; set; } = 2;

    // Délai de paiement si on réserve moins de DelaiExpirationAvantDepartHeures
    // avant le départ
    public int DelaiDernierMinuteMinutes { get; set; } = 30;

    // Marge minimale entre deux voyages d'un même bus ou chauffeur
    public int MargeEntreVoyagesHeures { get; set; } = 2;

    // Pied de page des factures (annulation, bagages, pièce d'identité...)
    public string ConditionsGenerales { get; set; } = string.Empty;
}
