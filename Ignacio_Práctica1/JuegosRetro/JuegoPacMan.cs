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
    /// Pac-Man retro jugable con laberinto neón, bolitas, 4 súper-bolas de poder y 4 fantasmas.
    /// </summary>
    public class JuegoPacMan : IJuegoRetro
    {
        private const int Tile = 24;
        private const double OffsetX = 106;
        private const double OffsetY = 22;

        // # = muro, . = bolita, o = super-bola, ' ' = vacío
        private static readonly string[] MapaBase =
        {
            "###################",
            "#o.......#.......o#",
            "#.##.###.#.###.##.#",
            "#.................#",
            "#.##.#.#####.#.##.#",
            "#....#...#...#....#",
            "####.### # ###.####",
            "   #.#       #.#   ",
            "####.# ## ## #.####",
            "    .  #   #  .    ",
            "####.# ##### #.####",
            "   #.#       #.#   ",
            "#....#...#...#....#",
            "#o##.###.#.###.##o#",
            "###################"
        };

        private class Fantasma
        {
            public int X, Y, Dx, Dy, InicioX, InicioY;
            public string Color = "#FF0055";
        }

        private readonly Random _rng = new();
        private char[,] _mapa = new char[15, 19];
        private readonly List<Fantasma> _fantasmas = new();

        private Canvas? _canvas;
        private Action<int>? _onScore;
        private Action<int>? _onVidas;
        private Action? _onGameOver;

        private int _pacX, _pacY;
        private int _dirX, _dirY;
        private int _nextDirX, _nextDirY;
        private int _vidas = 3;
        private int _score;
        private int _poderTicks;
        private int _tick;
        private bool _bocaAbierta = true;
        private bool _terminado;

        public string NombreModo => "PAC-MAN · LABERINTO NEÓN";
        public string ControlesTexto => "← ↑ → ↓ o WASD Mover · Come las bolitas y las 4 súper-bolas · R Reiniciar";

        public void Iniciar(Canvas canvas, Action<int> onScoreCambio, Action<int> onVidasCambio, Action onGameOver)
        {
            _canvas = canvas;
            _onScore = onScoreCambio;
            _onVidas = onVidasCambio;
            _onGameOver = onGameOver;

            _score = 0;
            _vidas = 3;
            _terminado = false;
            _poderTicks = 0;
            _tick = 0;

            CargarMapa();
            ReiniciarPosiciones();

            _onScore(0);
            _onVidas(_vidas);
            Dibujar();
        }

        private void CargarMapa()
        {
            for (int r = 0; r < MapaBase.Length; r++)
                for (int c = 0; c < MapaBase[r].Length; c++)
                    _mapa[r, c] = MapaBase[r][c];
        }

        private void ReiniciarPosiciones()
        {
            _pacX = 9;
            _pacY = 11;
            _dirX = -1;
            _dirY = 0;
            _nextDirX = -1;
            _nextDirY = 0;

            _fantasmas.Clear();
            _fantasmas.Add(new Fantasma { X = 9, Y = 7, InicioX = 9, InicioY = 7, Dx = 1, Dy = 0, Color = "#FF0055" });
            _fantasmas.Add(new Fantasma { X = 8, Y = 9, InicioX = 8, InicioY = 9, Dx = -1, Dy = 0, Color = "#FF66CC" });
            _fantasmas.Add(new Fantasma { X = 10, Y = 9, InicioX = 10, InicioY = 9, Dx = 1, Dy = 0, Color = "#00F0FF" });
            _fantasmas.Add(new Fantasma { X = 9, Y = 9, InicioX = 9, InicioY = 9, Dx = 0, Dy = -1, Color = "#FFB800" });
        }

        private bool EsMuro(int x, int y)
        {
            if (y < 0 || y >= 15) return true;
            if (x < 0 || x >= 19) return false; // túnel lateral
            return _mapa[y, x] == '#';
        }

        public void Tick()
        {
            if (_terminado) return;
            _tick++;

            if (_poderTicks > 0) _poderTicks--;

            // Mover Pac-Man cada 7 ticks (~9 movimientos/seg)
            if (_tick % 7 == 0)
            {
                _bocaAbierta = !_bocaAbierta;

                if (!EsMuro(_pacX + _nextDirX, _pacY + _nextDirY))
                {
                    _dirX = _nextDirX;
                    _dirY = _nextDirY;
                }

                if (!EsMuro(_pacX + _dirX, _pacY + _dirY))
                {
                    _pacX = (_pacX + _dirX + 19) % 19;
                    _pacY += _dirY;
                }

                char celda = _mapa[_pacY, _pacX];
                if (celda == '.')
                {
                    _mapa[_pacY, _pacX] = ' ';
                    _score += 10;
                    _onScore?.Invoke(_score);
                    ArcadeAudio.ReproducirClick();
                }
                else if (celda == 'o')
                {
                    _mapa[_pacY, _pacX] = ' ';
                    _score += 50;
                    _poderTicks = 280;
                    _onScore?.Invoke(_score);
                    ArcadeAudio.ReproducirMoneda();
                }

                ComprobarColisiones();
                ComprobarNivelCompletado();
                Dibujar();
            }

            // Mover fantasmas cada 9 ticks (un poco más lentos si vulnerables)
            int velFantasma = _poderTicks > 0 ? 12 : 9;
            if (_tick % velFantasma == 0)
            {
                foreach (var f in _fantasmas)
                {
                    MoverFantasma(f);
                }
                ComprobarColisiones();
                Dibujar();
            }
        }

        private void MoverFantasma(Fantasma f)
        {
            var dirs = new List<(int dx, int dy)>();
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                if (dx == -f.Dx && dy == -f.Dy) continue; // evitar dar la vuelta si hay otra salida
                if (!EsMuro(f.X + dx, f.Y + dy)) dirs.Add((dx, dy));
            }

            if (dirs.Count == 0 && !EsMuro(f.X - f.Dx, f.Y - f.Dy))
            {
                dirs.Add((-f.Dx, -f.Dy));
            }

            if (dirs.Count > 0)
            {
                // 45% de persecución directa hacia Pac-Man (o huida si está en modo poder)
                (int dx, int dy) elegido;
                if (_rng.Next(100) < 45)
                {
                    elegido = dirs[0];
                    int mejorDist = _poderTicks > 0 ? -1 : int.MaxValue;
                    foreach (var d in dirs)
                    {
                        int dist = Math.Abs((f.X + d.dx) - _pacX) + Math.Abs((f.Y + d.dy) - _pacY);
                        if (_poderTicks > 0 ? dist > mejorDist : dist < mejorDist)
                        {
                            mejorDist = dist;
                            elegido = d;
                        }
                    }
                }
                else
                {
                    elegido = dirs[_rng.Next(dirs.Count)];
                }

                f.Dx = elegido.dx;
                f.Dy = elegido.dy;
                f.X = (f.X + f.Dx + 19) % 19;
                f.Y += f.Dy;
            }
        }

        private void ComprobarColisiones()
        {
            foreach (var f in _fantasmas)
            {
                if (f.X == _pacX && f.Y == _pacY)
                {
                    if (_poderTicks > 0)
                    {
                        _score += 200;
                        _onScore?.Invoke(_score);
                        ArcadeAudio.ReproducirCompra();
                        f.X = f.InicioX;
                        f.Y = f.InicioY;
                    }
                    else
                    {
                        _vidas--;
                        _onVidas?.Invoke(_vidas);
                        ArcadeAudio.ReproducirError();
                        if (_vidas <= 0)
                        {
                            _terminado = true;
                            _onGameOver?.Invoke();
                        }
                        else
                        {
                            ReiniciarPosiciones();
                        }
                        return;
                    }
                }
            }
        }

        private void ComprobarNivelCompletado()
        {
            for (int r = 0; r < 15; r++)
                for (int c = 0; c < 19; c++)
                    if (_mapa[r, c] is '.' or 'o') return;

            // ¡Nivel limpio! Bonus y nuevo laberinto
            _score += 500;
            _onScore?.Invoke(_score);
            ArcadeAudio.ReproducirCompra();
            CargarMapa();
            ReiniciarPosiciones();
        }

        public void OnKeyDown(Key key)
        {
            if (key is Key.Left or Key.A) { _nextDirX = -1; _nextDirY = 0; }
            else if (key is Key.Right or Key.D) { _nextDirX = 1; _nextDirY = 0; }
            else if (key is Key.Up or Key.W) { _nextDirX = 0; _nextDirY = -1; }
            else if (key is Key.Down or Key.S) { _nextDirX = 0; _nextDirY = 1; }
        }

        public void OnKeyUp(Key key) { }
        public void OnMouseMove(Point pos) { }
        public void OnMouseDown(Point pos) { }

        private void Dibujar()
        {
            if (_canvas == null) return;
            _canvas.Children.Clear();

            for (int r = 0; r < 15; r++)
            {
                for (int c = 0; c < 19; c++)
                {
                    double x = OffsetX + c * Tile;
                    double y = OffsetY + r * Tile;
                    char ch = _mapa[r, c];

                    if (ch == '#')
                    {
                        var muro = new Rectangle
                        {
                            Width = Tile - 2,
                            Height = Tile - 2,
                            RadiusX = 4,
                            RadiusY = 4,
                            Fill = CrearBrush("#171238"),
                            Stroke = CrearBrush("#00F0FF"),
                            StrokeThickness = 1.2
                        };
                        Canvas.SetLeft(muro, x + 1);
                        Canvas.SetTop(muro, y + 1);
                        _canvas.Children.Add(muro);
                    }
                    else if (ch == '.')
                    {
                        var dot = new Ellipse { Width = 5, Height = 5, Fill = CrearBrush("#FFE600") };
                        Canvas.SetLeft(dot, x + Tile / 2.0 - 2.5);
                        Canvas.SetTop(dot, y + Tile / 2.0 - 2.5);
                        _canvas.Children.Add(dot);
                    }
                    else if (ch == 'o')
                    {
                        var pill = new Ellipse { Width = 12, Height = 12, Fill = CrearBrush("#00FF66"), Stroke = Brushes.White, StrokeThickness = 1 };
                        Canvas.SetLeft(pill, x + Tile / 2.0 - 6);
                        Canvas.SetTop(pill, y + Tile / 2.0 - 6);
                        _canvas.Children.Add(pill);
                    }
                }
            }

            // Pac-Man
            var pac = new Ellipse
            {
                Width = Tile - 4,
                Height = Tile - 4,
                Fill = CrearBrush("#FFE600"),
                Stroke = _poderTicks > 0 ? CrearBrush("#00FF66") : CrearBrush("#FFB800"),
                StrokeThickness = _poderTicks > 0 ? 2 : 1
            };
            Canvas.SetLeft(pac, OffsetX + _pacX * Tile + 2);
            Canvas.SetTop(pac, OffsetY + _pacY * Tile + 2);
            _canvas.Children.Add(pac);

            if (_bocaAbierta)
            {
                double mx = OffsetX + _pacX * Tile + Tile / 2.0 + _dirX * 6;
                double my = OffsetY + _pacY * Tile + Tile / 2.0 + _dirY * 6;
                var boca = new Ellipse { Width = 8, Height = 8, Fill = CrearBrush("#06030D") };
                Canvas.SetLeft(boca, mx - 4);
                Canvas.SetTop(boca, my - 4);
                _canvas.Children.Add(boca);
            }

            // Fantasmas
            foreach (var f in _fantasmas)
            {
                string col = _poderTicks > 0 ? (_poderTicks < 60 && (_tick / 6) % 2 == 0 ? "#FFFFFF" : "#2563EB") : f.Color;
                var body = new Border
                {
                    Width = Tile - 4,
                    Height = Tile - 4,
                    CornerRadius = new CornerRadius(10, 10, 3, 3),
                    Background = CrearBrush(col),
                    Child = new TextBlock
                    {
                        Text = _poderTicks > 0 ? "••" : "👀",
                        FontSize = 10,
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Canvas.SetLeft(body, OffsetX + f.X * Tile + 2);
                Canvas.SetTop(body, OffsetY + f.Y * Tile + 2);
                _canvas.Children.Add(body);
            }
        }

        private static SolidColorBrush CrearBrush(string hex) =>
            (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    }
}
