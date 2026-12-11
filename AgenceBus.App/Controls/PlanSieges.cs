using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AgenceBus.App.Helpers;
using AgenceBus.Core.Dtos;

namespace AgenceBus.App.Controls
{
    public enum EtatSiege
    {
        Libre,
        Selectionne,
        Reserve,   // occupé, réservation pas encore payée
        Paye       // occupé, réservation payée
    }

    /// <summary>Un siège du plan (ou l'allée centrale si EstAllee).</summary>
    public class SiegeViewModel : ViewModelBase
    {
        private EtatSiege _etat;
        private string _infobulle = string.Empty;

        public int Numero { get; init; }
        public bool EstAllee { get; init; }

        public EtatSiege Etat
        {
            get => _etat;
            set
            {
                if (SetProperty(ref _etat, value))
                    OnPropertyChanged(nameof(EstOccupe));
            }
        }

        public bool EstOccupe => Etat is EtatSiege.Reserve or EtatSiege.Paye;

        public string Infobulle
        {
            get => _infobulle;
            set => SetProperty(ref _infobulle, value);
        }
    }

    /// <summary>
    /// Plan des sièges d'un voyage : 2 sièges, l'allée, 2 sièges par rangée,
    /// numérotés de 1 à la capacité du bus. Garde la sélection du caissier
    /// quand le plan est rafraîchi.
    /// </summary>
    public class PlanSieges : ViewModelBase
    {
        public const int SiegesParRangee = 4;

        private readonly Dictionary<int, SiegeViewModel> _parNumero = new();

        public ObservableCollection<SiegeViewModel> Cases { get; } = new();

        public int Capacite => _parNumero.Count;
        public int NbLibres => _parNumero.Values.Count(s => !s.EstOccupe);
        public int NbOccupes => _parNumero.Values.Count(s => s.EstOccupe);
        public string Resume => Capacite == 0 ? string.Empty : $"{NbLibres} libre(s) sur {Capacite} places";

        public IReadOnlyList<int> Selection =>
            _parNumero.Values.Where(s => s.Etat == EtatSiege.Selectionne).Select(s => s.Numero).OrderBy(n => n).ToList();

        /// <summary>
        /// Met à jour le plan avec l'état de la base. Renvoie les sièges qui
        /// étaient sélectionnés mais viennent d'être pris par un autre caissier.
        /// </summary>
        public List<int> Charger(IReadOnlyList<SiegeDto> sieges)
        {
            var perdus = new List<int>();
            if (sieges.Count != _parNumero.Count)
            {
                // Nouveau voyage (ou autre bus) : on reconstruit la grille
                _parNumero.Clear();
                Cases.Clear();
                foreach (SiegeDto s in sieges.OrderBy(x => x.Numero))
                {
                    int place = (s.Numero - 1) % SiegesParRangee;
                    if (place == 2)
                        Cases.Add(new SiegeViewModel { EstAllee = true });
                    var vm = new SiegeViewModel { Numero = s.Numero };
                    _parNumero[s.Numero] = vm;
                    Cases.Add(vm);
                }
            }

            foreach (SiegeDto s in sieges)
            {
                SiegeViewModel vm = _parNumero[s.Numero];
                if (s.Occupe)
                {
                    if (vm.Etat == EtatSiege.Selectionne)
                        perdus.Add(s.Numero);
                    vm.Etat = s.EstPaye ? EtatSiege.Paye : EtatSiege.Reserve;
                    vm.Infobulle = $"Siège {s.Numero} : {s.NomPassager} ({s.ReferenceReservation}, "
                                   + (s.EstPaye ? "payé)" : "à payer)");
                }
                else
                {
                    if (vm.Etat != EtatSiege.Selectionne)
                        vm.Etat = EtatSiege.Libre;
                    vm.Infobulle = $"Siège {s.Numero} : libre";
                }
            }

            Notifier();
            return perdus;
        }

        /// <summary>Sélectionne / désélectionne un siège libre. Renvoie faux si le siège est occupé.</summary>
        public bool Basculer(int numero)
        {
            if (!_parNumero.TryGetValue(numero, out SiegeViewModel? s) || s.EstOccupe)
                return false;
            s.Etat = s.Etat == EtatSiege.Selectionne ? EtatSiege.Libre : EtatSiege.Selectionne;
            Notifier();
            return true;
        }

        public void ViderSelection()
        {
            foreach (SiegeViewModel s in _parNumero.Values.Where(s => s.Etat == EtatSiege.Selectionne))
                s.Etat = EtatSiege.Libre;
            Notifier();
        }

        public void Vider()
        {
            _parNumero.Clear();
            Cases.Clear();
            Notifier();
        }

        private void Notifier()
        {
            OnPropertyChanged(nameof(Capacite));
            OnPropertyChanged(nameof(NbLibres));
            OnPropertyChanged(nameof(NbOccupes));
            OnPropertyChanged(nameof(Resume));
            OnPropertyChanged(nameof(Selection));
        }
    }
}
