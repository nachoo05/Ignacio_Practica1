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
    /// Space Invaders Neón jugable para el resto de clásicos retro de la biblioteca.
    /// </summary>
    public class JuegoArcadeShooter : IJuegoRetro
    {
        private readonly Random _rng = new();
        private readonly List<Rectangle> _balas = new();
        private readonly List<(FrameworkElement Visual, double Vy, bool EsMoneda)> _enemigos = new();

        private Canvas? _canvas;
        private Action<int>? _onScore;
        private Action<int>? _onVidas;
        private Action? _onGameOver;

        private Polygon? _nave;
        private double _naveX = 314;
        private bool _izqPulsada;
        private bool _derPulsada;
        private int _tick;
        private int _score;
        private int _vidas = 3;
        private bool _terminado;

        public string NombreModo => "SPACE ARCADE · MODO CLÁSICO CRT";
        public string ControlesTexto => "← → o A/D Mover nave · ESPACIO o Clic Disparar · Recoge estrellas ★ · R Reiniciar";

        public void Iniciar(Canvas canvas, Action<int> onScoreCambio, Action<int> onVidasCambio, Action onGameOver)
        {
            _canvas = canvas;
            _onScore = onScoreCambio;
            _onVidas = onVidasCambio;
            _onGameOver = onGameOver;

            _canvas.Children.Clear();
            _balas.Clear();
            _enemigos.Clear();

            _score = 0;
            _vidas = 3;
            _tick = 0;
            _naveX = 314;
            _izqPulsada = false;
            _derPulsada = false;
            _terminado = false;

            DibujarEstrellas();

            _nave = new Polygon
            {
                Points = new PointCollection { new Point(20, 0), new Point(40, 26), new Point(20, 19), new Point(0, 26) },
                Fill = CrearBrush("#00F0FF"),
                Stroke = Brushes.White,
                StrokeThickness = 1.2
            };
            Canvas.SetLeft(_nave, _naveX);
            Canvas.SetTop(_nave, 360);
            _canvas.Children.Add(_nave);

            _onScore(0);
            _onVidas(_vidas);
        }

        private void DibujarEstrellas()
        {
            if (_canvas == null) return;
            for (int i = 0; i < 42; i++)
            {
                var estrella = new Ellipse
                {
                    Width = i % 3 == 0 ? 2.5 : 1.5,
                    Height = i % 3 == 0 ? 2.5 : 1.5,
                    Fill = i % 5 == 0 ? CrearBrush("#00F0FF") : CrearBrush("#4A3B6E"),
                    Opacity = 0.65
                };
                Canvas.SetLeft(estrella, _rng.Next(6, 660));
                Canvas.SetTop(estrella, _rng.Next(6, 396));
                _canvas.Children.Add(estrella);
            }
        }

        public void Tick()
        {
            if (_terminado || _canvas == null || _nave == null) return;
            _tick++;

            const double vel = 6.5;
            if (_izqPulsada) _naveX = Math.Max(8, _naveX - vel);
            if (_derPulsada) _naveX = Math.Min(620, _naveX + vel);
            Canvas.SetLeft(_nave, _naveX);

            int intervalo = Math.Max(22, 46 - _score / 150);
            if (_tick % intervalo == 0)
            {
                GenerarObjeto(_rng.Next(5) == 0);
            }

            for (int i = _balas.Count - 1; i >= 0; i--)
            {
                var b = _balas[i];
                double y = Canvas.GetTop(b) - 10.5;
                if (y < -15)
                {
                    _canvas.Children.Remove(b);
                    _balas.RemoveAt(i);
                }
                else
                {
                    Canvas.SetTop(b, y);
                }
            }

            Rect rectNave = new(_naveX + 4, 362, 32, 22);

            for (int i = _enemigos.Count - 1; i >= 0; i--)
            {
                var (visual, vy, esMoneda) = _enemigos[i];
                double x = Canvas.GetLeft(visual);
                double y = Canvas.GetTop(visual) + vy;
                Canvas.SetTop(visual, y);

                Rect rectObj = new(x, y, 28, 24);

                if (rectObj.IntersectsWith(rectNave))
                {
                    _canvas.Children.Remove(visual);
                    _enemigos.RemoveAt(i);
                    if (esMoneda)
                    {
                        _score += 50;
                        _onScore?.Invoke(_score);
                        ArcadeAudio.ReproducirMoneda();
                    }
                    else
                    {
                        PerderVida();
                    }
                    continue;
                }

                if (!esMoneda)
                {
                    bool hit = false;
                    for (int j = _balas.Count - 1; j >= 0; j--)
                    {
                        var b = _balas[j];
                        Rect rb = new(Canvas.GetLeft(b), Canvas.GetTop(b), b.Width, b.Height);
                        if (rectObj.IntersectsWith(rb))
                        {
                            _canvas.Children.Remove(b);
                            _balas.RemoveAt(j);
                            _canvas.Children.Remove(visual);
                            _enemigos.RemoveAt(i);
                            _score += 25;
                            _onScore?.Invoke(_score);
                            ArcadeAudio.ReproducirImpacto();
                            hit = true;
                            break;
                        }
                    }
                    if (hit) continue;
                }

                if (y > 406)
                {
                    _canvas.Children.Remove(visual);
                    _enemigos.RemoveAt(i);
                    if (!esMoneda) PerderVida();
                }
            }
        }

        private void GenerarObjeto(bool esMoneda)
        {
            if (_canvas == null) return;
            double x = _rng.Next(18, 624);
            double velocidad = (esMoneda ? 3.2 : 2.3 + Math.Min(3.4, _score / 400.0)) + _rng.NextDouble() * 1.1;

            FrameworkElement visual;
            if (esMoneda)
            {
                visual = new Border
                {
                    Width = 24,
                    Height = 24,
                    CornerRadius = new CornerRadius(12),
                    Background = CrearBrush("#FFE600"),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(1.5),
                    Child = new TextBlock
                    {
                        Text = "★",
                        Foreground = CrearBrush("#0B0813"),
                        FontWeight = FontWeights.Black,
                        FontSize = 12,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
            }
            else
            {
                string[] colores = { "#FF007F", "#BD00FF", "#FF3366", "#00FF66" };
                visual = new Border
                {
                    Width = 30,
                    Height = 24,
                    CornerRadius = new CornerRadius(6),
                    Background = CrearBrush("#1B1433"),
                    BorderBrush = CrearBrush(colores[_rng.Next(colores.Length)]),
                    BorderThickness = new Thickness(1.6),
                    Child = new TextBlock
                    {
                        Text = "👾",
                        FontSize = 14,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
            }

            Canvas.SetLeft(visual, x);
            Canvas.SetTop(visual, -26);
            _canvas.Children.Add(visual);
            _enemigos.Add((visual, velocidad, esMoneda));
        }

        private void Disparar()
        {
            if (_terminado || _canvas == null || _balas.Count >= 6) return;
            var b = new Rectangle { Width = 4, Height = 14, RadiusX = 2, RadiusY = 2, Fill = CrearBrush("#FF007F") };
            Canvas.SetLeft(b, _naveX + 18);
            Canvas.SetTop(b, 346);
            _canvas.Children.Add(b);
            _balas.Add(b);
            ArcadeAudio.ReproducirDisparo();
        }

        private void PerderVida()
        {
            _vidas--;
            _onVidas?.Invoke(_vidas);
            ArcadeAudio.ReproducirError();
            if (_vidas <= 0)
            {
                _terminado = true;
                _onGameOver?.Invoke();
            }
        }

        public void OnKeyDown(Key key)
        {
            if (key is Key.Left or Key.A) _izqPulsada = true;
            else if (key is Key.Right or Key.D) _derPulsada = true;
            else if (key == Key.Space) Disparar();
        }

        public void OnKeyUp(Key key)
        {
            if (key is Key.Left or Key.A) _izqPulsada = false;
            else if (key is Key.Right or Key.D) _derPulsada = false;
        }

        public void OnMouseMove(Point pos) { }
        public void OnMouseDown(Point pos) => Disparar();

        private static SolidColorBrush CrearBrush(string hex) =>
            (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    }
}
