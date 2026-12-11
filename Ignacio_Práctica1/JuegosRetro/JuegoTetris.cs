using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CatalogoJuegos.JuegosRetro
{
    /// <summary>
    /// Tetris retro completo (tablero 10x20, 7 tetrominós, rotación con wall-kick, caída rápida y líneas).
    /// </summary>
    public class JuegoTetris : IJuegoRetro
    {
        private const int Cols = 10;
        private const int Rows = 20;
        private const int Cell = 19;
        private const double OffsetX = 239;
        private const double OffsetY = 12;

        private static readonly (int[,] Shape, string Color)[] Piezas =
        {
            (new[,] { {1,1,1,1} }, "#00F0FF"),             // I
            (new[,] { {1,1}, {1,1} }, "#FFE600"),           // O
            (new[,] { {0,1,0}, {1,1,1} }, "#BD00FF"),       // T
            (new[,] { {0,1,1}, {1,1,0} }, "#00FF66"),       // S
            (new[,] { {1,1,0}, {0,1,1} }, "#FF0055"),       // Z
            (new[,] { {1,0,0}, {1,1,1} }, "#3B82F6"),       // J
            (new[,] { {0,0,1}, {1,1,1} }, "#FF8800")        // L
        };

        private readonly Random _rng = new();
        private string?[,] _tablero = new string?[Rows, Cols];
        private int[,] _actualShape = Piezas[0].Shape;
        private string _actualColor = Piezas[0].Color;
        private int _siguienteIdx;
        private int _px;
        private int _py;

        private Canvas? _canvas;
        private Action<int>? _onScore;
        private Action<int>? _onVidas;
        private Action? _onGameOver;

        private int _score;
        private int _lineas;
        private int _tick;
        private bool _terminado;

        public string NombreModo => "TETRIS · MODO CLÁSICO 10×20";
        public string ControlesTexto => "← → Mover · ↑ / W Rotar · ↓ Bajar · ESPACIO Caída rápida · R Reiniciar";

        public void Iniciar(Canvas canvas, Action<int> onScoreCambio, Action<int> onVidasCambio, Action onGameOver)
        {
            _canvas = canvas;
            _onScore = onScoreCambio;
            _onVidas = onVidasCambio;
            _onGameOver = onGameOver;

            _tablero = new string?[Rows, Cols];
            _score = 0;
            _lineas = 0;
            _tick = 0;
            _terminado = false;
            _siguienteIdx = _rng.Next(Piezas.Length);

            _onScore(0);
            _onVidas(1);

            GenerarPieza();
            Dibujar();
        }

        private void GenerarPieza()
        {
            var pieza = Piezas[_siguienteIdx];
            _siguienteIdx = _rng.Next(Piezas.Length);

            _actualShape = (int[,])pieza.Shape.Clone();
            _actualColor = pieza.Color;
            _px = (Cols - _actualShape.GetLength(1)) / 2;
            _py = 0;

            if (!EsPosicionValida(_actualShape, _px, _py))
            {
                _terminado = true;
                ArcadeAudio.ReproducirError();
                _onVidas?.Invoke(0);
                _onGameOver?.Invoke();
            }
        }

        private bool EsPosicionValida(int[,] shape, int x, int y)
        {
            int h = shape.GetLength(0);
            int w = shape.GetLength(1);
            for (int r = 0; r < h; r++)
            {
                for (int c = 0; c < w; c++)
                {
                    if (shape[r, c] == 0) continue;
                    int nx = x + c;
                    int ny = y + r;
                    if (nx < 0 || nx >= Cols || ny < 0 || ny >= Rows) return false;
                    if (_tablero[ny, nx] != null) return false;
                }
            }
            return true;
        }

        private void FijarPieza()
        {
            int h = _actualShape.GetLength(0);
            int w = _actualShape.GetLength(1);
            for (int r = 0; r < h; r++)
            {
                for (int c = 0; c < w; c++)
                {
                    if (_actualShape[r, c] != 0 && _py + r >= 0 && _py + r < Rows)
                    {
                        _tablero[_py + r, _px + c] = _actualColor;
                    }
                }
            }

            int limpiadas = 0;
            for (int r = Rows - 1; r >= 0; r--)
            {
                bool completa = true;
                for (int c = 0; c < Cols; c++)
                {
                    if (_tablero[r, c] == null) { completa = false; break; }
                }

                if (completa)
                {
                    limpiadas++;
                    for (int rr = r; rr > 0; rr--)
                        for (int c = 0; c < Cols; c++)
                            _tablero[rr, c] = _tablero[rr - 1, c];
                    for (int c = 0; c < Cols; c++)
                        _tablero[0, c] = null;
                    r++;
                }
            }

            if (limpiadas > 0)
            {
                _lineas += limpiadas;
                _score += limpiadas switch { 1 => 100, 2 => 300, 3 => 500, _ => 800 };
                ArcadeAudio.ReproducirMoneda();
            }
            else
            {
                _score += 10;
                ArcadeAudio.ReproducirClick();
            }

            _onScore?.Invoke(_score);
            GenerarPieza();
        }

        private void Rotar()
        {
            int h = _actualShape.GetLength(0);
            int w = _actualShape.GetLength(1);
            var rotada = new int[w, h];
            for (int r = 0; r < h; r++)
                for (int c = 0; c < w; c++)
                    rotada[c, h - 1 - r] = _actualShape[r, c];

            // Wall-kick básico
            foreach (int dx in new[] { 0, -1, 1, -2, 2 })
            {
                if (EsPosicionValida(rotada, _px + dx, _py))
                {
                    _actualShape = rotada;
                    _px += dx;
                    ArcadeAudio.ReproducirClick();
                    return;
                }
            }
        }

        public void Tick()
        {
            if (_terminado) return;

            _tick++;
            int velocidad = Math.Max(7, 28 - (_lineas / 2) * 2);
            if (_tick % velocidad == 0)
            {
                if (EsPosicionValida(_actualShape, _px, _py + 1))
                {
                    _py++;
                }
                else
                {
                    FijarPieza();
                }
                Dibujar();
            }
        }

        public void OnKeyDown(Key key)
        {
            if (_terminado) return;

            if (key is Key.Left or Key.A)
            {
                if (EsPosicionValida(_actualShape, _px - 1, _py)) _px--;
            }
            else if (key is Key.Right or Key.D)
            {
                if (EsPosicionValida(_actualShape, _px + 1, _py)) _px++;
            }
            else if (key is Key.Down or Key.S)
            {
                if (EsPosicionValida(_actualShape, _px, _py + 1)) _py++;
                else FijarPieza();
            }
            else if (key is Key.Up or Key.W)
            {
                Rotar();
            }
            else if (key == Key.Space)
            {
                while (EsPosicionValida(_actualShape, _px, _py + 1)) _py++;
                FijarPieza();
            }

            Dibujar();
        }

        public void OnKeyUp(Key key) { }
        public void OnMouseMove(Point pos) { }
        public void OnMouseDown(Point pos) { }

        private void Dibujar()
        {
            if (_canvas == null) return;
            _canvas.Children.Clear();

            // Marco del tablero
            var marco = new Border
            {
                Width = Cols * Cell + 4,
                Height = Rows * Cell + 4,
                Background = CrearBrush("#0A0612"),
                BorderBrush = CrearBrush("#00F0FF"),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(4)
            };
            Canvas.SetLeft(marco, OffsetX - 2);
            Canvas.SetTop(marco, OffsetY - 2);
            _canvas.Children.Add(marco);

            // Rejilla sutil
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    var cellBg = new Rectangle
                    {
                        Width = Cell - 1,
                        Height = Cell - 1,
                        Stroke = CrearBrush("#18112B"),
                        StrokeThickness = 0.5
                    };
                    Canvas.SetLeft(cellBg, OffsetX + c * Cell);
                    Canvas.SetTop(cellBg, OffsetY + r * Cell);
                    _canvas.Children.Add(cellBg);

                    if (_tablero[r, c] != null)
                    {
                        DibujarBloque(OffsetX + c * Cell, OffsetY + r * Cell, _tablero[r, c]!);
                    }
                }
            }

            // Pieza fantasma (guía de caída)
            int ghostY = _py;
            while (EsPosicionValida(_actualShape, _px, ghostY + 1)) ghostY++;
            int h = _actualShape.GetLength(0);
            int w = _actualShape.GetLength(1);

            for (int r = 0; r < h; r++)
            {
                for (int c = 0; c < w; c++)
                {
                    if (_actualShape[r, c] == 0) continue;
                    var ghost = new Rectangle
                    {
                        Width = Cell - 2,
                        Height = Cell - 2,
                        Stroke = CrearBrush(_actualColor),
                        StrokeThickness = 1,
                        Opacity = 0.35
                    };
                    Canvas.SetLeft(ghost, OffsetX + (_px + c) * Cell + 1);
                    Canvas.SetTop(ghost, OffsetY + (ghostY + r) * Cell + 1);
                    _canvas.Children.Add(ghost);
                }
            }

            // Pieza activa
            for (int r = 0; r < h; r++)
            {
                for (int c = 0; c < w; c++)
                {
                    if (_actualShape[r, c] != 0)
                    {
                        DibujarBloque(OffsetX + (_px + c) * Cell, OffsetY + (_py + r) * Cell, _actualColor);
                    }
                }
            }

            // Panel lateral derecho: siguiente pieza y líneas
            var panelInfo = new Border
            {
                Width = 150,
                Background = CrearBrush("#130F24"),
                BorderBrush = CrearBrush("#BD00FF"),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12)
            };
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = "SIGUIENTE", Foreground = CrearBrush("#00F0FF"), FontWeight = FontWeights.Bold, FontSize = 11, Margin = new Thickness(0, 0, 0, 8) });

            var miniCanvas = new Canvas { Width = 84, Height = 52, Margin = new Thickness(0, 0, 0, 12) };
            var next = Piezas[_siguienteIdx];
            for (int r = 0; r < next.Shape.GetLength(0); r++)
            {
                for (int c = 0; c < next.Shape.GetLength(1); c++)
                {
                    if (next.Shape[r, c] == 0) continue;
                    var b = new Rectangle
                    {
                        Width = 16,
                        Height = 16,
                        RadiusX = 2,
                        RadiusY = 2,
                        Fill = CrearBrush(next.Color)
                    };
                    Canvas.SetLeft(b, c * 18 + 6);
                    Canvas.SetTop(b, r * 18 + 6);
                    miniCanvas.Children.Add(b);
                }
            }
            stack.Children.Add(miniCanvas);
            stack.Children.Add(new TextBlock { Text = $"LÍNEAS: {_lineas}", Foreground = CrearBrush("#FFE600"), FontWeight = FontWeights.Bold, FontSize = 12 });
            stack.Children.Add(new TextBlock { Text = $"NIVEL: {1 + _lineas / 2}", Foreground = CrearBrush("#00FF66"), FontWeight = FontWeights.Bold, FontSize = 12, Margin = new Thickness(0, 4, 0, 0) });
            panelInfo.Child = stack;

            Canvas.SetLeft(panelInfo, OffsetX + Cols * Cell + 22);
            Canvas.SetTop(panelInfo, OffsetY + 10);
            _canvas.Children.Add(panelInfo);
        }

        private void DibujarBloque(double x, double y, string colorHex)
        {
            if (_canvas == null) return;
            var rect = new Rectangle
            {
                Width = Cell - 2,
                Height = Cell - 2,
                RadiusX = 3,
                RadiusY = 3,
                Fill = CrearBrush(colorHex),
                Stroke = Brushes.White,
                StrokeThickness = 0.6
            };
            Canvas.SetLeft(rect, x + 1);
            Canvas.SetTop(rect, y + 1);
            _canvas.Children.Add(rect);
        }

        private static SolidColorBrush CrearBrush(string hex) =>
            (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    }
}
