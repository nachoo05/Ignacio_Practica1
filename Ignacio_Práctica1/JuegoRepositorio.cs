using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace CatalogoJuegos
{
    public record RegistroPuntuacion(string Jugador, string JuegoTitulo, int Puntos, DateTime Fecha);

    public class JuegoRepositorio
    {
        // Ajusta Pwd= si tu usuario root tiene contraseña
        private const string CadenaConexion =
            "Server=localhost;Port=3306;Database=catalogo_juegos;Uid=root;Pwd=;SslMode=Disabled;CharSet=utf8mb4;";

        public List<Juego> ObtenerTodos()
        {
            var lista = new List<Juego>();

            using var conn = new MySqlConnection(CadenaConexion);
            conn.Open();

            const string sql = "SELECT id, titulo, plataforma, precio, caratula_url FROM Juegos ORDER BY id;";
            using var cmd = new MySqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            int idxCaratula = reader.GetOrdinal("caratula_url");

            while (reader.Read())
            {
                lista.Add(new Juego
                {
                    Id = reader.GetInt32("id"),
                    Titulo = reader.GetString("titulo"),
                    Plataforma = reader.GetString("plataforma"),
                    Precio = reader.GetDecimal("precio"),
                    CaratulaUrl = reader.IsDBNull(idxCaratula) ? string.Empty : reader.GetString(idxCaratula)
                });
            }

            return lista;
        }

        private static void AsegurarTablasUsuario(MySqlConnection conn)
        {
            const string ddl = @"
                CREATE TABLE IF NOT EXISTS MisJuegos (
                    id INT AUTO_INCREMENT PRIMARY KEY,
                    usuario VARCHAR(50) NOT NULL,
                    juego_id INT NOT NULL,
                    fecha_compra DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    UNIQUE KEY uq_usuario_juego (usuario, juego_id),
                    CONSTRAINT fk_misjuegos_juego FOREIGN KEY (juego_id) REFERENCES Juegos(id) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS Favoritos (
                    id INT AUTO_INCREMENT PRIMARY KEY,
                    usuario VARCHAR(50) NOT NULL,
                    juego_id INT NOT NULL,
                    fecha_alta DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    UNIQUE KEY uq_fav_usuario_juego (usuario, juego_id),
                    CONSTRAINT fk_fav_juego FOREIGN KEY (juego_id) REFERENCES Juegos(id) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS Puntuaciones (
                    id INT AUTO_INCREMENT PRIMARY KEY,
                    usuario VARCHAR(50) NOT NULL,
                    juego_titulo VARCHAR(120) NOT NULL,
                    puntos INT NOT NULL,
                    fecha DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                );";
            using var cmd = new MySqlCommand(ddl, conn);
            cmd.ExecuteNonQuery();
        }

        public List<JuegoComprado> ObtenerMisJuegos(string usuario)
        {
            var lista = new List<JuegoComprado>();
            if (string.IsNullOrWhiteSpace(usuario)) return lista;

            using var conn = new MySqlConnection(CadenaConexion);
            conn.Open();
            AsegurarTablasUsuario(conn);

            const string sql = @"
                SELECT j.id, j.titulo, j.plataforma, j.precio, j.caratula_url, m.fecha_compra
                FROM MisJuegos m
                INNER JOIN Juegos j ON j.id = m.juego_id
                WHERE LOWER(m.usuario) = LOWER(@usuario)
                ORDER BY m.fecha_compra DESC, m.id DESC;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@usuario", usuario.Trim());
            using var reader = cmd.ExecuteReader();

            int idxCaratula = reader.GetOrdinal("caratula_url");

            while (reader.Read())
            {
                lista.Add(new JuegoComprado
                {
                    Id = reader.GetInt32("id"),
                    Titulo = reader.GetString("titulo"),
                    Plataforma = reader.GetString("plataforma"),
                    Precio = reader.GetDecimal("precio"),
                    CaratulaUrl = reader.IsDBNull(idxCaratula) ? string.Empty : reader.GetString(idxCaratula),
                    FechaCompra = reader.GetDateTime("fecha_compra")
                });
            }

            return lista;
        }

        public int RegistrarCompra(string usuario, IEnumerable<Juego> juegos)
        {
            if (string.IsNullOrWhiteSpace(usuario)) return 0;

            using var conn = new MySqlConnection(CadenaConexion);
            conn.Open();
            AsegurarTablasUsuario(conn);

            int nuevos = 0;
            const string sql = @"
                INSERT IGNORE INTO MisJuegos (usuario, juego_id, fecha_compra)
                VALUES (@usuario, @juegoId, NOW());";

            foreach (var juego in juegos)
            {
                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@usuario", usuario.Trim());
                cmd.Parameters.AddWithValue("@juegoId", juego.Id);
                nuevos += cmd.ExecuteNonQuery();
            }

            return nuevos;
        }

        // --- FAVORITOS ---
        public HashSet<int> ObtenerFavoritos(string usuario)
        {
            var ids = new HashSet<int>();
            if (string.IsNullOrWhiteSpace(usuario)) return ids;

            using var conn = new MySqlConnection(CadenaConexion);
            conn.Open();
            AsegurarTablasUsuario(conn);

            const string sql = "SELECT juego_id FROM Favoritos WHERE LOWER(usuario) = LOWER(@usuario);";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@usuario", usuario.Trim());
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                ids.Add(reader.GetInt32("juego_id"));
            }

            return ids;
        }

        public void EstablecerFavorito(string usuario, int juegoId, bool esFavorito)
        {
            if (string.IsNullOrWhiteSpace(usuario)) return;

            using var conn = new MySqlConnection(CadenaConexion);
            conn.Open();
            AsegurarTablasUsuario(conn);

            string sql = esFavorito
                ? "INSERT IGNORE INTO Favoritos (usuario, juego_id) VALUES (@usuario, @juegoId);"
                : "DELETE FROM Favoritos WHERE LOWER(usuario) = LOWER(@usuario) AND juego_id = @juegoId;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@usuario", usuario.Trim());
            cmd.Parameters.AddWithValue("@juegoId", juegoId);
            cmd.ExecuteNonQuery();
        }

        // --- HALL OF FAME / PUNTUACIONES ---
        public void GuardarPuntuacion(string usuario, string juegoTitulo, int puntos)
        {
            if (string.IsNullOrWhiteSpace(usuario) || puntos <= 0) return;

            using var conn = new MySqlConnection(CadenaConexion);
            conn.Open();
            AsegurarTablasUsuario(conn);

            const string sql = "INSERT INTO Puntuaciones (usuario, juego_titulo, puntos, fecha) VALUES (@u, @j, @p, NOW());";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@u", usuario.Trim());
            cmd.Parameters.AddWithValue("@j", juegoTitulo);
            cmd.Parameters.AddWithValue("@p", puntos);
            cmd.ExecuteNonQuery();
        }

        public int ObtenerMejorPuntuacionUsuario(string usuario)
        {
            if (string.IsNullOrWhiteSpace(usuario)) return 0;

            using var conn = new MySqlConnection(CadenaConexion);
            conn.Open();
            AsegurarTablasUsuario(conn);

            const string sql = "SELECT COALESCE(MAX(puntos), 0) FROM Puntuaciones WHERE LOWER(usuario) = LOWER(@u);";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@u", usuario.Trim());
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public List<RegistroPuntuacion> ObtenerTopPuntuaciones(int limite = 10)
        {
            var lista = new List<RegistroPuntuacion>();

            using var conn = new MySqlConnection(CadenaConexion);
            conn.Open();
            AsegurarTablasUsuario(conn);

            const string sql = @"
                SELECT usuario, juego_titulo, puntos, fecha
                FROM Puntuaciones
                ORDER BY puntos DESC, fecha DESC
                LIMIT @lim;";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@lim", limite);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                lista.Add(new RegistroPuntuacion(
                    reader.GetString("usuario"),
                    reader.GetString("juego_titulo"),
                    reader.GetInt32("puntos"),
                    reader.GetDateTime("fecha")));
            }

            return lista;
        }
    }
}
