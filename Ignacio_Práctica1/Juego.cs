namespace CatalogoJuegos
{
    public class Juego
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Plataforma { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public string CaratulaUrl { get; set; } = string.Empty;
    }
}