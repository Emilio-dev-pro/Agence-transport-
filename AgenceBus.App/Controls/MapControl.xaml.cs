using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using AgenceBus.Core.Dtos;
using AgenceBus.Core.Models;

namespace AgenceBus.App.Controls
{
    /// <summary>
    /// Carte de simulation.
    ///   Points : tracé à dessiner (PointTrajetDto, venant de CarteService).
    ///   Villes : toutes les villes (marqueurs discrets, écran Villes).
    ///   VilleMiseEnAvantId : ville entourée (ville sélectionnée).
    ///   PositionBus : position du bus (null = pas de bus), animée.
    ///   CadrerSurTrajet : zoom sur le tracé (vrai par défaut).
    ///   ClicCarteCommand : reçoit un Point (coordonnées de l'image) au clic.
    /// </summary>
    public partial class MapControl : UserControl
    {
        private const double LargeurImage = 900, HauteurImage = 650;

        public static readonly DependencyProperty PointsProperty = Dp(nameof(Points), typeof(IEnumerable), null);
        public static readonly DependencyProperty VillesProperty = Dp(nameof(Villes), typeof(IEnumerable), null);
        public static readonly DependencyProperty VilleMiseEnAvantIdProperty = Dp(nameof(VilleMiseEnAvantId), typeof(int?), null);
        public static readonly DependencyProperty PositionBusProperty = Dp(nameof(PositionBus), typeof(Point?), null);
        public static readonly DependencyProperty CadrerSurTrajetProperty = Dp(nameof(CadrerSurTrajet), typeof(bool), true);
        public static readonly DependencyProperty ClicCarteCommandProperty =
            DependencyProperty.Register(nameof(ClicCarteCommand), typeof(ICommand), typeof(MapControl));

        private static readonly Brush Trace = new SolidColorBrush(Color.FromRgb(0x1D, 0x4E, 0xD8));
        private static readonly Brush Depart = new SolidColorBrush(Color.FromRgb(0x15, 0x80, 0x3D));
        private static readonly Brush Arrivee = new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26));
        private static readonly Brush Arret = new SolidColorBrush(Color.FromRgb(0x1E, 0x3A, 0x8A));
        private static readonly Brush Discret = new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69));
        private static readonly Brush FondEtiquette = new SolidColorBrush(Color.FromArgb(0xD8, 0xFF, 0xFF, 0xFF));

        private FrameworkElement? _bus;
        private Point? _dernierePositionBus;
        private Rect _cadre = new(0, 0, LargeurImage, HauteurImage);

        public MapControl()
        {
            InitializeComponent();
            SizeChanged += (_, e) =>
            {
                if (Math.Abs(e.PreviousSize.Width - e.NewSize.Width) > 40)
                    Dessiner();
            };
        }

        public IEnumerable? Points { get => (IEnumerable?)GetValue(PointsProperty); set => SetValue(PointsProperty, value); }
        public IEnumerable? Villes { get => (IEnumerable?)GetValue(VillesProperty); set => SetValue(VillesProperty, value); }
        public int? VilleMiseEnAvantId { get => (int?)GetValue(VilleMiseEnAvantIdProperty); set => SetValue(VilleMiseEnAvantIdProperty, value); }
        public Point? PositionBus { get => (Point?)GetValue(PositionBusProperty); set => SetValue(PositionBusProperty, value); }
        public bool CadrerSurTrajet { get => (bool)GetValue(CadrerSurTrajetProperty); set => SetValue(CadrerSurTrajetProperty, value); }
        public ICommand? ClicCarteCommand { get => (ICommand?)GetValue(ClicCarteCommandProperty); set => SetValue(ClicCarteCommandProperty, value); }

        private static DependencyProperty Dp(string nom, Type type, object? defaut)
            => DependencyProperty.Register(nom, type, typeof(MapControl),
                new PropertyMetadata(defaut, (d, e) =>
                {
                    var carte = (MapControl)d;
                    if (e.Property.Name == nameof(PositionBus))
                        carte.DeplacerBus();
                    else
                        carte.Dessiner();
                }));

        /// <summary>
        /// Taille d'un "pixel écran" en pixels de l'image : marqueurs et textes
        /// gardent la même taille à l'écran quel que soit le zoom.
        /// </summary>
        private double Unite => _cadre.Width / Math.Max(250, ActualWidth > 0 ? ActualWidth : 420);

        private void Cadrer(List<PointTrajetDto> points)
        {
            Rect r = new(0, 0, LargeurImage, HauteurImage);
            if (CadrerSurTrajet && points.Count >= 2)
            {
                double minX = points.Min(p => p.X), maxX = points.Max(p => p.X);
                double minY = points.Min(p => p.Y), maxY = points.Max(p => p.Y);
                double l = Math.Max(maxX - minX, 1) * 1.35 + 110;
                double h = Math.Max(maxY - minY, 1) * 1.35 + 90;
                // Même proportions que l'image, zoom maximal ~3x
                double ratio = LargeurImage / HauteurImage;
                if (l / h > ratio) h = l / ratio; else l = h * ratio;
                l = Math.Min(LargeurImage, Math.Max(l, 300));
                h = l / ratio;
                double x = Math.Clamp((minX + maxX) / 2 - l / 2, 0, LargeurImage - l);
                double y = Math.Clamp((minY + maxY) / 2 - h / 2, 0, HauteurImage - h);
                r = new Rect(x, y, l, h);
            }
            _cadre = r;
            Cadre.Width = r.Width;
            Cadre.Height = r.Height;
            Contenu.Margin = new Thickness(-r.X, -r.Y, 0, 0);
        }

        private void Dessiner()
        {
            Calque.Children.Clear();
            _bus = null;

            List<PointTrajetDto> points = Points?.OfType<PointTrajetDto>().Where(p => p.EstPlacee).ToList() ?? new();
            Cadrer(points);
            double u = Unite;
            var surTrace = new HashSet<int>(points.Select(p => p.VilleId));

            // Toutes les villes (discrètes), sauf celles du tracé
            foreach (Ville v in Villes?.OfType<Ville>() ?? Enumerable.Empty<Ville>())
            {
                if (surTrace.Contains(v.Id) || (v.PosX == 0 && v.PosY == 0))
                    continue;
                bool enAvant = v.Id == VilleMiseEnAvantId;
                Marqueur(v.PosX, v.PosY, enAvant ? Arrivee : Discret, (enAvant ? 7 : 4.5) * u);
                Etiquette(v.Nom, v.PosX, v.PosY, enAvant ? Arrivee : Discret, enAvant, u);
            }

            if (points.Count >= 2)
            {
                Calque.Children.Add(new Polyline
                {
                    Stroke = Brushes.White,
                    StrokeThickness = 7 * u,
                    StrokeLineJoin = PenLineJoin.Round,
                    Points = new PointCollection(points.Select(p => new Point(p.X, p.Y)))
                });
                Calque.Children.Add(new Polyline
                {
                    Stroke = Trace,
                    StrokeThickness = 4 * u,
                    StrokeLineJoin = PenLineJoin.Round,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    Points = new PointCollection(points.Select(p => new Point(p.X, p.Y)))
                });
            }

            foreach (PointTrajetDto p in points)
            {
                Brush couleur = p.Type switch
                {
                    TypePointTrajet.Depart => Depart,
                    TypePointTrajet.Arrivee => Arrivee,
                    _ => Arret
                };
                Marqueur(p.X, p.Y, couleur, (p.Type == TypePointTrajet.Arret ? 5.5 : 7.5) * u);
                Etiquette(p.Ville, p.X, p.Y, Brushes.Black, true, u);
            }

            if (PositionBus != null)
            {
                _dernierePositionBus = null;
                DeplacerBus();
            }
        }

        private void Marqueur(double x, double y, Brush couleur, double rayon)
        {
            var e = new Ellipse
            {
                Width = rayon * 2,
                Height = rayon * 2,
                Fill = couleur,
                Stroke = Brushes.White,
                StrokeThickness = rayon / 3.5
            };
            Canvas.SetLeft(e, x - rayon);
            Canvas.SetTop(e, y - rayon);
            Calque.Children.Add(e);
        }

        private void Etiquette(string texte, double x, double y, Brush couleur, bool gras, double u)
        {
            var t = new TextBlock
            {
                Text = texte,
                FontSize = (gras ? 12.5 : 11) * u,
                FontWeight = gras ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = couleur,
                Background = FondEtiquette,
                Padding = new Thickness(3 * u, 0, 3 * u, 0.5 * u),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(t, x + 9 * u);
            Canvas.SetTop(t, y - 9 * u);
            Calque.Children.Add(t);
        }

        // Le bus : un petit car orange, déplacé en douceur vers sa nouvelle position
        private void DeplacerBus()
        {
            if (PositionBus is not Point cible)
            {
                if (_bus != null)
                    Calque.Children.Remove(_bus);
                _bus = null;
                _dernierePositionBus = null;
                return;
            }

            if (_bus == null || !Calque.Children.Contains(_bus))
            {
                _bus = CreerBus(Unite);
                Calque.Children.Add(_bus);
            }

            double u = Unite;
            double gauche = cible.X - 15 * u, haut = cible.Y - 26 * u;
            if (_dernierePositionBus is Point avant && (avant - cible).Length > 0.5)
            {
                var duree = TimeSpan.FromMilliseconds(900);
                _bus.BeginAnimation(Canvas.LeftProperty, new DoubleAnimation(avant.X - 15 * u, gauche, duree) { EasingFunction = new QuadraticEase() });
                _bus.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(avant.Y - 26 * u, haut, duree) { EasingFunction = new QuadraticEase() });
            }
            else
            {
                _bus.BeginAnimation(Canvas.LeftProperty, null);
                _bus.BeginAnimation(Canvas.TopProperty, null);
                Canvas.SetLeft(_bus, gauche);
                Canvas.SetTop(_bus, haut);
            }
            _dernierePositionBus = cible;
        }

        private static FrameworkElement CreerBus(double u)
        {
            var g = new Canvas { Width = 30, Height = 20, IsHitTestVisible = false, RenderTransform = new ScaleTransform(u, u) };
            g.Children.Add(new Rectangle { Width = 30, Height = 16, RadiusX = 4, RadiusY = 4, Fill = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B)), Stroke = Brushes.White, StrokeThickness = 1.5 });
            for (int i = 0; i < 4; i++)
            {
                var vitre = new Rectangle { Width = 4.5, Height = 4.5, Fill = Brushes.White, RadiusX = 1, RadiusY = 1 };
                Canvas.SetLeft(vitre, 3.5 + i * 6.3);
                Canvas.SetTop(vitre, 3.5);
                g.Children.Add(vitre);
            }
            foreach (double x in new[] { 7.0, 23.0 })
            {
                var roue = new Ellipse { Width = 6, Height = 6, Fill = new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x37)), Stroke = Brushes.White, StrokeThickness = 1 };
                Canvas.SetLeft(roue, x - 3);
                Canvas.SetTop(roue, 13);
                g.Children.Add(roue);
            }
            return g;
        }

        private void Calque_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Point p = e.GetPosition(Calque);
            var arrondi = new Point(Math.Round(p.X), Math.Round(p.Y));
            if (ClicCarteCommand?.CanExecute(arrondi) == true)
                ClicCarteCommand.Execute(arrondi);
        }
    }
}
