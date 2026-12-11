using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CatalogoJuegos
{
    public partial class CompraWindow : Window
    {
        public string MetodoPagoSeleccionado { get; private set; } = "Tarjeta Arcade Virtual";

        public CompraWindow(IReadOnlyList<Juego> juegos, string usuario)
        {
            InitializeComponent();

            int cantidad = juegos.Count;
            decimal total = juegos.Sum(j => j.Precio);

            TxtResumenArticulos.Text = cantidad == 1
                ? "1 videojuego en el pedido"
                : $"{cantidad} videojuegos en el pedido";
            TxtListaTitulos.Text = string.Join(" · ", juegos.Select(j => j.Titulo));
            TxtImporteTotal.Text = total.ToString("C2", new CultureInfo("es-ES"));
            TxtTitular.Text = string.IsNullOrWhiteSpace(usuario) ? "Player_1" : usuario.Trim();
        }

        private void BtnConfirmar_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtTitular.Text) || string.IsNullOrWhiteSpace(TxtReferencia.Text))
            {
                TxtErrorCompra.Text = "Completa el titular y la referencia simulada para confirmar.";
                return;
            }

            if (CmbMetodoPago.SelectedItem is ComboBoxItem item && item.Content != null)
            {
                MetodoPagoSeleccionado = item.Content.ToString() ?? MetodoPagoSeleccionado;
            }

            DialogResult = true;
            Close();
        }

        private void BtnCancelar_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
