using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace PortalVideojuegos
{
    public class DatabaseHelper
    {
        private readonly string connectionString =
            "Server=localhost;Port=3306;Database=catalogo_juegos;Uid=root;Pwd=;SslMode=Disabled;CharSet=utf8mb4;";
        private MySqlConnection conexion;

        public DatabaseHelper()
        {
            conexion = new MySqlConnection(connectionString);
        }

        public MySqlConnection AbrirConexion()
        {
            if (conexion == null || conexion.State == ConnectionState.Broken)
            {
                conexion?.Dispose();
                conexion = new MySqlConnection(connectionString);
            }

            if (conexion.State != ConnectionState.Open)
            {
                conexion.Open();
            }

            return conexion;
        }

        public void CerrarConexion()
        {
            if (conexion != null && conexion.State != ConnectionState.Closed)
            {
                conexion.Close();
            }
        }
    }
}
