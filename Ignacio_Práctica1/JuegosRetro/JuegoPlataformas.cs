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
    /// Plataformas retro scroll lateral temático (Mario / Sonic / Crash / Donkey Kong) con salto doble y aplastamiento.
    /// </summary>
    public class JuegoPlataformas : IJuegoRetro
    {
        private const double SueloY = 332;
        private const double JugadorX = 110;

        private readonly string _tema;
        private readonly string _heroeEmoji;
        private readonly string _coleccionableEmoji;
        private readonly string _enemigoEmoji;
        private readonly string _colorHeroe;
        private readonly string _colorSuelo;

        private readonly Random _rng = new();
        private readonly List<(double X, double Y, double W, double H, bool EsMoneda)> _objetos = new();

        private Canvas? _canvas;
        private Action<int>? _onScore;
        private Action<int>? _onVidas;
        private Action? _onGameOver;

        private double _y = SueloY - 36;
        private double _vy;
        private int _saltosDisponibles = 2;
        private int _vidas = 3;
        private int _score;
        private int _tick;
        private int _invulnerableTicks;
        private double _scroll;
        private bool _terminado;

        public string NombreModo { get; }
        public string ControlesTexto => "ESPACIO / ↑ / W / Clic: Saltar (Doble salto) · Salta sobre enemigos · R Reiniciar";

        public JuegoPlataformas(string tituloJuego)
        {
            string t = tituloJuego.ToLowerInvariant();
            if (t.Contains("sonic"))
            {
                _tema = "SONIC";
                NombreModo = "SONIC RUNNER · GREEN HILL NEÓN";
                _heroeEmoji = "🦔";
                _coleccionableEmoji = "💍";
                _enemigoEmoji = "🦀";
                _colorHeroe = "#00F0FF";
                _colorSuelo = "#00FF66";
            }
            else if (t.Contains("crash") || t.Contains("donkey"))
            {
                _tema = "JUNGLA";
                NombreModo = "AVENTURA PLATAFORMAS · MODO RETRO";
                _heroeEmoji = t.Contains("donkey") ? "🦍" : "🦊";
                _coleccionableEmoji = t.Contains("donkey") ? "🍌" : "🍎";
                _enemigoEmoji = "💣";
                _colorHeroe = "#FF8800";
                _colorSuelo = "#FFE600";
            }
            else
            {
                _tema = "MARIO";
                NombreModo = "SUPER MARIO · PLATAFORMAS RETRO";
                _heroeEmoji = "🍄";
                _coleccionableEmoji = "🪙";
                _enemigoEmoji = "👾";
                _colorHeroe = "#FF0055";
                _colorSuelo = "#00FF66";
            }
        }

        public void Iniciar(Canvas canvas, Action<int> onScoreCambio, Action<int> onVidasCambio, Action onGameOver)
        {
            _canvas = canvas;
            _onScore = onScoreCambio;
            _onVidas = onVidasCambio;
            _onGameOver = onGameOver;

            _objetos.Clear();
            _y = SueloY - 36;
            _vy = 0;
            _saltosDisponibles = 2;
            _vidas = 3;
            _score = 0;
            _tick = 0;
            _invulnerableTicks = 0;
            _scroll = 0;
            _terminado = false;

            _onScore(0);
            _onVidas(_vidas);
            Dibujar();
        }

        private void Saltar()
        {
            if (_terminado || _saltosDisponibles <= 0) return;
            _vy = _saltosDisponibles == 2 ? -13.2 : -11.4;
            _saltosDisponibles--;
            ArcadeAudio.ReproducirDisparo();
        }

        public void Tick()
        {
            if (_terminado) return;
            _tick++;

            if (_invulnerableTicks > 0) _invulnerableTicks--;

            double velocidad = 5.4 + Math.Min(4.5, _score / 350.0);
            _scroll = (_scroll + velocidad) % 48;

            // Física de salto
            _vy += 0.72;
            _y += _vy;
            if (_y >= SueloY - 36)
            {
                _y = SueloY - 36;
                _vy = 0;
                _saltosDisponibles = 2;
            }

            if (_tick % 12 == 0)
            {
                _score += 5;
                _onScore?.Invoke(_score);
            }

            // Generar monedas/anillos y enemigos
            if (_tick % 56 == 0)
            {
                bool esMoneda = _rng.Next(100) < 48;
                double oy = esMoneda ? SueloY - _rng.Next(54, 155) : SueloY - 32;
                _objetos.Add((690, oy, 30, 30, esMoneda));
            }

            Rect rectHeroe = new(JugadorX + 4, _y + 4, 28, 30);

            for (int i = _objetos.Count - 1; i >= 0; i--)
            {
                var obj = _objetos[i];
                obj.X -= velocidad;
                _objetos[i] = obj;

                if (obj.X < -45)
                {
                    _objetos.RemoveAt(i);
                    continue;
                }

                Rect rectObj = new(obj.X, obj.Y, obj.W, obj.H);
                if (rectHeroe.IntersectsWith(rectObj))
                {
                    if (obj.EsMoneda)
                    {
                        _objetos.RemoveAt(i);
                        _score += 50;
                        _onScore?.Invoke(_score);
                        ArcadeAudio.ReproducirMoneda();
                    }
                    else if (_vy > 1.5 && (_y + 30) < (obj.Y + 18))
                    {
                        // Aplastar enemigo desde arriba
                        _objetos.RemoveAt(i);
                        _vy = -9.5;
                        _saltosDisponibles = 1;
                        _score += 75;
                        _onScore?.Invoke(_score);
                        ArcadeAudio.ReproducirImpacto();
                    }
                    else if (_invulnerableTicks == 0)
                    {
                        _objetos.RemoveAt(i);
                        _vidas--;
                        _invulnerableTicks = 45;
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
            }

            Dibujar();
        }

        public void OnKeyDown(Key key)
        {
            if (key is Key.Space or Key.Up or Key.W) Saltar();
        }

        public void OnKeyUp(Key key) { }
        public void OnMouseMove(Point pos) { }
        public void OnMouseDown(Point pos) => Saltar();

        private void Dibujar()
        {
            if (_canvas == null) return;
            _canvas.Children.Clear();

            // Horizonte retro neón
            for (int i = 0; i < 6; i++)
            {
                var nube = new Border
                {
                    Width = 68,
                    Height = 16,
                    CornerRadius = new CornerRadius(8),
                    Background = CrearBrush("#1B1433"),
                    BorderBrush = CrearBrush("#38295C"),
                    BorderThickness = new Thickness(1)
                };
                double nx = ((i * 145) - (_tick * 1.1)) % 740;
                if (nx < -70) nx += 740;
                Canvas.SetLeft(nube, nx);
                Canvas.SetTop(nube, 36 + (i % 3) * 38);
                _canvas.Children.Add(nube);
            }

            // Suelo retro con cuadrícula móvil
            var suelo = new Rectangle
            {
                Width = 668,
                Height = 72,
                Fill = CrearBrush("#130F24"),
                Stroke = CrearBrush(_colorSuelo),
                StrokeThickness = 2
            };
            Canvas.SetLeft(suelo, 0);
            Canvas.SetTop(suelo, SueloY);
            _canvas.Children.Add(suelo);

            for (double gx = -_scroll; gx < 680; gx += 48)
            {
                var tile = new Rectangle
                {
                    Width = 24,
                    Height = 12,
                    Fill = CrearBrush(_tema == "SONIC" ? "#1E293B" : "#261E38")
                };
                Canvas.SetLeft(tile, gx);
                Canvas.SetTop(tile, SueloY + 6);
                _canvas.Children.Add(tile);
            }

            // Objetos (monedas/anillos y enemigos)
            foreach (var obj in _objetos)
            {
                var visual = new Border
                {
                    Width = obj.W,
                    Height = obj.H,
                    CornerRadius = new CornerRadius(obj.EsMoneda ? 15 : 6),
                    Background = CrearBrush(obj.EsMoneda ? "#2A2208" : "#3B0A1A"),
                    BorderBrush = CrearBrush(obj.EsMoneda ? "#FFE600" : "#FF007F"),
                    BorderThickness = new Thickness(1.5),
                    Child = new TextBlock
                    {
                        Text = obj.EsMoneda ? _coleccionableEmoji : _enemigoEmoji,
                        FontSize = 15,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Canvas.SetLeft(visual, obj.X);
                Canvas.SetTop(visual, obj.Y);
                _canvas.Children.Add(visual);
            }

            // Héroe
            var heroe = new Border
            {
                Width = 36,
                Height = 36,
                CornerRadius = new CornerRadius(10),
                Background = CrearBrush("#1B1433"),
                BorderBrush = CrearBrush(_colorHeroe),
                BorderThickness = new Thickness(2),
                Opacity = (_invulnerableTicks > 0 && (_tick / 4) % 2 == 0) ? 0.35 : 1.0,
                Child = new TextBlock
                {
                    Text = _heroeEmoji,
                    FontSize = 20,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Canvas.SetLeft(heroe, JugadorX);
            Canvas.SetTop(heroe, _y);
            _canvas.Children.Add(heroe);
        }

        private static SolidColorBrush CrearBrush(string hex) =>
            (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    }
}
