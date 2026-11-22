CREATE DATABASE IF NOT EXISTS catalogo_videojuegos
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE catalogo_videojuegos;

CREATE TABLE IF NOT EXISTS usuarios (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre_usuario VARCHAR(50) NOT NULL UNIQUE,
    password VARCHAR(100) NOT NULL
);

INSERT IGNORE INTO usuarios (nombre_usuario, password) VALUES
('admin', '1234'),
('alumno', 'dam2'),
('gamer', 'retro2026'),
('nacho', 'melo'),
('Dam2', '1234');