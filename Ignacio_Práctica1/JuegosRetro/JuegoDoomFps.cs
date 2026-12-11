using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CatalogoJuegos.JuegosRetro
{
    /// <summary>
    /// Shooter en primera persona estilo DOOM / 007 / Resident Evil con pasillo 3D en perspectiva y mira por ratón.
    /// </summary>
    public class JuegoDoomFps : IJuegoRetro
    {
        private class Objetivo
        {
            public double RelX;     // -1.0 a 1.0 desde el centro
            public double Depth;    // 0.15 (lejos) hasta 1.0 (ataque)
            public double Velocidad;
            public string Emoji = "👹";
            public string Color = "#FF0055";
        }

        private readonly Random _rng = new();
        private readonly List<Objetivo> _objetivos = new();

        private Canvas? _canvas;
        private Action<int>? _onScore;
        private Action<int>? _onVidas;
        private Action? _onGameOver;

        private Point _mira = new(334, 202);
        private int _flashDisparo;
        private int _vidas = 3;
        private int _score;
        private int _tick;
        private bool _terminado;

        public string NombreModo { get; }
        public string ControlesTexto => "Ratón: Apuntar · Clic izquierdo o ESPACIO: Disparar · ← → Mover mira · R Reiniciar";

        public JuegoDoomFps(string tituloJuego)
        {
            string t = tituloJuego.ToLowerInvariant();
            NombreModo = t.Contains("doom")
                ? "DOOM (1993) · PASILLO FPS RETRO"
                : t.Contains("resident") || t.Contains("silent")
                    ? "SURVIVAL HORROR · MODO SHOOTER FPS"
                    : "OPERACIÓN TÁCTICA · MODO FPS RETRO";
        }

        public void Iniciar(Canvas canvas, Action<int> onScoreCambio, Action<int> onVidasCambio, Action onGameOver)
        {
            _canvas = canvas;
            _onScore = onScoreCambio;
            _onVidas = onVidasCambio;
            _onGameOver = onGameOver;

            _objetivos.Clear();
            _mira = new Point(334, 202);
            _flashDisparo = 0;
            _vidas = 3;
            _score = 0;
            _tick = 0;
            _terminado = false;

            _onScore(0);
            _onVidas(_vidas);
            Dibujar();
        }

        public void Tick()
        {
            if (_terminado) return;
            _tick++;
            if (_flashDisparo > 0) _flashDisparo--;

            int intervalo = Math.Max(30, 62 - _score / 120);
            if (_tick % intervalo == 0 && _objetivos.Count < 5)
            {
                string[] iconos = { "👹", "💀", "👾", "🧟" };
                string[] colores = { "#FF0055", "#FF6600", "#BD00FF", "#00FF66" };
                int idx = _rng.Next(iconos.Length);
                _objetivos.Add(new Objetivo
                {
                    RelX = (_rng.NextDouble() * 1.4) - 0.7,
                    Depth = 0.16,
                    Velocidad = 0.005 + Math.Min(0.006, _score / 120000.0) + _rng.NextDouble() * 0.003,
                    Emoji = iconos[idx],
                    Color = colores[idx]
                });
            }

            for (int i = _objetivos.Count - 1; i >= 0; i--)
            {
                var o = _objetivos[i];
                o.Depth += o.Velocidad;
                if (o.Depth >= 1.0)
                {
                    _objetivos.RemoveAt(i);
                    _vidas--;
                    _onVidas?.Invoke(_vidas);
                    ArcadeAudio.ReproducirError();
                    if (_vidas <= 0)
                    {
                        _terminado = true;
                        _onGameOver?.Invoke();
                        return;
                    }
                }
            }

            Dibujar();
        }

        private void DispararEn(Point punto)
        {
            if (_terminado) return;
            _flashDisparo = 5;
            ArcadeAudio.ReproducirDisparo();

            // Comprobar impactos del más cercano al más lejano
            _objetivos.Sort((a, b) => b.Depth.CompareTo(a.Depth));
            for (int i = 0; i < _objetivos.Count; i++)
            {
                Rect hitbox = CalcularRectObjetivo(_objetivos[i]);
                if (hitbox.Contains(punto))
                {
                    int pts = _objetivos[i].Depth < 0.45 ? 100 : 50;
                    _objetivos.RemoveAt(i);
                    _score += pts;
                    _onScore?.Invoke(_score);
                    ArcadeAudio.ReproducirImpacto();
                    break;
                }
            }

            Dibujar();
        }

        private static Rect CalcularRectObjetivo(Objetivo o)
        {
            double cx = 334 + o.RelX * 260 * o.Depth;
            double cy = 195 + (o.Depth - 0.25) * 85;
            double size = 24 + o.Depth * 86;
            return new Rect(cx - size / 2, cy - size / 2, size, size);
        }

        public void OnKeyDown(Key key)
        {
            if (key is Key.Left or Key.A) _mira = new Point(Math.Max(20, _mira.X - 24), _mira.Y);
            else if (key is Key.Right or Key.D) _mira = new Point(Math.Min(648, _mira.X + 24), _mira.Y);
            else if (key is Key.Up or Key.W) _mira = new Point(_mira.X, Math.Max(20, _mira.Y - 24));
            else if (key is Key.Down or Key.S) _mira = new Point(_mira.X, Math.Min(350, _mira.Y + 24));
            else if (key == Key.Space) DispararEn(_mira);
        }

        public void OnKeyUp(Key key) { }

        public void OnMouseMove(Point pos)
        {
            _mira = pos;
        }

        public void OnMouseDown(Point pos)
        {
            _mira = pos;
            DispararEn(pos);
        }

        private void Dibujar()
        {
            if (_canvas == null) return;
            _canvas.Children.Clear();

            // Pasillo 3D en perspectiva retro
            var fondoFondo = new Rectangle { Width = 180, Height = 110, Fill = CrearBrush("#0D061A"), Stroke = CrearBrush("#FF0055"), StrokeThickness = 1.2 };
            Canvas.SetLeft(fondoFondo, 244);
            Canvas.SetTop(fondoFondo, 130);
            _canvas.Children.Add(fondoFondo);

            DibujarLinea(0, 0, 244, 130, "#BD00FF");
            DibujarLinea(668, 0, 424, 130, "#BD00FF");
            DibujarLinea(0, 370, 244, 240, "#00F0FF");
            DibujarLinea(668, 370, 424, 240, "#00F0FF");

            // Objetivos ordenados de lejos a cerca
            var ordenados = new List<Objetivo>(_objetivos);
            ordenados.Sort((a, b) => a.Depth.CompareTo(b.Depth));

            foreach (var o in ordenados)
            {
                Rect r = CalcularRectObjetivo(o);
                var sprite = new Border
                {
                    Width = r.Width,
                    Height = r.Height,
                    CornerRadius = new CornerRadius(10),
                    Background = CrearBrush("#240A1E"),
                    BorderBrush = CrearBrush(o.Color),
                    BorderThickness = new Thickness(1.8),
                    Child = new TextBlock
                    {
                        Text = o.Emoji,
                        FontSize = Math.Max(14, r.Height * 0.56),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Canvas.SetLeft(sprite, r.X);
                Canvas.SetTop(sprite, r.Y);
                _canvas.Children.Add(sprite);
            }

            // Cañón retro inferior + fogonazo
            var arma = new Rectangle
            {
                Width = 44,
                Height = 56,
                RadiusX = 6,
                RadiusY = 6,
                Fill = CrearBrush("#1B1433"),
                Stroke = CrearBrush("#00F0FF"),
                StrokeThickness = 2
            };
            Canvas.SetLeft(arma, 312 + (_mira.X - 334) * 0.18);
            Canvas.SetTop(arma, 354 + (_flashDisparo > 0 ? 6 : 0));
            _canvas.Children.Add(arma);

            if (_flashDisparo > 0)
            {
                var flash = new Ellipse
                {
                    Width = 36,
                    Height = 36,
                    Fill = CrearBrush("#FFE600"),
                    Opacity = 0.85
                };
                Canvas.SetLeft(flash, 316 + (_mira.X - 334) * 0.18);
                Canvas.SetTop(flash, 326);
                _canvas.Children.Add(flash);
            }

            // Mira telescópica neón
            var aro = new Ellipse
            {
                Width = 28,
                Height = 28,
                Stroke = CrearBrush("#00FF66"),
                StrokeThickness = 1.6
            };
            Canvas.SetLeft(aro, _mira.X - 14);
            Canvas.SetTop(aro, _mira.Y - 14);
            _canvas.Children.Add(aro);
            DibujarLinea(_mira.X - 18, _mira.Y, _mira.X + 18, _mira.Y, "#00FF66");
            DibujarLinea(_mira.X, _mira.Y - 18, _mira.X, _mira.Y + 18, "#00FF66");
        }

        private void DibujarLinea(double x1, double y1, double x2, double y2, string colorHex)
        {
            if (_canvas == null) return;
            _canvas.Children.Add(new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = CrearBrush(colorHex),
                StrokeThickness = 1.2,
                Opacity = 0.75
            });
        }

        private static SolidColorBrush CrearBrush(string hex) =>
            (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    }
}
