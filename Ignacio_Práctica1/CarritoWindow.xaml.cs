using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CatalogoJuegos
{
    public partial class CarritoWindow : Window
    {
        private readonly ObservableCollection<Juego> _carrito;
        private readonly string _usuarioActivo;
        private readonly Action _onCambio;
        private readonly Action<IReadOnlyList<Juego>, string>? _onCompraConfirmada;

        public CarritoWindow(ObservableCollection<Juego> carrito, Action onCambio)
            : this(carrito, "Invitado", onCambio, null)
        {
        }

        public CarritoWindow(
            ObservableCollection<Juego> carrito,
            string usuarioActivo,
            Action onCambio,
            Action<IReadOnlyList<Juego>, string>? onCompraConfirmada)
        {
            InitializeComponent();
            _carrito = carrito;
            _usuarioActivo = usuarioActivo;
            _onCambio = onCambio;
            _onCompraConfirmada = onCompraConfirmada;
            ListaCarrito.ItemsSource = _carrito;
            _carrito.CollectionChanged += Carrito_CollectionChanged;
            ActualizarTotal();
        }

        private void Carrito_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            ActualizarTotal();
        }

        private void ActualizarTotal()
        {
            int cantidad = _carrito.Count;
            decimal total = _carrito.Sum(j => j.Precio);
            string textoTotal = total.ToString("C2", new CultureInfo("es-ES"));

            TxtTotalCarrito.Text = $"Total: {textoTotal}";
            TxtSubtituloCarrito.Text = cantidad == 1
                ? "1 artículo seleccionado"
                : $"{cantidad} artículos seleccionados";

            bool vacio = cantidad == 0;
            PanelCarritoVacio.Visibility = vacio ? Visibility.Visible : Visibility.Collapsed;
            ListaCarrito.Visibility = vacio ? Visibility.Collapsed : Visibility.Visible;
            BtnVaciar.IsEnabled = !vacio;
            BtnComprar.IsEnabled = !vacio;

            _onCambio();
        }

        private void BtnQuitar_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Juego juego)
            {
                _carrito.Remove(juego);
            }
        }

        private void BtnVaciar_Click(object sender, RoutedEventArgs e)
        {
            _carrito.Clear();
        }

        private void BtnComprar_Click(object sender, RoutedEventArgs e)
        {
            if (_carrito.Count == 0) return;

            var juegosAComprar = _carrito.ToList();
            var pasarela = new CompraWindow(juegosAComprar, _usuarioActivo)
            {
                Owner = this
            };

            if (pasarela.ShowDialog() == true)
            {
                _carrito.Clear();
                _onCompraConfirmada?.Invoke(juegosAComprar, pasarela.MetodoPagoSeleccionado);
                Close();
            }
        }

        private void BtnCerrar_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _carrito.CollectionChanged -= Carrito_CollectionChanged;
            base.OnClosed(e);
        }
    }
}
