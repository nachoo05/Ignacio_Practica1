using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Catalogo.Componentes;
using CatalogoJuegos.JuegosRetro;
using Microsoft.Web.WebView2.Core;
using PortalVideojuegos;

namespace CatalogoJuegos
{
    public partial class HomeWindow : Window
    {
        private const string TodasLasPlataformas = "Todas las consolas";

        private readonly JuegoRepositorio _repo = new();
        private readonly ObservableCollection<Juego> _carrito = new();
        private readonly string _usuarioActivo;
        private readonly Random _rng = new();
        private List<Juego> _todosLosJuegos = new();
        private List<JuegoComprado> _misJuegos = new();
        private HashSet<int> _favoritosIds = new();
        private Juego? _juegoDestacado;

        private SpeechRecognitionEngine? _reconocedor;
        private readonly SpeechSynthesizer _voz = new();
        private readonly DispatcherTimer _timerReloj = new();
        private readonly DispatcherTimer _timerCronometro = new();
        private DispatcherTimer? _timerToast;
        private DateTime _inicioSesionJuego;
        private bool _vozActiva;
        private bool _sintesisHabilitada = true;
        private bool _cerrada;
        private bool _cargandoFiltros;
        private bool _soloFavoritos;
        private bool _pantallaCompleta;
        private int _highScoreArcade;
        private bool _webViewInicializado;
        private Task? _tareaInitWebView;
        private Juego? _juegoEnEjecucionActual;
        private bool _volverAMisJuegos;

        public HomeWindow() : this("admin")
        {
        }

        public HomeWindow(string usuario)
        {
            InitializeComponent();
            _usuarioActivo = string.IsNullOrWhiteSpace(usuario) ? "admin" : usuario.Trim();
            TxtPerfilEtiqueta.Text = _usuarioActivo;

            ConfigurarVozSintesis();
            IniciarTimers();
            StateChanged += (_, _) => ActualizarMargenMaximizado();
            CargarDatosUsuarioDesdeBd();
            CargarJuegosDesdeBd();
            ElegirDestacadoAleatorio();
            ActualizarResumenCarrito();
            ActualizarEstadoBotonesAudio();
            MostrarVistaTienda();
        }

        private void IniciarTimers()
        {
            _timerReloj.Interval = TimeSpan.FromSeconds(1);
            _timerReloj.Tick += (_, _) =>
            {
                TxtRelojArcade.Text = $"{DateTime.Now:HH:mm:ss} · F11 PANTALLA COMPLETA";
            };
            TxtRelojArcade.Text = $"{DateTime.Now:HH:mm:ss} · F11 PANTALLA COMPLETA";
            _timerReloj.Start();

            _timerCronometro.Interval = TimeSpan.FromSeconds(1);
            _timerCronometro.Tick += (_, _) =>
            {
                var elapsed = DateTime.Now - _inicioSesionJuego;
                TxtCronometroJuego.Text = $"⏱ {(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}";
            };
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F11)
            {
                AlternarPantallaCompleta();
                e.Handled = true;
            }
            else if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (VistaTienda.Visibility != Visibility.Visible) MostrarVistaTienda();
                TxtBuscar.Focus();
                TxtBuscar.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && VistaJugando.Visibility == Visibility.Visible)
            {
                BtnVolverDesdeJuego_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
        }

        private void AlternarPantallaCompleta()
        {
            _pantallaCompleta = !_pantallaCompleta;
            if (_pantallaCompleta)
            {
                WindowStyle = WindowStyle.None;
                WindowState = WindowState.Maximized;
                BtnFullscreen.Content = "❐";
                TxtEstado.Text = "ARCADE: Modo pantalla completa activado (pulsa F11 para salir).";
            }
            else
            {
                WindowStyle = WindowStyle.SingleBorderWindow;
                WindowState = WindowState.Normal;
                BtnFullscreen.Content = "⛶";
                TxtEstado.Text = "ARCADE: Modo ventana restaurado.";
            }
        }

        private void ActualizarMargenMaximizado()
        {
            bool max = WindowState == WindowState.Maximized && !_pantallaCompleta;
            MarcoVentana.Padding = max ? new Thickness(7) : new Thickness(0);
            BtnMaximizar.Content = WindowState == WindowState.Maximized ? "❐" : "□";
        }

        private void BtnMinimizar_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnMaximizar_Click(object sender, RoutedEventArgs e)
        {
            if (_pantallaCompleta)
            {
                AlternarPantallaCompleta();
                return;
            }
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void BtnFullscreen_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            AlternarPantallaCompleta();
        }

        private void AnimarTransicionVista()
        {
            if (ContenedorVistas == null || TransicionVistaY == null) return;

            var fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(210))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var slide = new DoubleAnimation(12.0, 0.0, TimeSpan.FromMilliseconds(210))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            ContenedorVistas.BeginAnimation(OpacityProperty, fade);
            TransicionVistaY.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        private void MostrarToast(string mensaje, string hexFondo = "#EE0B2E22", string hexBorde = "#00FF88")
        {
            if (BordeToast == null || TxtToast == null) return;
            _timerToast?.Stop();
            TxtToast.Text = mensaje;
            BordeToast.Background = CrearBrush(hexFondo);
            BordeToast.BorderBrush = CrearBrush(hexBorde);
            BordeToast.Visibility = Visibility.Visible;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160));
            BordeToast.BeginAnimation(OpacityProperty, fadeIn);

            _timerToast = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.3) };
            _timerToast.Tick += (_, _) =>
            {
                _timerToast.Stop();
                BordeToast.Visibility = Visibility.Collapsed;
            };
            _timerToast.Start();
        }

        private void ConfigurarVozSintesis()
        {
            try
            {
                var vozEs = _voz.GetInstalledVoices()
                    .FirstOrDefault(v => v.Enabled && v.VoiceInfo?.Culture?.TwoLetterISOLanguageName == "es");
                string? nombreVoz = vozEs?.VoiceInfo?.Name;
                if (!string.IsNullOrEmpty(nombreVoz))
                {
                    _voz.SelectVoice(nombreVoz);
                }
            }
            catch
            {
                // Mantener la voz por defecto del sistema si no hay voz en español configurada.
            }
        }

        // --- NAVEGACIÓN ENTRE VISTAS ---
        private void OcultarTodasLasVistas()
        {
            if (VistaJugando.Visibility == Visibility.Visible)
            {
                _timerCronometro.Stop();
                DetenerNavegadorWebSilencioso();
            }

            VistaTienda.Visibility = Visibility.Collapsed;
            VistaMisJuegos.Visibility = Visibility.Collapsed;
            VistaJugando.Visibility = Visibility.Collapsed;
            VistaPerfil.Visibility = Visibility.Collapsed;
            VistaComunidad.Visibility = Visibility.Collapsed;
            VistaConfig.Visibility = Visibility.Collapsed;

            RestablecerEstilosMenu();
        }

        private void RestablecerEstilosMenu()
        {
            var navNormal = CrearBrush("#C2B5DE");
            BtnNavTienda.Foreground = navNormal;
            BtnNavMisJuegos.Foreground = navNormal;
            BtnNavComunidad.Foreground = navNormal;
            BtnNavSoporte.Foreground = navNormal;

            var sideBg = CrearBrush("#171226");
            var sideBorder = CrearBrush("#38295C");
            var sideFg = CrearBrush("#DDD6FE");

            foreach (var btn in new[] { BtnMenuTienda, BtnMenuMisJuegos, BtnMenuComunidad, BtnMenuConfig })
            {
                btn.Background = sideBg;
                btn.BorderBrush = sideBorder;
                btn.Foreground = sideFg;
            }
        }

        private void ActivarBotonSidebar(Button boton)
        {
            boton.Background = CrearBrush("#261E38");
            boton.BorderBrush = CrearBrush("#FFE600");
            boton.Foreground = CrearBrush("#FFE600");
        }

        private void MostrarVistaTienda()
        {
            OcultarTodasLasVistas();
            VistaTienda.Visibility = Visibility.Visible;
            BtnNavTienda.Foreground = CrearBrush("#00F0FF");
            ActivarBotonSidebar(BtnMenuTienda);
            AnimarTransicionVista();
            TxtEstado.Text = $"READY: Explorando {_todosLosJuegos.Count} clásicos retro...";
        }

        private void MostrarVistaMisJuegos(string? mensajeCompraReciente = null)
        {
            OcultarTodasLasVistas();
            VistaMisJuegos.Visibility = Visibility.Visible;
            BtnNavMisJuegos.Foreground = CrearBrush("#00F0FF");
            ActivarBotonSidebar(BtnMenuMisJuegos);

            if (!string.IsNullOrWhiteSpace(mensajeCompraReciente))
            {
                TxtCompraReciente.Text = mensajeCompraReciente;
                BordeCompraReciente.Visibility = Visibility.Visible;
            }
            else
            {
                BordeCompraReciente.Visibility = Visibility.Collapsed;
            }

            PintarMisJuegos();
            AnimarTransicionVista();
            TxtEstado.Text = $"BIBLIOTECA: {_misJuegos.Count} juego(s) listo(s) para jugar.";
        }

        private void BtnTienda_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            MostrarVistaTienda();
        }

        private void BtnMisJuegos_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            MostrarVistaMisJuegos();
        }

        // --- EJECUCIÓN DIRECTA DE JUEGOS EN EL PORTAL ---
        private async void EjecutarJuego(Juego juego, bool desdeMisJuegos)
        {
            _juegoEnEjecucionActual = juego;
            _volverAMisJuegos = desdeMisJuegos;

            var juegoIntegrado = CatalogoWebJuegos.BuscarParaTitulo(juego.Titulo);
            if (juegoIntegrado != null)
            {
                await AbrirJuegoIntegradoAsync(juego, juegoIntegrado.Url);
            }
            else
            {
                LanzarJuegoEnCabina(juego);
            }
        }

        private async Task AbrirJuegoIntegradoAsync(Juego juego, string urlEmulador)
        {
            OcultarTodasLasVistas();
            VistaJugando.Visibility = Visibility.Visible;
            ActivarBotonSidebar(_volverAMisJuegos ? BtnMenuMisJuegos : BtnMenuTienda);

            TxtJuegoEnEjecucion.Text = $"▶ JUGANDO: {juego.Titulo.ToUpperInvariant()}";
            TxtConsolaEnEjecucion.Text = $"{juego.Plataforma.ToUpperInvariant()} · Haz clic en la pantalla del juego para jugar con el teclado (ESC para salir)";
            TxtEstado.Text = $"CARGANDO: {juego.Titulo} ({juego.Plataforma})... [INSERT COIN]";
            PanelCargaJuego.Visibility = Visibility.Visible;
            TxtEstadoCargaJuego.Text = $"CARGANDO {juego.Titulo.ToUpperInvariant()}...";

            _inicioSesionJuego = DateTime.Now;
            TxtCronometroJuego.Text = "⏱ 00:00";
            _timerCronometro.Start();

            ArcadeAudio.ReproducirInicioJuego();
            Hablar($"Iniciando {juego.Titulo}");

            try
            {
                await AsegurarWebView2Async();
                if (NavegadorJuegos.CoreWebView2 != null)
                {
                    NavegadorJuegos.CoreWebView2.Navigate(urlEmulador);
                    NavegadorJuegos.Focus();
                }
            }
            catch (Exception ex)
            {
                TxtEstadoCargaJuego.Text = $"No se pudo cargar el emulador ({ex.Message}). Pulsa «🕹 MODO CRT».";
                TxtEstado.Text = $"AVISO: Usa «🕹 MODO CRT» para jugar en modo local sin conexión.";
            }
        }

        private Task AsegurarWebView2Async()
        {
            if (_webViewInicializado) return Task.CompletedTask;
            _tareaInitWebView ??= InicializarWebView2InternoAsync();
            return _tareaInitWebView;
        }

        private async Task InicializarWebView2InternoAsync()
        {
            try
            {
                string userData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "NeonArcadeWebView2");
                var env = await CoreWebView2Environment.CreateAsync(null, userData);
                await NavegadorJuegos.EnsureCoreWebView2Async(env);

                NavegadorJuegos.CoreWebView2.Settings.AreDevToolsEnabled = false;
                NavegadorJuegos.CoreWebView2.Settings.IsStatusBarEnabled = false;
                NavegadorJuegos.CoreWebView2.NewWindowRequested += (s, args) =>
                {
                    args.Handled = true;
                };
                NavegadorJuegos.CoreWebView2.NavigationCompleted += (_, args) =>
                {
                    if (args.IsSuccess)
                    {
                        PanelCargaJuego.Visibility = Visibility.Collapsed;
                        if (_juegoEnEjecucionActual != null)
                        {
                            TxtEstado.Text = $"JUGANDO: {_juegoEnEjecucionActual.Titulo} · Haz clic dentro del juego para controlar con teclado.";
                        }
                    }
                };

                _webViewInicializado = true;
            }
            catch
            {
                _tareaInitWebView = null;
                throw;
            }
        }

        private void DetenerNavegadorWebSilencioso()
        {
            try
            {
                if (_webViewInicializado && NavegadorJuegos.CoreWebView2 != null)
                {
                    NavegadorJuegos.CoreWebView2.Navigate("about:blank");
                }
            }
            catch
            {
                // Ignorar al cerrar
            }
        }

        private void BtnReiniciarJuegoIntegrado_Click(object sender, RoutedEventArgs e)
        {
            if (_webViewInicializado && NavegadorJuegos.CoreWebView2 != null)
            {
                ArcadeAudio.ReproducirClick();
                NavegadorJuegos.CoreWebView2.Reload();
            }
        }

        private void BtnCambiarACrt_Click(object sender, RoutedEventArgs e)
        {
            if (_juegoEnEjecucionActual == null) return;
            var juego = _juegoEnEjecucionActual;
            DetenerNavegadorWebSilencioso();
            if (_volverAMisJuegos) MostrarVistaMisJuegos();
            else MostrarVistaTienda();
            LanzarJuegoEnCabina(juego);
        }

        private void BtnVolverDesdeJuego_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            _timerCronometro.Stop();
            DetenerNavegadorWebSilencioso();
            if (_volverAMisJuegos) MostrarVistaMisJuegos();
            else MostrarVistaTienda();
        }

        // --- SPOTLIGHT DESTACADO DEL DÍA ---
        private void ElegirDestacadoAleatorio()
        {
            if (_todosLosJuegos.Count == 0)
            {
                BordeDestacado.Visibility = Visibility.Collapsed;
                return;
            }

            Juego elegido;
            if (_todosLosJuegos.Count > 1 && _juegoDestacado != null)
            {
                var otros = _todosLosJuegos.Where(j => j.Id != _juegoDestacado.Id).ToList();
                elegido = otros[_rng.Next(otros.Count)];
            }
            else
            {
                elegido = _todosLosJuegos[_rng.Next(_todosLosJuegos.Count)];
            }

            _juegoDestacado = elegido;
            BordeDestacado.Visibility = Visibility.Visible;
            TxtDestacadoEtiqueta.Text = $"★ CLÁSICO RECOMENDADO · {elegido.Plataforma.ToUpperInvariant()}";
            TxtDestacadoTitulo.Text = elegido.Titulo;
            TxtDestacadoPrecio.Text = $"{elegido.Precio.ToString("C2", new CultureInfo("es-ES"))} · Pulsa «▶ JUGAR» o añádelo a tu colección";

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(elegido.CaratulaUrl, UriKind.RelativeOrAbsolute);
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                ImgDestacado.Source = bmp;
                ImgDestacadoFondo.Source = bmp;
            }
            catch
            {
                ImgDestacado.Source = null;
                ImgDestacadoFondo.Source = null;
            }
        }

        private void BtnJugarDestacado_Click(object sender, RoutedEventArgs e)
        {
            if (_juegoDestacado != null) EjecutarJuego(_juegoDestacado, desdeMisJuegos: false);
        }

        private void BtnAnadirDestacado_Click(object sender, RoutedEventArgs e)
        {
            if (_juegoDestacado != null)
            {
                AgregarJuegoAlCarrito(_juegoDestacado.Id, _juegoDestacado.Titulo, _juegoDestacado.Plataforma, _juegoDestacado.Precio, _juegoDestacado.CaratulaUrl);
            }
        }

        private void BtnOtroDestacado_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            ElegirDestacadoAleatorio();
        }

        private void BtnPerfil_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            OcultarTodasLasVistas();
            VistaPerfil.Visibility = Visibility.Visible;
            ActualizarDatosPerfil();
            AnimarTransicionVista();
            TxtEstado.Text = $"PERFIL: Sesión activa de {_usuarioActivo}.";
        }

        private void BtnComunidad_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            OcultarTodasLasVistas();
            VistaComunidad.Visibility = Visibility.Visible;
            BtnNavComunidad.Foreground = CrearBrush("#00F0FF");
            ActivarBotonSidebar(BtnMenuComunidad);
            PintarHallOfFame();
            AnimarTransicionVista();
            TxtEstado.Text = "HALL OF FAME: Clasificación de récords NEON ARCADE.";
        }

        private void BtnSoporte_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            OcultarTodasLasVistas();
            VistaConfig.Visibility = Visibility.Visible;
            BtnNavSoporte.Foreground = CrearBrush("#00F0FF");
            TxtTituloConfig.Text = "💾 SOPORTE TÉCNICO Y CONFIGURACIÓN";
            AnimarTransicionVista();
            TxtEstado.Text = "SOPORTE: Diagnóstico MySQL, audio 8-bit y órdenes de voz.";
        }

        private void BtnConfiguracion_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            OcultarTodasLasVistas();
            VistaConfig.Visibility = Visibility.Visible;
            ActivarBotonSidebar(BtnMenuConfig);
            TxtTituloConfig.Text = "⚙ CONFIGURACIÓN NEON ARCADE";
            AnimarTransicionVista();
            TxtEstado.Text = "CONFIG: Ajustes de audio 8-bit, voz y base de datos.";
        }

        // --- HALL OF FAME REAL EN MYSQL Y PERFIL DINÁMICO ---
        private void PintarHallOfFame()
        {
            PanelHallOfFame.Children.Clear();

            List<RegistroPuntuacion> ranking;
            try
            {
                ranking = _repo.ObtenerTopPuntuaciones(10);
            }
            catch
            {
                ranking = new List<RegistroPuntuacion>
                {
                    new("RETRO_KING", "Super Mario 64", 1250, DateTime.Now),
                    new(_usuarioActivo.ToUpperInvariant(), "NEON ARCADE", _highScoreArcade, DateTime.Now)
                };
            }

            if (ranking.Count == 0)
            {
                PanelHallOfFame.Children.Add(new TextBlock
                {
                    Text = "Aún no hay récords registrados. ¡Juega en la cabina CRT para estrenar el Hall of Fame!",
                    Foreground = CrearBrush("#8E80A8"),
                    FontSize = 12
                });
                return;
            }

            int pos = 1;
            foreach (var item in ranking)
            {
                bool esUsuario = string.Equals(item.Jugador, _usuarioActivo, StringComparison.OrdinalIgnoreCase);
                var fila = new Border
                {
                    Background = CrearBrush(esUsuario ? "#261E38" : "#130F24"),
                    BorderBrush = CrearBrush(esUsuario ? "#FFE600" : "#2B2048"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(12, 8, 12, 8),
                    Margin = new Thickness(0, 0, 0, 6)
                };

                var dock = new DockPanel();
                var txtPts = new TextBlock
                {
                    Text = $"{item.Puntos:0000} PTS",
                    Foreground = CrearBrush("#00FF66"),
                    FontWeight = FontWeights.Black,
                    FontSize = 13,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(txtPts, Dock.Right);
                dock.Children.Add(txtPts);

                var txtJugador = new TextBlock
                {
                    Text = $"#{pos}   {item.Jugador.ToUpperInvariant()}{(esUsuario ? "  ◄ TÚ" : string.Empty)}   ·   {item.JuegoTitulo}",
                    Foreground = CrearBrush(pos == 1 ? "#FFE600" : esUsuario ? "#00F0FF" : "#DDD6FE"),
                    FontWeight = FontWeights.Bold,
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center
                };
                dock.Children.Add(txtJugador);

                fila.Child = dock;
                PanelHallOfFame.Children.Add(fila);
                pos++;
            }
        }

        private int CalcularNivelJugador() => 1 + _misJuegos.Count * 2 + _highScoreArcade / 200;

        private void ActualizarDatosPerfil()
        {
            int cantidad = _misJuegos.Count;
            int totalCatalogo = Math.Max(1, _todosLosJuegos.Count);
            decimal valor = _misJuegos.Sum(j => j.Precio);
            int nivel = CalcularNivelJugador();
            double pct = Math.Min(1.0, (double)cantidad / totalCatalogo);

            string rango = cantidad switch
            {
                >= 12 => "Leyenda 8-Bit",
                >= 6 => "Maestro Arcade",
                >= 3 => "Coleccionista Retro",
                >= 1 => "Jugador Iniciado",
                _ => "Visitante Arcade"
            };

            TxtPerfilNombre.Text = $"👾 ID: {_usuarioActivo} [LVL {nivel}]";
            TxtPerfilRango.Text = $"● Rango: {rango}";
            TxtPerfilJuegos.Text = $"● Juegos en biblioteca: {cantidad} / {_todosLosJuegos.Count}";
            TxtPerfilValor.Text = $"● Valor de la colección: {valor.ToString("C2", new CultureInfo("es-ES"))}";
            TxtPerfilRecord.Text = $"● Récord Cabina CRT: {_highScoreArcade:0000} PTS";
            TxtPerfilXp.Text = $"PROGRESO COLECCIONISTA · {(int)(pct * 100)}%";
            BarraXp.Width = pct * 434;
        }

        // --- CARGA DE DATOS MYSQL ---
        private void CargarJuegosDesdeBd()
        {
            try
            {
                _todosLosJuegos = _repo.ObtenerTodos();
                PoblarFiltroPlataformas();
                AplicarFiltros();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar juegos de MySQL:\n{ex.Message}", "Error BD",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CargarDatosUsuarioDesdeBd()
        {
            try
            {
                _misJuegos = _repo.ObtenerMisJuegos(_usuarioActivo);
                _favoritosIds = _repo.ObtenerFavoritos(_usuarioActivo);
                _highScoreArcade = _repo.ObtenerMejorPuntuacionUsuario(_usuarioActivo);
            }
            catch
            {
                _misJuegos = new List<JuegoComprado>();
                _favoritosIds = new HashSet<int>();
            }

            ActualizarContadoresBiblioteca();
        }

        private void ActualizarContadoresBiblioteca()
        {
            int total = _misJuegos.Count;
            int nivel = CalcularNivelJugador();

            BtnMenuMisJuegos.Content = $"🕹  Mis juegos ({total})";
            BtnNavMisJuegos.Content = total > 0 ? $"MIS JUEGOS ({total})" : "MIS JUEGOS";
            TxtCredits.Text = $"CREDITS: 04 · LIB: {total}";
            TxtHiScoreLateral.Text = $"HI-SCORE: {_highScoreArcade:0000}";
            TxtPerfilNivelMini.Text = $"LVL {nivel} · ONLINE";
            TxtResumenBiblioteca.Text = total == 1
                ? "1 CARTUCHO EN PROPIEDAD · PULSA «▶ JUGAR» PARA ABRIR LA CABINA CRT"
                : $"{total} CARTUCHOS EN PROPIEDAD · PULSA «▶ JUGAR» PARA ABRIR LA CABINA CRT";
        }

        private void PoblarFiltroPlataformas()
        {
            string? seleccionPrevia = CmbPlataforma.SelectedItem as string;
            var plataformas = new List<string> { TodasLasPlataformas };
            plataformas.AddRange(_todosLosJuegos
                .Select(j => j.Plataforma)
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p));

            _cargandoFiltros = true;
            CmbPlataforma.ItemsSource = plataformas;
            CmbPlataforma.SelectedItem = seleccionPrevia != null && plataformas.Contains(seleccionPrevia)
                ? seleccionPrevia
                : TodasLasPlataformas;
            _cargandoFiltros = false;

            PintarChipsConsola(plataformas);
        }

        private void PintarChipsConsola(List<string> plataformas)
        {
            PanelChipsConsola.Children.Clear();
            string activa = (CmbPlataforma.SelectedItem as string) ?? TodasLasPlataformas;

            // Chip especial de Favoritos
            var chipFav = new Button
            {
                Content = $"♥ FAVORITOS ({_favoritosIds.Count})",
                Tag = "__FAV__",
                Style = (Style)Application.Current.FindResource("ConsoleChipStyle")
            };
            chipFav.Click += (_, _) =>
            {
                ArcadeAudio.ReproducirClick();
                _soloFavoritos = !_soloFavoritos;
                ActualizarEstilosChips();
                AplicarFiltros();
            };
            PanelChipsConsola.Children.Add(chipFav);

            foreach (var plat in plataformas)
            {
                string etiqueta = plat == TodasLasPlataformas ? "★ TODAS" : plat.ToUpperInvariant();

                var chip = new Button
                {
                    Content = etiqueta,
                    Tag = plat,
                    Style = (Style)Application.Current.FindResource("ConsoleChipStyle")
                };

                chip.Click += (s, _) =>
                {
                    if (s is Button b && b.Tag is string p)
                    {
                        ArcadeAudio.ReproducirClick();
                        _soloFavoritos = false;
                        CmbPlataforma.SelectedItem = p;
                        ActualizarEstilosChips();
                        AplicarFiltros();
                    }
                };

                PanelChipsConsola.Children.Add(chip);
            }

            ActualizarEstilosChips();
        }

        private void ActualizarEstilosChips()
        {
            if (PanelChipsConsola == null || CmbPlataforma == null) return;
            string activa = (CmbPlataforma.SelectedItem as string) ?? TodasLasPlataformas;
            foreach (var chip in PanelChipsConsola.Children.OfType<Button>())
            {
                if (Equals(chip.Tag, "__FAV__"))
                {
                    chip.Content = $"♥ FAVORITOS ({_favoritosIds.Count})";
                    chip.Background = CrearBrush(_soloFavoritos ? "#4A0A2A" : "#171226");
                    chip.BorderBrush = CrearBrush(_soloFavoritos ? "#FF007F" : "#38295C");
                    chip.Foreground = CrearBrush(_soloFavoritos ? "#FF007F" : "#C2B5DE");
                    continue;
                }

                bool sel = !_soloFavoritos && string.Equals(chip.Tag as string, activa, StringComparison.OrdinalIgnoreCase);
                chip.Background = CrearBrush(sel ? "#2D124D" : "#171226");
                chip.BorderBrush = CrearBrush(sel ? "#FFE600" : "#38295C");
                chip.Foreground = CrearBrush(sel ? "#FFE600" : "#C2B5DE");
            }
        }

        private void PintarTarjetas(IReadOnlyCollection<Juego> juegos)
        {
            PanelJuegos.Children.Clear();
            var idsEnPropiedad = _misJuegos.Select(m => m.Id).ToHashSet();

            foreach (var juego in juegos)
            {
                var tarjeta = new TarjetaJuego
                {
                    JuegoId = juego.Id,
                    Titulo = juego.Titulo,
                    Plataforma = juego.Plataforma,
                    Precio = juego.Precio,
                    CaratulaUrl = juego.CaratulaUrl,
                    EnBiblioteca = idsEnPropiedad.Contains(juego.Id),
                    EsFavorito = _favoritosIds.Contains(juego.Id)
                };

                tarjeta.AgregadoAlCarrito += Tarjeta_AgregadoAlCarrito;
                tarjeta.VerDetalle += Tarjeta_VerDetalle;
                tarjeta.FavoritoCambiado += Tarjeta_FavoritoCambiado;
                PanelJuegos.Children.Add(tarjeta);
            }

            PanelVacio.Visibility = juegos.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            TxtContadorTitulos.Text = $"{juegos.Count} DE {_todosLosJuegos.Count} TÍTULOS DISPONIBLES";
        }

        private void Tarjeta_FavoritoCambiado(object? sender, CarritoEventArgs e)
        {
            bool esFav = sender is TarjetaJuego tj && tj.EsFavorito;
            if (esFav) _favoritosIds.Add(e.JuegoId);
            else _favoritosIds.Remove(e.JuegoId);

            try
            {
                _repo.EstablecerFavorito(_usuarioActivo, e.JuegoId, esFav);
            }
            catch
            {
                // Mantener estado en memoria
            }

            ArcadeAudio.ReproducirClick();
            ActualizarEstilosChips();
            TxtEstado.Text = esFav
                ? $"FAVORITOS: «{e.Titulo}» añadido a tus favoritos ♥."
                : $"FAVORITOS: «{e.Titulo}» quitado de tus favoritos.";
            MostrarToast(
                esFav ? $"♥ {e.Titulo} añadido a Favoritos" : $"♡ {e.Titulo} quitado de Favoritos",
                esFav ? "#EE330A26" : "#EE1A1233",
                esFav ? "#FF007F" : "#7C6BA3");

            if (_soloFavoritos) AplicarFiltros();
        }

        // --- BIBLIOTECA «MIS JUEGOS» ---
        private void TxtBuscarMisJuegos_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtPlaceholderMisJuegos != null)
            {
                TxtPlaceholderMisJuegos.Visibility = string.IsNullOrEmpty(TxtBuscarMisJuegos.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            PintarMisJuegos();
        }

        private void BtnAleatorioMisJuegos_Click(object sender, RoutedEventArgs e)
        {
            if (_misJuegos.Count == 0)
            {
                ArcadeAudio.ReproducirError();
                TxtEstado.Text = "BIBLIOTECA: Compra algún juego primero para usar «Aleatorio».";
                return;
            }
            var elegido = _misJuegos[_rng.Next(_misJuegos.Count)];
            EjecutarJuego(elegido, desdeMisJuegos: true);
        }

        private void PintarMisJuegos()
        {
            PanelMisJuegos.Children.Clear();

            string filtro = SinAcentos((TxtBuscarMisJuegos?.Text ?? string.Empty).Trim());
            var lista = string.IsNullOrEmpty(filtro)
                ? _misJuegos
                : _misJuegos.Where(j =>
                    SinAcentos(j.Titulo).Contains(filtro, StringComparison.OrdinalIgnoreCase) ||
                    SinAcentos(j.Plataforma).Contains(filtro, StringComparison.OrdinalIgnoreCase)).ToList();

            bool vacio = lista.Count == 0;
            PanelMisJuegosVacio.Visibility = vacio ? Visibility.Visible : Visibility.Collapsed;

            string[] coloresNeon = { "#FF007F", "#FFE600", "#00F0FF", "#BD00FF" };
            int idx = 0;

            foreach (var juego in lista)
            {
                string neonHex = coloresNeon[idx % coloresNeon.Length];
                string textoBtnHex = neonHex is "#FFE600" or "#00F0FF" ? "#0B0813" : "#FFFFFF";
                idx++;

                PanelMisJuegos.Children.Add(CrearTarjetaMisJuegos(juego, neonHex, textoBtnHex));
            }
        }

        private Border CrearTarjetaMisJuegos(JuegoComprado juego, string neonHex, string textoBtnHex)
        {
            var borde = new Border
            {
                Width = 216,
                Margin = new Thickness(8),
                Background = CrearBrush("#1B1433"),
                BorderBrush = CrearBrush(neonHex),
                BorderThickness = new Thickness(1.3),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(11)
            };

            var stack = new StackPanel();

            var marcoImg = new Border
            {
                Height = 148,
                Background = CrearBrush("#0A0612"),
                BorderBrush = CrearBrush("#2B2048"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 0, 8),
                ClipToBounds = true
            };

            var img = new Image { Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

            if (!string.IsNullOrWhiteSpace(juego.CaratulaUrl))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.UriSource = new Uri(juego.CaratulaUrl, UriKind.RelativeOrAbsolute);
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    img.Source = bmp;
                }
                catch
                {
                    img.Source = null;
                }
            }
            marcoImg.Child = img;
            stack.Children.Add(marcoImg);

            stack.Children.Add(new TextBlock
            {
                Text = juego.Titulo.ToUpperInvariant(),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Height = 32,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            stack.Children.Add(new TextBlock
            {
                Text = $"{juego.Plataforma} · {juego.FechaCompra:dd/MM/yyyy}",
                Foreground = CrearBrush("#8E80A8"),
                FontSize = 9.5,
                Margin = new Thickness(0, 2, 0, 2)
            });

            stack.Children.Add(new TextBlock
            {
                Text = "★★★★★  CARTUCHO LISTO",
                Foreground = CrearBrush("#FFE600"),
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var btnJugar = new Button
            {
                Content = "▶ JUGAR",
                Height = 30,
                Background = CrearBrush(neonHex),
                Foreground = CrearBrush(textoBtnHex),
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                Style = (Style)Application.Current.FindResource("ModernButtonStyle")
            };
            btnJugar.Click += (_, _) => EjecutarJuego(juego, desdeMisJuegos: true);
            stack.Children.Add(btnJugar);

            borde.Child = stack;
            return borde;
        }

        private void LanzarJuegoEnCabina(Juego juego)
        {
            TxtEstado.Text = $"CARGANDO: {juego.Titulo} ({juego.Plataforma})... [INSERT COIN]";
            Hablar($"Iniciando {juego.Titulo}");

            var cabina = new ArcadeLaunchWindow(juego, _usuarioActivo, _highScoreArcade)
            {
                Owner = this
            };
            cabina.ShowDialog();

            if (cabina.MejorPuntuacion > _highScoreArcade)
            {
                _highScoreArcade = cabina.MejorPuntuacion;
                try { _repo.GuardarPuntuacion(_usuarioActivo, juego.Titulo, _highScoreArcade); } catch { }
                ActualizarContadoresBiblioteca();
                TxtEstado.Text = $"¡NUEVO RÉCORD GUARDADO EN MYSQL! {_highScoreArcade:0000} PTS en {juego.Titulo}.";
            }
            else
            {
                TxtEstado.Text = $"SESIÓN FINALIZADA: {juego.Titulo} · Récord actual {_highScoreArcade:0000} PTS.";
            }
        }

        // --- CARRITO Y COMPRA SIMULADA ---
        private void AgregarJuegoAlCarrito(int id, string titulo, string plataforma, decimal precio, string caratulaUrl)
        {
            _carrito.Add(new Juego
            {
                Id = id,
                Titulo = titulo,
                Plataforma = plataforma,
                Precio = precio,
                CaratulaUrl = caratulaUrl
            });

            ArcadeAudio.ReproducirMoneda();
            ActualizarResumenCarrito();
            TxtEstado.Text = $"CARRITO: Añadido «{titulo}» ({precio.ToString("C2", new CultureInfo("es-ES"))}).";
            MostrarToast($"🛒 Añadido al carrito: {titulo}");
        }

        private void Tarjeta_AgregadoAlCarrito(object? sender, CarritoEventArgs e)
        {
            AgregarJuegoAlCarrito(e.JuegoId, e.Titulo, e.Plataforma, e.Precio, e.CaratulaUrl);
        }

        private void Tarjeta_VerDetalle(object? sender, CarritoEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            var juego = new Juego
            {
                Id = e.JuegoId,
                Titulo = e.Titulo,
                Plataforma = e.Plataforma,
                Precio = e.Precio,
                CaratulaUrl = e.CaratulaUrl
            };
            var detalle = new DetalleJuegoWindow(
                e,
                () => AgregarJuegoAlCarrito(e.JuegoId, e.Titulo, e.Plataforma, e.Precio, e.CaratulaUrl),
                () => EjecutarJuego(juego, desdeMisJuegos: false))
            {
                Owner = this
            };
            detalle.ShowDialog();
        }

        private void ActualizarResumenCarrito()
        {
            int cantidad = _carrito.Count;
            decimal total = _carrito.Sum(j => j.Precio);
            string textoJuegos = cantidad == 1 ? "1 juego" : $"{cantidad} juegos";
            TxtResumenCarrito.Text = $"Carrito: {textoJuegos} · {total.ToString("C2", new CultureInfo("es-ES"))}";
        }

        private void ProcesarCompraConfirmada(IReadOnlyList<Juego> juegosComprados, string metodoPago)
        {
            if (juegosComprados.Count == 0) return;

            decimal total = juegosComprados.Sum(j => j.Precio);
            string importe = total.ToString("C2", new CultureInfo("es-ES"));

            try
            {
                _repo.RegistrarCompra(_usuarioActivo, juegosComprados);
                _misJuegos = _repo.ObtenerMisJuegos(_usuarioActivo);
            }
            catch
            {
                foreach (var j in juegosComprados)
                {
                    if (_misJuegos.All(m => m.Id != j.Id))
                    {
                        _misJuegos.Insert(0, new JuegoComprado
                        {
                            Id = j.Id,
                            Titulo = j.Titulo,
                            Plataforma = j.Plataforma,
                            Precio = j.Precio,
                            CaratulaUrl = j.CaratulaUrl,
                            FechaCompra = DateTime.Now
                        });
                    }
                }
            }

            ArcadeAudio.ReproducirCompra();
            ActualizarResumenCarrito();
            ActualizarContadoresBiblioteca();
            AplicarFiltros(); // Actualiza los badges «✓ EN BIBLIOTECA» en la tienda

            string resumen = $"✓ ¡COMPRA SIMULADA COMPLETADA! {juegosComprados.Count} {(juegosComprados.Count == 1 ? "juego añadido" : "juegos añadidos")} por {importe} ({metodoPago}).";
            MostrarVistaMisJuegos(resumen);
            TxtEstado.Text = $"COMPRA OK: {juegosComprados.Count} juego(s) añadidos a «Mis juegos» ({importe}).";
            Hablar("Compra completada. Abriendo tus juegos.");
        }

        private void AbrirCarrito()
        {
            var ventana = new CarritoWindow(_carrito, _usuarioActivo, ActualizarResumenCarrito, ProcesarCompraConfirmada)
            {
                Owner = this
            };
            ventana.ShowDialog();
        }

        private void BtnVerCarrito_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            AbrirCarrito();
        }

        private void BtnRecargar_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.ReproducirClick();
            CargarDatosUsuarioDesdeBd();
            CargarJuegosDesdeBd();
            TxtEstado.Text = $"MYSQL: {_todosLosJuegos.Count} juegos, {_misJuegos.Count} en biblioteca y {_favoritosIds.Count} favoritos recargados.";
        }

        // --- AUDIO Y CONFIGURACIÓN ---
        private void ActualizarEstadoBotonesAudio()
        {
            BtnSfxRapido.Content = ArcadeAudio.Habilitado ? "🔊 SFX" : "🔇 SFX";
            BtnSfxRapido.Foreground = CrearBrush(ArcadeAudio.Habilitado ? "#FFE600" : "#8E80A8");

            BtnConfigSfx.Content = ArcadeAudio.Habilitado ? "🔊 EFECTOS 8-BIT: ON" : "🔇 EFECTOS 8-BIT: OFF";
            BtnConfigSfx.Background = CrearBrush(ArcadeAudio.Habilitado ? "#00FF66" : "#38295C");
            BtnConfigSfx.Foreground = CrearBrush(ArcadeAudio.Habilitado ? "#0B0813" : "#DDD6FE");

            BtnConfigSintesis.Content = _sintesisHabilitada ? "🗣 VOZ SINTETIZADA: ON" : "🔇 VOZ SINTETIZADA: OFF";
            BtnConfigSintesis.Background = CrearBrush(_sintesisHabilitada ? "#00F0FF" : "#38295C");
            BtnConfigSintesis.Foreground = CrearBrush(_sintesisHabilitada ? "#0B0813" : "#DDD6FE");
        }

        private void BtnToggleSfx_Click(object sender, RoutedEventArgs e)
        {
            ArcadeAudio.Habilitado = !ArcadeAudio.Habilitado;
            ActualizarEstadoBotonesAudio();
            if (ArcadeAudio.Habilitado) ArcadeAudio.ReproducirMoneda();
            TxtEstado.Text = ArcadeAudio.Habilitado ? "AUDIO: Efectos 8-bit activados." : "AUDIO: Efectos 8-bit silenciados.";
        }

        private void BtnToggleSintesis_Click(object sender, RoutedEventArgs e)
        {
            _sintesisHabilitada = !_sintesisHabilitada;
            ActualizarEstadoBotonesAudio();
            TxtEstado.Text = _sintesisHabilitada ? "VOZ: Síntesis de voz activada." : "VOZ: Síntesis de voz silenciada.";
        }

        private void BtnProbarMysql_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var juegos = _repo.ObtenerTodos();
                var propios = _repo.ObtenerMisJuegos(_usuarioActivo);
                ArcadeAudio.ReproducirMoneda();
                TxtEstadoTestMysql.Foreground = CrearBrush("#00FF66");
                TxtEstadoTestMysql.Text = $"✓ Conexión MySQL OK · {juegos.Count} juegos en catálogo · {propios.Count} en «Mis juegos» ({_usuarioActivo}).";
            }
            catch (Exception ex)
            {
                ArcadeAudio.ReproducirError();
                TxtEstadoTestMysql.Foreground = CrearBrush("#FF0055");
                TxtEstadoTestMysql.Text = $"✕ Error MySQL: {ex.Message}";
            }
        }

        private void BtnCerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            DetenerVoz();
            var login = new LoginWindow();
            Application.Current.MainWindow = login;
            login.Show();
            Close();
        }

        private void BtnSalir_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // --- BÚSQUEDA Y FILTROS ---
        private void BtnLimpiarBusqueda_Click(object sender, RoutedEventArgs e)
        {
            TxtBuscar.Clear();
            TxtBuscar.Focus();
        }

        private void BtnMostrarTodos_Click(object sender, RoutedEventArgs e) => RestablecerFiltros();

        private void RestablecerFiltros()
        {
            _cargandoFiltros = true;
            _soloFavoritos = false;
            TxtBuscar.Clear();
            CmbPlataforma.SelectedItem = TodasLasPlataformas;
            CmbOrden.SelectedIndex = 0;
            _cargandoFiltros = false;
            ActualizarEstadoCajaBusqueda();
            ActualizarEstilosChips();
            AplicarFiltros();
        }

        private static string SinAcentos(string texto)
        {
            var normalizado = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalizado.Length);
            foreach (char c in normalizado)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private void ActualizarEstadoCajaBusqueda()
        {
            bool hayTexto = !string.IsNullOrEmpty(TxtBuscar.Text);
            TxtPlaceholderBuscar.Visibility = hayTexto ? Visibility.Collapsed : Visibility.Visible;
            BtnLimpiarBusqueda.Visibility = hayTexto ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AplicarFiltros()
        {
            if (_cargandoFiltros || PanelJuegos == null) return;

            string filtroTexto = SinAcentos(TxtBuscar.Text.Trim());
            string? plataformaSeleccionada = CmbPlataforma.SelectedItem as string;

            IEnumerable<Juego> consulta = _todosLosJuegos;

            if (_soloFavoritos)
            {
                consulta = consulta.Where(j => _favoritosIds.Contains(j.Id));
            }
            else if (!string.IsNullOrEmpty(plataformaSeleccionada) && plataformaSeleccionada != TodasLasPlataformas)
            {
                consulta = consulta.Where(j =>
                    string.Equals(j.Plataforma, plataformaSeleccionada, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(filtroTexto))
            {
                consulta = consulta.Where(j =>
                    SinAcentos(j.Titulo).Contains(filtroTexto, StringComparison.OrdinalIgnoreCase) ||
                    SinAcentos(j.Plataforma).Contains(filtroTexto, StringComparison.OrdinalIgnoreCase));
            }

            // Mostrar el banner Destacado solo cuando no hay filtros ni búsqueda activa
            bool sinFiltros = !_soloFavoritos
                              && string.IsNullOrEmpty(filtroTexto)
                              && (string.IsNullOrEmpty(plataformaSeleccionada) || plataformaSeleccionada == TodasLasPlataformas);
            if (BordeDestacado != null)
            {
                BordeDestacado.Visibility = sinFiltros && _juegoDestacado != null
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            consulta = CmbOrden.SelectedIndex switch
            {
                1 => consulta.OrderBy(j => j.Precio),
                2 => consulta.OrderByDescending(j => j.Precio),
                3 => consulta.OrderBy(j => j.Titulo, StringComparer.Create(new CultureInfo("es-ES"), ignoreCase: true)),
                _ => consulta.OrderBy(j => j.Id)
            };

            PintarTarjetas(consulta.ToList());
        }

        private void TxtBuscar_TextChanged(object sender, TextChangedEventArgs e)
        {
            ActualizarEstadoCajaBusqueda();
            AplicarFiltros();
        }

        private void Filtros_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ActualizarEstilosChips();
            AplicarFiltros();
        }

        // --- INTERFAZ NATURAL: VOZ (System.Speech) ---
        private void BtnVoz_Click(object sender, RoutedEventArgs e)
        {
            if (_vozActiva) DetenerVoz();
            else IniciarVoz();
        }

        private void IniciarVoz()
        {
            try
            {
                var info = SpeechRecognitionEngine.InstalledRecognizers()
                    .FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "es")
                    ?? SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault();

                if (info == null)
                {
                    MessageBox.Show("No hay ningún paquete de reconocimiento de voz instalado en Windows.",
                        "Voz no disponible", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _reconocedor = new SpeechRecognitionEngine(info);

                var comandos = new Choices(
                    "añadir al carrito",
                    "ver carrito",
                    "vaciar carrito",
                    "mostrar todos",
                    "mis juegos",
                    "favoritos",
                    "juego aleatorio",
                    "tienda",
                    "buscar mario",
                    "buscar zelda",
                    "buscar sonic",
                    "buscar metal",
                    "buscar crash",
                    "buscar silent",
                    "buscar pokemon",
                    "buscar doom",
                    "buscar resident",
                    "buscar chrono",
                    "buscar goldeneye",
                    "buscar final",
                    "buscar streets",
                    "buscar street",
                    "buscar metroid",
                    "buscar gta",
                    "buscar castlevania",
                    "buscar donkey",
                    "buscar tetris",
                    "buscar pacman",
                    "buscar shadow",
                    "buscar god of war",
                    "buscar golden axe",
                    "buscar monkey island",
                    "buscar mario kart",
                    "buscar mortal kombat",
                    "buscar wolfenstein",
                    "buscar duke",
                    "buscar quake",
                    "buscar prince",
                    "buscar aladdin",
                    "buscar rayman",
                    "buscar bubble",
                    "buscar outrun",
                    "buscar invaders",
                    "buscar tomb raider",
                    "buscar simcity",
                    "buscar lemmings"
                );

                var gb = new GrammarBuilder { Culture = info.Culture };
                gb.Append(comandos);

                _reconocedor.LoadGrammar(new Grammar(gb));
                _reconocedor.SpeechRecognized += Reconocedor_SpeechRecognized;
                _reconocedor.SpeechRecognitionRejected += Reconocedor_SpeechRecognitionRejected;
                _reconocedor.SetInputToDefaultAudioDevice();
                _reconocedor.RecognizeAsync(RecognizeMode.Multiple);

                _vozActiva = true;
                BtnVoz.Content = "⏹ Voz ON";
                BtnVoz.Background = CrearBrush("#FF0055");
                BtnVoz.Foreground = Brushes.White;
                MostrarEstadoVoz("🎙 Escuchando órdenes...", "#161B3A", "#00F0FF", "#00F0FF");
                TxtEstado.Text = "VOZ ACTIVA: Esperando orden en español...";
                Hablar("Control por voz activado");
            }
            catch (Exception ex)
            {
                DetenerVoz();
                MessageBox.Show($"No se pudo iniciar el micrófono:\n{ex.Message}", "Error de voz",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DetenerVoz()
        {
            if (_reconocedor != null)
            {
                _reconocedor.SpeechRecognized -= Reconocedor_SpeechRecognized;
                _reconocedor.SpeechRecognitionRejected -= Reconocedor_SpeechRecognitionRejected;
                _reconocedor.RecognizeAsyncCancel();
                _reconocedor.Dispose();
                _reconocedor = null;
            }

            _vozActiva = false;
            BtnVoz.Content = "🎙 Activar Voz";
            BtnVoz.Background = CrearBrush("#00FF66");
            BtnVoz.Foreground = CrearBrush("#0B0813");
            MostrarEstadoVoz("Voz inactiva", "#1B1433", "#8E80A8", "#38295C");
        }

        private void Reconocedor_SpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
        {
            if (e.Result.Confidence < 0.55f)
            {
                Dispatcher.Invoke(ProcesarInteraccionNoReconocida);
                return;
            }

            string comando = e.Result.Text.ToLowerInvariant();

            Dispatcher.Invoke(() =>
            {
                MostrarEstadoVoz($"Orden reconocida: «{comando}»", "#0A2918", "#00FF66", "#00FF66");
                TxtEstado.Text = $"VOZ: Orden reconocida «{comando}»";

                if (comando == "añadir al carrito")
                {
                    if (VistaTienda.Visibility != Visibility.Visible) MostrarVistaTienda();
                    var primeraTarjeta = PanelJuegos.Children.OfType<TarjetaJuego>().FirstOrDefault();
                    if (primeraTarjeta != null)
                    {
                        AgregarJuegoAlCarrito(
                            primeraTarjeta.JuegoId,
                            primeraTarjeta.Titulo,
                            primeraTarjeta.Plataforma,
                            primeraTarjeta.Precio,
                            primeraTarjeta.CaratulaUrl);
                        Hablar($"Añadido {primeraTarjeta.Titulo} al carrito");
                    }
                    else
                    {
                        Hablar("No hay juegos visibles para añadir al carrito");
                    }
                }
                else if (comando == "ver carrito")
                {
                    Hablar("Abriendo carrito");
                    AbrirCarrito();
                }
                else if (comando == "vaciar carrito")
                {
                    _carrito.Clear();
                    ActualizarResumenCarrito();
                    TxtEstado.Text = "CARRITO: Vaciado mediante orden de voz.";
                    Hablar("Carrito vaciado");
                }
                else if (comando == "mis juegos")
                {
                    MostrarVistaMisJuegos();
                    Hablar("Abriendo mis juegos");
                }
                else if (comando == "favoritos")
                {
                    MostrarVistaTienda();
                    _soloFavoritos = true;
                    ActualizarEstilosChips();
                    AplicarFiltros();
                    Hablar("Mostrando tus juegos favoritos");
                }
                else if (comando == "juego aleatorio")
                {
                    ElegirDestacadoAleatorio();
                    if (_juegoDestacado != null)
                    {
                        Hablar($"Ejecutando {_juegoDestacado.Titulo}");
                        EjecutarJuego(_juegoDestacado, desdeMisJuegos: false);
                    }
                }
                else if (comando == "tienda")
                {
                    MostrarVistaTienda();
                    Hablar("Mostrando tienda");
                }
                else if (comando == "mostrar todos")
                {
                    MostrarVistaTienda();
                    RestablecerFiltros();
                    TxtEstado.Text = "VOZ: Orden reconocida «mostrar todos» — mostrando todo el catálogo.";
                    Hablar("Mostrando todos los juegos");
                }
                else if (comando.StartsWith("buscar "))
                {
                    MostrarVistaTienda();
                    string termino = comando.Replace("buscar ", string.Empty).Trim();
                    if (termino == "pacman") termino = "pac-man";
                    _cargandoFiltros = true;
                    CmbPlataforma.SelectedItem = TodasLasPlataformas;
                    _cargandoFiltros = false;
                    ActualizarEstilosChips();
                    TxtBuscar.Text = termino;
                    Hablar($"Buscando {termino}");
                }
                else
                {
                    ProcesarInteraccionNoReconocida();
                }
            });
        }

        private void Reconocedor_SpeechRecognitionRejected(object? sender, SpeechRecognitionRejectedEventArgs e)
        {
            Dispatcher.Invoke(ProcesarInteraccionNoReconocida);
        }

        private void ProcesarInteraccionNoReconocida()
        {
            ArcadeAudio.ReproducirError();
            MostrarEstadoVoz("Interacción no reconocida", "#3B0A1A", "#FF0055", "#FF0055");
            TxtEstado.Text = "VOZ: Interacción no reconocida";
            Hablar("Interacción no reconocida", forzar: true);
        }

        private static SolidColorBrush CrearBrush(string hex) =>
            (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

        private void MostrarEstadoVoz(string texto, string hexFondo, string hexTexto, string hexBorde)
        {
            TxtEstadoVoz.Text = texto;
            BordeEstadoVoz.Background = CrearBrush(hexFondo);
            BordeEstadoVoz.BorderBrush = CrearBrush(hexBorde);
            TxtEstadoVoz.Foreground = CrearBrush(hexTexto);

            if (PuntoPulsoVoz != null)
            {
                PuntoPulsoVoz.Fill = CrearBrush(hexTexto);
                if (_vozActiva)
                {
                    var pulse = new DoubleAnimation(1.0, 0.2, TimeSpan.FromMilliseconds(650))
                    {
                        AutoReverse = true,
                        RepeatBehavior = RepeatBehavior.Forever
                    };
                    PuntoPulsoVoz.BeginAnimation(OpacityProperty, pulse);
                }
                else
                {
                    PuntoPulsoVoz.BeginAnimation(OpacityProperty, null);
                    PuntoPulsoVoz.Opacity = 0.6;
                }
            }
        }

        private void Hablar(string mensaje, bool forzar = false)
        {
            if (_cerrada || (!_sintesisHabilitada && !forzar)) return;
            try
            {
                _voz.SpeakAsyncCancelAll();
                _voz.SpeakAsync(mensaje);
            }
            catch
            {
                // Ignorar errores de síntesis si el dispositivo de salida no está disponible.
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _cerrada = true;
            _timerReloj.Stop();
            _timerCronometro.Stop();
            _timerToast?.Stop();
            DetenerVoz();
            DetenerNavegadorWebSilencioso();
            _voz.Dispose();
            base.OnClosed(e);
        }
    }
}
