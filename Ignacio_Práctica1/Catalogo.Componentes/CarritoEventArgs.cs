using System;

namespace Catalogo.Componentes
{
    public class CarritoEventArgs : EventArgs
    {
        public int JuegoId { get; }
        public string Titulo { get; }
        public string Plataforma { get; }
        public decimal Precio { get; }
        public string CaratulaUrl { get; }

        public CarritoEventArgs(int juegoId, string titulo, string plataforma, decimal precio, string caratulaUrl)
        {
            JuegoId = juegoId;
            Titulo = titulo;
            Plataforma = plataforma;
            Precio = precio;
            CaratulaUrl = caratulaUrl;
        }
    }
}
