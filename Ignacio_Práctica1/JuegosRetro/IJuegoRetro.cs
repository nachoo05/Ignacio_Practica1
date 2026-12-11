using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CatalogoJuegos.JuegosRetro
{
    public interface IJuegoRetro
    {
        string NombreModo { get; }
        string ControlesTexto { get; }

        void Iniciar(Canvas canvas, Action<int> onScoreCambio, Action<int> onVidasCambio, Action onGameOver);
        void Tick();
        void OnKeyDown(Key key);
        void OnKeyUp(Key key);
        void OnMouseMove(Point pos);
        void OnMouseDown(Point pos);
    }
}
