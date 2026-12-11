using System;

namespace CatalogoJuegos
{
    public class JuegoComprado : Juego
    {
        public DateTime FechaCompra { get; set; } = DateTime.Now;
    }
}
