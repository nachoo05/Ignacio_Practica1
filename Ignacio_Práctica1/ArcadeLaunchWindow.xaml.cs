using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CatalogoJuegos.JuegosRetro;

namespace CatalogoJuegos
{
    public partial class ArcadeLaunchWindow : Window
    {
        private readonly DispatcherTimer _bootTimer = new();
        private readonly DispatcherTimer _gameTimer = new();
        private readonly IJuegoRetro _motor;

        private int _scoreActual;
        private int _vidasActuales = 3;
        private int _bootPaso;
        private bool _jugando;
        private bool _gameOver;

        public int MejorPuntuacion { get; private set; }

        public ArcadeLaunchWindow(Juego juego, string usuario, int highScoreActual)
        {
            InitializeComponent();
            MejorPuntuacion = highScoreActual;
            _motor = CrearMotorParaJuego(juego.Titulo);

            Title = $"NEON ARCADE · {juego.Titulo}";
            TxtTituloJuego.Text = juego.Titulo.ToUpperInvariant();
            TxtConsolaJugador.Text = $"{juego.Plataforma.ToUpperInvariant()} · {_motor.NombreModo} · P1: {usuario.ToUpperInvariant()}";
            TxtControles.Text = _motor.ControlesTexto;
            TxtBootMotor.Text = $"MOTOR: {_motor.NombreModo}";
            TxtHighScore.Text = $"HI: {MejorPuntuacion:0000}";

            CargarCaratula(juego.CaratulaUrl);

            _bootTimer.Interval = TimeSpan.FromMilliseconds(45);
            _bootTimer.Tick += BootTimer_Tick;

            _gameTimer.Interval = TimeSpan.FromMilliseconds(16);
            _gameTimer.Tick += GameTimer_Tick;

            Loaded += (_, _) =>
            {
                ArcadeAudio.ReproducirInicioJuego();
                _bootTimer.Start();
            };
        }

        public static IJuegoRetro CrearMotorParaJuego(string titulo)
        {
            string t = (titulo ?? string.Empty).ToLowerInvariant();
            if (t.Contains("tetris")) return new JuegoTetris();
            if (t.Contains("pac-man") || t.Contains("pacman")) return new JuegoPacMan();
            if (t.Contains("mario") || t.Contains("sonic") || t.Contains("crash") || t.Contains("donkey"))
                return new JuegoPlataformas(titulo ?? string.Empty);
            if (t.Contains("doom") || t.Contains("goldeneye") || t.Contains("resident") || t.Contains("silent") || t.Contains("metal"))
                return new JuegoDoomFps(titulo ?? string.Empty);
            return new JuegoArcadeShooter();
        }

        public static string ObtenerEtiquetaBotonJugar(string titulo)
        {
            string t = (titulo ?? string.Empty).ToLowerInvariant();
            if (t.Contains("tetris")) return "▶ JUGAR TETRIS";
            if (t.Contains("pac-man") || t.Contains("pacman")) return "▶ JUGAR PAC-MAN";
            if (t.Contains("mario") || t.Contains("sonic") || t.Contains("crash") || t.Contains("donkey"))
                return "▶ JUGAR PLATAFORMAS";
            if (t.Contains("doom") || t.Contains("goldeneye") || t.Contains("resident") || t.Contains("silent") || t.Contains("metal"))
                return "▶ JUGAR SHOOTER FPS";
            return "▶ JUGAR ARCADE CRT";
        }

        private void CargarCaratula(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(url, UriKind.RelativeOrAbsolute);
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                ImgCartucho.Source = bmp;
            }
            catch
            {
                ImgCartucho.Source = null;
            }
        }

        private void BootTimer_Tick(object? sender, EventArgs e)
        {
            _bootPaso++;
            double progreso = Math.Min(1.0, _bootPaso / 18.0);
            BarraCarga.Width = progreso * 434;

            TxtBootEstado.Text = _bootPaso switch
            {
                < 5 => "MOUNTING ROM CARTRIDGE...",
                < 10 => "LOADING RETRO ENGINE...",
                < 15 => "SYNCING 60Hz CRT... LOCKED",
                _ => "READY PLAYER ONE! [START]"
            };

            if (_bootPaso >= 20)
            {
                _bootTimer.Stop();
                OverlayBoot.Visibility = Visibility.Collapsed;
                IniciarPartida();
            }
        }

        private void IniciarPartida()
        {
            _scoreActual = 0;
            _vidasActuales = 3;
            _gameOver = false;
            _jugando = true;
            OverlayGameOver.Visibility = Visibility.Collapsed;

            _motor.Iniciar(
                CanvasArcade,
                score =>
                {
                    _scoreActual = score;
                    if (score > MejorPuntuacion) MejorPuntuacion = score;
                    ActualizarHud();
                },
                vidas =>
                {
                    _vidasActuales = vidas;
                    ActualizarHud();
                },
                () =>
                {
                    _jugando = false;
                    _gameOver = true;
                    _gameTimer.Stop();
                    TxtFinalScore.Text = $"PUNTUACIÓN FINAL: {_scoreActual:0000} · RÉCORD: {MejorPuntuacion:0000}";
                    OverlayGameOver.Visibility = Visibility.Visible;
                });

            ActualizarHud();
            _gameTimer.Start();
            Focus();
        }

        private void GameTimer_Tick(object? sender, EventArgs e)
        {
            if (_jugando) _motor.Tick();
        }

        private void ActualizarHud()
        {
            TxtScore.Text = $"SCORE: {_scoreActual:0000}";
            TxtHighScore.Text = $"HI: {MejorPuntuacion:0000}";
            TxtVidas.Text = _vidasActuales > 0 ? new string('♥', _vidasActuales) : "✖";
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
                return;
            }
            if (e.Key == Key.R && (_gameOver || _jugando))
            {
                IniciarPartida();
                return;
            }
            if (_jugando)
            {
                _motor.OnKeyDown(e.Key);
                if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right or Key.Space)
                {
                    e.Handled = true;
                }
            }
        }

        private void Window_KeyUp(object sender, KeyEventArgs e)
        {
            if (_jugando) _motor.OnKeyUp(e.Key);
        }

        private void CanvasArcade_MouseMove(object sender, MouseEventArgs e)
        {
            if (_jugando) _motor.OnMouseMove(e.GetPosition(CanvasArcade));
        }

        private void CanvasArcade_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_jugando) _motor.OnMouseDown(e.GetPosition(CanvasArcade));
        }

        private void BtnReiniciar_Click(object sender, RoutedEventArgs e)
        {
            _bootTimer.Stop();
            OverlayBoot.Visibility = Visibility.Collapsed;
            IniciarPartida();
        }

        private void BtnSalirCabina_Click(object sender, RoutedEventArgs e) => Close();

        protected override void OnClosed(EventArgs e)
        {
            _bootTimer.Stop();
            _gameTimer.Stop();
            base.OnClosed(e);
        }
    }
}
