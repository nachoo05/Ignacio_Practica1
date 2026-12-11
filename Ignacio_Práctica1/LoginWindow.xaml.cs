using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PortalVideojuegos
{
    public partial class LoginWindow : Window
    {
        private readonly DatabaseHelper dbHelper = new DatabaseHelper();
        private int intentosFallidos = 0;
        private DispatcherTimer? timer;
        private int segundos = 5;

        private static Brush CrearBrush(string hex) =>
            (Brush)new BrushConverter().ConvertFromString(hex)!;

        private static string ObtenerColumnaUsuario(MySqlConnection conn)
        {
            using var cmd = new MySqlCommand("SHOW COLUMNS FROM Usuarios LIKE 'usuario'", conn);
            return cmd.ExecuteScalar() != null ? "usuario" : "nombre_usuario";
        }

        private static string FormatearErrorMySql(MySqlException ex)<
        {
            string detalle = ex.InnerException != null
                ? $"{ex.Message} ({ex.InnerException.Message})"
                : ex.Message;
            return $"Error MySQL ({ex.Number}): {detalle}";
        }

        public LoginWindow()
        {
            InitializeComponent();
            Loaded += (_, _) => TxtUsuario.Focus();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string user = TxtUsuario.Text.Trim();
            string pass = TxtPassword.Password;

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                TxtMensaje.Foreground = CrearBrush("#FFCC00");
                TxtMensaje.Text = "Introduzca datos";
                return;
            }

            try
            {
                MySqlConnection conn = dbHelper.AbrirConexion();

                string colUsuario = ObtenerColumnaUsuario(conn);
                string queryUsuario = $"SELECT password FROM Usuarios WHERE LOWER({colUsuario}) = LOWER(@user)";
                using var cmd = new MySqlCommand(queryUsuario, conn);
                cmd.Parameters.AddWithValue("@user", user);

                object? resultado = cmd.ExecuteScalar();

                if (resultado == null)
                {
                    TxtMensaje.Foreground = CrearBrush("#FF0055");
                    TxtMensaje.Text = "El usuario introducido no existe";
                    return;
                }

                string passwordEnBBDD = resultado.ToString() ?? string.Empty;

                if (passwordEnBBDD != pass)
                {
                    intentosFallidos++;
                    TxtMensaje.Foreground = CrearBrush("#FF0055");

                    if (intentosFallidos >= 3)
                    {
                        BloquearTemporalmente();
                    }
                    else
                    {
                        TxtMensaje.Text = $"La contraseña introducida no es correcta (Intento {intentosFallidos}/3)";
                    }
                    return;
                }

                dbHelper.CerrarConexion();

                intentosFallidos = 0;
                TxtMensaje.Foreground = CrearBrush("#00FF66");
                TxtMensaje.Text = "Inicio de sesión exitoso. Redirigiendo...";

                var home = new CatalogoJuegos.HomeWindow(user);
                Application.Current.MainWindow = home;
                home.Show();
                this.Close();
            }
            catch (MySqlException ex)
            {
                TxtMensaje.Foreground = CrearBrush("#FF0055");
                TxtMensaje.Text = FormatearErrorMySql(ex);
            }
            catch (Exception ex)
            {
                TxtMensaje.Foreground = CrearBrush("#FF0055");
                TxtMensaje.Text = "Error inesperado: " + ex.Message;
            }
            finally
            {
                dbHelper.CerrarConexion();
            }
        }

        private void BtnNuevoUsuario_Click(object sender, RoutedEventArgs e)
        {
            string user = TxtUsuario.Text.Trim();
            string pass = TxtPassword.Password;

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                TxtMensaje.Foreground = CrearBrush("#FFCC00");
                TxtMensaje.Text = "Introduzca datos para registrar el nuevo usuario";
                return;
            }

            try
            {
                MySqlConnection conn = dbHelper.AbrirConexion();

                string colUsuario = ObtenerColumnaUsuario(conn);
                string queryCheck = $"SELECT COUNT(*) FROM Usuarios WHERE LOWER({colUsuario}) = LOWER(@user)";
                using var cmdCheck = new MySqlCommand(queryCheck, conn);
                cmdCheck.Parameters.AddWithValue("@user", user);

                int existe = Convert.ToInt32(cmdCheck.ExecuteScalar());
                if (existe > 0)
                {
                    TxtMensaje.Foreground = CrearBrush("#FF0055");
                    TxtMensaje.Text = "El usuario ya existe en la base de datos";
                    return;
                }

                string queryInsert = $"INSERT INTO Usuarios ({colUsuario}, password) VALUES (@user, @pass)";
                using var cmdInsert = new MySqlCommand(queryInsert, conn);
                cmdInsert.Parameters.AddWithValue("@user", user);
                cmdInsert.Parameters.AddWithValue("@pass", pass);

                cmdInsert.ExecuteNonQuery();

                TxtMensaje.Foreground = CrearBrush("#00FF66");
                TxtMensaje.Text = $"Usuario '{user}' registrado correctamente.";
                TxtPassword.Password = "";
            }
            catch (MySqlException ex)
            {
                TxtMensaje.Foreground = CrearBrush("#FF0055");
                if (ex.Number == 1062)
                {
                    TxtMensaje.Text = "El usuario ya existe en la base de datos";
                }
                else
                {
                    TxtMensaje.Text = FormatearErrorMySql(ex);
                }
            }
            catch (Exception ex)
            {
                TxtMensaje.Foreground = CrearBrush("#FF0055");
                TxtMensaje.Text = "Error al registrar usuario: " + ex.Message;
            }
            finally
            {
                dbHelper.CerrarConexion();
            }
        }

        private void BloquearTemporalmente()
        {
            segundos = 5;
            TxtUsuario.IsEnabled = false;
            TxtPassword.IsEnabled = false;
            BtnLogin.IsEnabled = false;
            BtnNuevoUsuario.IsEnabled = false;

            TxtMensaje.Text = $"Bloqueado por seguridad. Espere {segundos} segundos...";

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += (s, args) =>
            {
                segundos--;
                if (segundos > 0)
                {
                    TxtMensaje.Text = $"Bloqueado por seguridad. Espere {segundos} segundos...";
                }
                else
                {
                    timer.Stop();
                    TxtUsuario.IsEnabled = true;
                    TxtPassword.IsEnabled = true;
                    BtnLogin.IsEnabled = true;
                    BtnNuevoUsuario.IsEnabled = true;
                    TxtPassword.Password = "";
                    intentosFallidos = 0;

                    TxtMensaje.Foreground = CrearBrush("#FFCC00");
                    TxtMensaje.Text = "Acceso desbloqueado. Vuelva a intentarlo.";
                }
            };
            timer.Start();
        }

        private void BtnMinimizar_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void BtnSalir_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
