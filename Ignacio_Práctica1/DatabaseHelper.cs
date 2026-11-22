using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace PortalVideojuegos
{
    public class DatabaseHelper
    {
        private readonly string connectionString = "Server=localhost;Port=3306;Database=catalogo_videojuegos;Uid=root;Pwd=;";
        private MySqlConnection conexion;

        public DatabaseHelper()
        {
            conexion = new MySqlConnection(connectionString);
        }

        public MySqlConnection AbrirConexion()
        {
            if (conexion.State == ConnectionState.Closed)
            {
                conexion.Open();
            }
            return conexion;
        }

        public void CerrarConexion()
        {
            if (conexion != null && conexion.State == ConnectionState.Open)
            {
                conexion.Close();
            }
        }
    }
}