using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media.Imaging;
using Catalogo.Componentes;

namespace CatalogoJuegos
{
    public partial class DetalleJuegoWindow : Window
    {
        private readonly Action _onAnadirAlCarrito;
        private readonly Action? _onJugar;

        public DetalleJuegoWindow(
            CarritoEventArgs juego,
            Action onAnadirAlCarrito,
            Action? onJugar = null)
        {
            InitializeComponent();
            _onAnadirAlCarrito = onAnadirAlCarrito;
            _onJugar = onJugar;

            Title = $"Detalle · {juego.Titulo}";
            TxtTitulo.Text = juego.Titulo;
            TxtPlataforma.Text = juego.Plataforma;
            TxtPrecio.Text = juego.Precio.ToString("C2", new CultureInfo("es-ES"));
            TxtId.Text = $"Referencia BD: #{juego.JuegoId}";

            if (_onJugar == null) BtnJugar.Visibility = Visibility.Collapsed;

            CargarImagen(juego.CaratulaUrl);
        }

        private void CargarImagen(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                TxtFallback.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(url, UriKind.RelativeOrAbsolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DownloadFailed += (_, _) =>
                {
                    ImgCaratula.Source = null;
                    ImgFondoBlur.Source = null;
                    TxtFallback.Visibility = Visibility.Visible;
                };
                bitmap.EndInit();
                ImgCaratula.Source = bitmap;
                ImgFondoBlur.Source = bitmap;
                TxtFallback.Visibility = Visibility.Collapsed;
            }
            catch
            {
                ImgCaratula.Source = null;
                ImgFondoBlur.Source = null;
                TxtFallback.Visibility = Visibility.Visible;
            }
        }

        private void BtnJugar_Click(object sender, RoutedEventArgs e)
        {
            Close();
            _onJugar?.Invoke();
        }

        private void BtnAnadir_Click(object sender, RoutedEventArgs e)
        {
            _onAnadirAlCarrito();
            Close();
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
