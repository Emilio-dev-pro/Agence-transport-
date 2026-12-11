using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AgenceBus.App.Controls
{
    /// <summary>
    /// Plan des sièges cliquable. Plan : le PlanSieges à afficher.
    /// SiegeCliqueCommand : reçoit le numéro du siège cliqué.
    /// LectureSeule : consultation (vue admin), clic sans effet.
    /// </summary>
    public partial class SeatMapControl : UserControl
    {
        public static readonly DependencyProperty PlanProperty =
            DependencyProperty.Register(nameof(Plan), typeof(PlanSieges), typeof(SeatMapControl));

        public static readonly DependencyProperty SiegeCliqueCommandProperty =
            DependencyProperty.Register(nameof(SiegeCliqueCommand), typeof(ICommand), typeof(SeatMapControl));

        public static readonly DependencyProperty LectureSeuleProperty =
            DependencyProperty.Register(nameof(LectureSeule), typeof(bool), typeof(SeatMapControl), new PropertyMetadata(false));

        public PlanSieges? Plan
        {
            get => (PlanSieges?)GetValue(PlanProperty);
            set => SetValue(PlanProperty, value);
        }

        public ICommand? SiegeCliqueCommand
        {
            get => (ICommand?)GetValue(SiegeCliqueCommandProperty);
            set => SetValue(SiegeCliqueCommandProperty, value);
        }

        public bool LectureSeule
        {
            get => (bool)GetValue(LectureSeuleProperty);
            set => SetValue(LectureSeuleProperty, value);
        }

        public SeatMapControl()
        {
            InitializeComponent();
        }
    }
}
