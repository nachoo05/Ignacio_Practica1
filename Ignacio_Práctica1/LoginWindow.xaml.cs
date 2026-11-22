using MySql.Data.MySqlClient;
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PortalVideojuegos
{
    public partial class LoginWindow : Window
    {
        private DatabaseHelper dbHelper = new DatabaseHelper();
        private int intentosFallidos = 0;
        private DispatcherTimer timer;
        private int segundos = 5;

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string user = TxtUsuario.Text.Trim();
            string pass = TxtPassword.Password;

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FFCC00");
                TxtMensaje.Text = "Introduzca datos";
                return;
            }

            try
            {
                MySqlConnection conn = dbHelper.AbrirConexion();

                string queryUsuario = "SELECT password FROM Usuarios WHERE LOWER(nombre_usuario) = LOWER(@user)";
                MySqlCommand cmd = new MySqlCommand(queryUsuario, conn);
                cmd.Parameters.AddWithValue("@user", user);

                object resultado = cmd.ExecuteScalar();

                if (resultado == null)
                {
                    TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FF0055");
                    TxtMensaje.Text = "El usuario introducido no existe";
                    return;
                }

                string passwordEnBBDD = resultado.ToString();

                if (passwordEnBBDD != pass)
                {
                    intentosFallidos++;
                    TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FF0055");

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

                intentosFallidos = 0;
                TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#00FF66");
                TxtMensaje.Text = "Inicio de sesión exitoso. Redirigiendo...";

                MainWindow principal = new MainWindow(user);
                principal.Show();
                this.Close();
            }
            catch (MySqlException)
            {
                TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FF0055");
                TxtMensaje.Text = "Error de conexión: No se pudo conectar con el servidor MySQL.";
            }
            catch (Exception ex)
            {
                TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FF0055");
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
                TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FFCC00");
                TxtMensaje.Text = "Introduzca datos para registrar el nuevo usuario";
                return;
            }

            try
            {
                MySqlConnection conn = dbHelper.AbrirConexion();

                string queryCheck = "SELECT COUNT(*) FROM Usuarios WHERE LOWER(nombre_usuario) = LOWER(@user)";
                MySqlCommand cmdCheck = new MySqlCommand(queryCheck, conn);
                cmdCheck.Parameters.AddWithValue("@user", user);

                int existe = Convert.ToInt32(cmdCheck.ExecuteScalar());
                if (existe > 0)
                {
                    TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FF0055");
                    TxtMensaje.Text = "El usuario ya existe en la base de datos";
                    return;
                }

                string queryInsert = "INSERT INTO Usuarios (nombre_usuario, password) VALUES (@user, @pass)";
                MySqlCommand cmdInsert = new MySqlCommand(queryInsert, conn);
                cmdInsert.Parameters.AddWithValue("@user", user);
                cmdInsert.Parameters.AddWithValue("@pass", pass);

                cmdInsert.ExecuteNonQuery();

                TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#00FF66");
                TxtMensaje.Text = $"Usuario '{user}' registrado correctamente.";
                TxtPassword.Password = "";
            }
            catch (MySqlException ex)
            {
                TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FF0055");
                if (ex.Number == 1062)
                {
                    TxtMensaje.Text = "El usuario ya existe en la base de datos";
                }
                else
                {
                    TxtMensaje.Text = "Error de conexión: No se pudo conectar con la base de datos MySQL.";
                }
            }
            catch (Exception ex)
            {
                TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FF0055");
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

                    TxtMensaje.Foreground = (Brush)new BrushConverter().ConvertFromString("#FFCC00");
                    TxtMensaje.Text = "Acceso desbloqueado. Vuelva a intentarlo.";
                }
            };
            timer.Start();
        }

        private void BtnSalir_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}