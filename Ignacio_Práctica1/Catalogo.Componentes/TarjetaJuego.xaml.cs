using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Catalogo.Componentes
{
    public partial class TarjetaJuego : UserControl
    {
        public event EventHandler<CarritoEventArgs>? AgregadoAlCarrito;
        public event EventHandler<CarritoEventArgs>? VerDetalle;
        public event EventHandler<CarritoEventArgs>? FavoritoCambiado;

        private DispatcherTimer? _timerFeedback;
        private Brush _brushBotonBase = Brushes.DeepPink;
        private Brush _brushTextoBotonBase = Brushes.White;

        public TarjetaJuego()
        {
            InitializeComponent();
            ActualizarPrecio();
            ActualizarImagen();
            ActualizarEstiloPlataforma();
            ActualizarBadgeBiblioteca();
            ActualizarVisualFavorito();
            MouseDoubleClick += (_, _) => VerDetalle?.Invoke(this, CrearEventArgs());
        }

        [Category("Datos del juego")]
        [Description("Identificador único del juego en base de datos.")]
        public int JuegoId
        {
            get => (int)GetValue(JuegoIdProperty);
            set => SetValue(JuegoIdProperty, value);
        }

        public static readonly DependencyProperty JuegoIdProperty =
            DependencyProperty.Register(nameof(JuegoId), typeof(int), typeof(TarjetaJuego), new PropertyMetadata(0));

        [Category("Datos del juego")]
        [Description("Título visible del videojuego.")]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value);
        }

        public static readonly DependencyProperty TituloProperty =
            DependencyProperty.Register(nameof(Titulo), typeof(string), typeof(TarjetaJuego), new PropertyMetadata("Sin título"));

        [Category("Datos del juego")]
        [Description("Plataforma del videojuego (Nintendo 64, PlayStation, SNES, Mega Drive...).")]
        public string Plataforma
        {
            get => (string)GetValue(PlataformaProperty);
            set => SetValue(PlataformaProperty, value);
        }

        public static readonly DependencyProperty PlataformaProperty =
            DependencyProperty.Register(nameof(Plataforma), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("PC", OnPlataformaChanged));

        [Category("Datos del juego")]
        [Description("Precio del videojuego en euros.")]
        public decimal Precio
        {
            get => (decimal)GetValue(PrecioProperty);
            set => SetValue(PrecioProperty, value);
        }

        public static readonly DependencyProperty PrecioProperty =
            DependencyProperty.Register(nameof(Precio), typeof(decimal), typeof(TarjetaJuego),
                new PropertyMetadata(0.00m, OnPrecioChanged));

        [Category("Datos del juego")]
        [Description("URL o ruta local de la carátula del juego.")]
        public string CaratulaUrl
        {
            get => (string)GetValue(CaratulaUrlProperty);
            set => SetValue(CaratulaUrlProperty, value);
        }

        public static readonly DependencyProperty CaratulaUrlProperty =
            DependencyProperty.Register(nameof(CaratulaUrl), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata(string.Empty, OnCaratulaChanged));

        [Category("Datos del juego")]
        [Description("Indica si el usuario ya posee este videojuego en su biblioteca.")]
        public bool EnBiblioteca
        {
            get => (bool)GetValue(EnBibliotecaProperty);
            set => SetValue(EnBibliotecaProperty, value);
        }

        public static readonly DependencyProperty EnBibliotecaProperty =
            DependencyProperty.Register(nameof(EnBiblioteca), typeof(bool), typeof(TarjetaJuego),
                new PropertyMetadata(false, OnEnBibliotecaChanged));

        [Category("Datos del juego")]
        [Description("Indica si el usuario marcó este videojuego como favorito.")]
        public bool EsFavorito
        {
            get => (bool)GetValue(EsFavoritoProperty);
            set => SetValue(EsFavoritoProperty, value);
        }

        public static readonly DependencyProperty EsFavoritoProperty =
            DependencyProperty.Register(nameof(EsFavorito), typeof(bool), typeof(TarjetaJuego),
                new PropertyMetadata(false, OnEsFavoritoChanged));

        private static void OnPrecioChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TarjetaJuego tarjeta) tarjeta.ActualizarPrecio();
        }

        private static void OnCaratulaChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TarjetaJuego tarjeta) tarjeta.ActualizarImagen();
        }

        private static void OnPlataformaChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TarjetaJuego tarjeta) tarjeta.ActualizarEstiloPlataforma();
        }

        private static void OnEnBibliotecaChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TarjetaJuego tarjeta) tarjeta.ActualizarBadgeBiblioteca();
        }

        private static void OnEsFavoritoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TarjetaJuego tarjeta) tarjeta.ActualizarVisualFavorito();
        }

        private static SolidColorBrush CrearBrush(string hex) =>
            (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

        private static LinearGradientBrush CrearGradiente(string hex1, string hex2) =>
            new((Color)ColorConverter.ConvertFromString(hex1), (Color)ColorConverter.ConvertFromString(hex2), 0);

        private void ActualizarBadgeBiblioteca()
        {
            if (BadgeEnBiblioteca != null)
            {
                BadgeEnBiblioteca.Visibility = EnBiblioteca ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void ActualizarVisualFavorito()
        {
            if (BtnFavorito == null) return;
            if (EsFavorito)
            {
                BtnFavorito.Content = "♥";
                BtnFavorito.Foreground = CrearBrush("#FF007F");
                BtnFavorito.BorderBrush = CrearBrush("#FF007F");
                BtnFavorito.Background = CrearBrush("#E6330A26");
            }
            else
            {
                BtnFavorito.Content = "♡";
                BtnFavorito.Foreground = CrearBrush("#C4B5FD");
                BtnFavorito.BorderBrush = CrearBrush("#40306B");
                BtnFavorito.Background = CrearBrush("#CC120D24");
            }
        }

        private void ActualizarEstiloPlataforma()
        {
            if (BordeTarjeta == null || FranjaNeon == null || BordePlataforma == null || TxtPlataforma == null || BtnAnadirCarrito == null) return;

            string p = (Plataforma ?? string.Empty).Trim().ToLowerInvariant();
            (string c1, string c2, string textoBtn) = p switch
            {
                var s when s.Contains("nintendo 64") => ("#FF007F", "#BD00FF", "#FFFFFF"),
                var s when s.Contains("playstation 2") => ("#BD00FF", "#6366F1", "#FFFFFF"),
                var s when s.Contains("playstation") => ("#00F0FF", "#3B82F6", "#07040F"),
                var s when s.Contains("mega drive") => ("#00F0FF", "#06B6D4", "#07040F"),
                var s when s.Contains("super nintendo") || s.Contains("snes") => ("#FFE600", "#FF8800", "#120A1E"),
                var s when s.Contains("game boy") => ("#00FF88", "#10B981", "#07040F"),
                "nes" => ("#FF3366", "#FF007F", "#FFFFFF"),
                var s when s.Contains("neo geo") => ("#FFE600", "#F59E0B", "#120A1E"),
                "pc" => ("#FF007F", "#E11D48", "#FFFFFF"),
                _ => ("#00F0FF", "#3B82F6", "#07040F")
            };

            var grad = CrearGradiente(c1, c2);
            _brushBotonBase = grad;
            _brushTextoBotonBase = CrearBrush(textoBtn);

            FranjaNeon.Background = grad;
            BordeTarjeta.BorderBrush = CrearBrush(c1);
            BordePlataforma.BorderBrush = CrearBrush(c1);
            TxtPlataforma.Foreground = CrearBrush(c1);
            BtnAnadirCarrito.Background = _brushBotonBase;
            BtnAnadirCarrito.Foreground = _brushTextoBotonBase;
        }

        private void ActualizarPrecio()
        {
            if (TxtPrecio != null)
            {
                TxtPrecio.Text = Precio.ToString("C2", new CultureInfo("es-ES"));
            }
        }

        private void ActualizarImagen()
        {
            if (ImgCaratula == null) return;

            if (string.IsNullOrWhiteSpace(CaratulaUrl))
            {
                ImgCaratula.Source = null;
                if (ImgCaratulaFondo != null) ImgCaratulaFondo.Source = null;
                if (PanelRespaldo != null) PanelRespaldo.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(CaratulaUrl, UriKind.RelativeOrAbsolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DownloadFailed += (_, _) => LimpiarImagenFallida();
                bitmap.DecodeFailed += (_, _) => LimpiarImagenFallida();
                bitmap.EndInit();
                ImgCaratula.Source = bitmap;
                if (ImgCaratulaFondo != null) ImgCaratulaFondo.Source = bitmap;
                if (PanelRespaldo != null) PanelRespaldo.Visibility = Visibility.Collapsed;
            }
            catch
            {
                LimpiarImagenFallida();
            }
        }

        private void LimpiarImagenFallida()
        {
            ImgCaratula.Source = null;
            if (ImgCaratulaFondo != null) ImgCaratulaFondo.Source = null;
            if (PanelRespaldo != null) PanelRespaldo.Visibility = Visibility.Visible;
        }

        private CarritoEventArgs CrearEventArgs() =>
            new(JuegoId, Titulo, Plataforma, Precio, CaratulaUrl);

        private void MostrarFeedbackAnadido()
        {
            if (BtnAnadirCarrito == null) return;

            _timerFeedback?.Stop();
            BtnAnadirCarrito.Content = "✓ AÑADIDO";
            BtnAnadirCarrito.Background = CrearGradiente("#00FF88", "#00D4FF");
            BtnAnadirCarrito.Foreground = CrearBrush("#07040F");

            _timerFeedback = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            _timerFeedback.Tick += (_, _) =>
            {
                _timerFeedback.Stop();
                BtnAnadirCarrito.Content = "AÑADIR AL CARRITO";
                BtnAnadirCarrito.Background = _brushBotonBase;
                BtnAnadirCarrito.Foreground = _brushTextoBotonBase;
            };
            _timerFeedback.Start();
        }

        private void BtnAnadirCarrito_Click(object sender, RoutedEventArgs e)
        {
            AgregadoAlCarrito?.Invoke(this, CrearEventArgs());
            MostrarFeedbackAnadido();
        }

        private void BtnVerDetalle_Click(object sender, RoutedEventArgs e)
        {
            VerDetalle?.Invoke(this, CrearEventArgs());
        }

        private void BtnFavorito_Click(object sender, RoutedEventArgs e)
        {
            EsFavorito = !EsFavorito;
            FavoritoCambiado?.Invoke(this, CrearEventArgs());
        }
    }
}
