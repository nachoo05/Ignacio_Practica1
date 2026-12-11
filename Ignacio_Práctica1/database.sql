CREATE DATABASE IF NOT EXISTS catalogo_juegos
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE catalogo_juegos;

-- Tabla de usuarios (Práctica 3 - regresión de login)
CREATE TABLE IF NOT EXISTS Usuarios (
    id INT AUTO_INCREMENT PRIMARY KEY,
    usuario VARCHAR(50) NOT NULL UNIQUE,
    password VARCHAR(100) NOT NULL
);

INSERT IGNORE INTO Usuarios (usuario, password) VALUES
('admin', '1234'),
('alumno', 'dam2'),
('gamer', 'retro2026'),
('nacho', 'melo'),
('Dam2', '1234');

-- Tabla de juegos retro (45 clásicos con carátulas oficiales)
CREATE TABLE IF NOT EXISTS Juegos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    titulo VARCHAR(120) NOT NULL,
    plataforma VARCHAR(50) NOT NULL,
    precio DECIMAL(6,2) NOT NULL,
    caratula_url VARCHAR(300) NOT NULL
);

INSERT INTO Juegos (id, titulo, plataforma, precio, caratula_url) VALUES
(1,  'Super Mario 64',                         'Nintendo 64',    24.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Nintendo_64/master/Named_Boxarts/Super%20Mario%2064%20(USA).png'),
(2,  'The Legend of Zelda: Ocarina of Time',   'Nintendo 64',    29.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Nintendo_64/master/Named_Boxarts/Legend%20of%20Zelda%2C%20The%20-%20Ocarina%20of%20Time%20(USA).png'),
(3,  'GoldenEye 007',                          'Nintendo 64',    21.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Nintendo_64/master/Named_Boxarts/GoldenEye%20007%20(USA).png'),
(4,  'Final Fantasy VII',                      'PlayStation',    19.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation/master/Named_Boxarts/Final%20Fantasy%20VII%20(USA).png'),
(5,  'Metal Gear Solid',                       'PlayStation',    22.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation/master/Named_Boxarts/Metal%20Gear%20Solid%20(USA).png'),
(6,  'Crash Bandicoot',                        'PlayStation',    16.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation/master/Named_Boxarts/Crash%20Bandicoot%20(USA).png'),
(7,  'Silent Hill',                            'PlayStation',    27.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation/master/Named_Boxarts/Silent%20Hill%20(USA).png'),
(8,  'Sonic the Hedgehog',                     'Mega Drive',     14.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sega_-_Mega_Drive_-_Genesis/master/Named_Boxarts/Sonic%20The%20Hedgehog%20(USA%2C%20Europe).png'),
(9,  'Streets of Rage 2',                      'Mega Drive',     15.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Sega_-_Mega_Drive_-_Genesis/master/Named_Boxarts/Streets%20of%20Rage%202%20(USA).png'),
(10, 'Street Fighter II',                      'Super Nintendo', 17.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Super_Nintendo_Entertainment_System/master/Named_Boxarts/Street%20Fighter%20II%20(USA).png'),
(11, 'Chrono Trigger',                         'Super Nintendo', 34.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Super_Nintendo_Entertainment_System/master/Named_Boxarts/Chrono%20Trigger%20(USA).png'),
(12, 'Super Metroid',                          'Super Nintendo', 26.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Super_Nintendo_Entertainment_System/master/Named_Boxarts/Super%20Metroid%20(Japan%2C%20USA)%20(En%2CJa).png'),
(13, 'Pokémon Rojo',                           'Game Boy',       19.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Game_Boy/master/Named_Boxarts/Pokemon%20-%20Red%20Version%20(USA%2C%20Europe)%20(SGB%20Enhanced).png'),
(14, 'Grand Theft Auto: San Andreas',          'PlayStation 2',  18.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation_2/master/Named_Boxarts/Grand%20Theft%20Auto%20-%20San%20Andreas%20(USA)%20(v1.03).png'),
(15, 'Doom (1993)',                            'PC',              9.99, 'https://raw.githubusercontent.com/libretro-thumbnails/DOS/master/Named_Boxarts/DOOM%20(1993).png'),
(16, 'Resident Evil 2',                        'PlayStation',    24.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation/master/Named_Boxarts/Resident%20Evil%202%20(USA).png'),
(17, 'Castlevania: Symphony of the Night',     'PlayStation',    29.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation/master/Named_Boxarts/Castlevania%20-%20Symphony%20of%20the%20Night%20(USA).png'),
(18, 'Mario Kart 64',                          'Nintendo 64',    26.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Nintendo_64/master/Named_Boxarts/Mario%20Kart%2064%20(USA).png'),
(19, 'Super Mario World',                      'Super Nintendo', 22.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Super_Nintendo_Entertainment_System/master/Named_Boxarts/Super%20Mario%20World%20(USA).png'),
(20, 'Donkey Kong Country',                    'Super Nintendo', 21.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Super_Nintendo_Entertainment_System/master/Named_Boxarts/Donkey%20Kong%20Country%20(USA).png'),
(21, 'The Legend of Zelda: A Link to the Past','Super Nintendo', 27.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Super_Nintendo_Entertainment_System/master/Named_Boxarts/Legend%20of%20Zelda%2C%20The%20-%20A%20Link%20to%20the%20Past%20(USA).png'),
(22, 'Sonic the Hedgehog 2',                   'Mega Drive',     16.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Sega_-_Mega_Drive_-_Genesis/master/Named_Boxarts/Sonic%20The%20Hedgehog%202%20(World).png'),
(23, 'Golden Axe',                             'Mega Drive',     13.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sega_-_Mega_Drive_-_Genesis/master/Named_Boxarts/Golden%20Axe%20(World).png'),
(24, 'Tetris',                                 'Game Boy',       12.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Game_Boy/master/Named_Boxarts/Tetris%20(World)%20(Rev%201).png'),
(25, 'The Legend of Zelda: Link''s Awakening', 'Game Boy',       21.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Game_Boy/master/Named_Boxarts/Legend%20of%20Zelda%2C%20The%20-%20Link%27s%20Awakening%20(USA%2C%20Europe).png'),
(26, 'Shadow of the Colossus',                 'PlayStation 2',  28.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation_2/master/Named_Boxarts/Shadow%20of%20the%20Colossus%20(USA).png'),
(27, 'God of War',                             'PlayStation 2',  23.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation_2/master/Named_Boxarts/God%20of%20War%20(USA).png'),
(28, 'Super Mario Bros. 3',                    'NES',            18.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Nintendo_Entertainment_System/master/Named_Boxarts/Super%20Mario%20Bros.%203%20(USA).png'),
(29, 'Pac-Man',                                'NES',            11.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Nintendo_Entertainment_System/master/Named_Boxarts/Pac-Man%20(USA)%20(Namco).png'),
(30, 'The Secret of Monkey Island',            'PC',             14.99, 'https://raw.githubusercontent.com/libretro-thumbnails/DOS/master/Named_Boxarts/Secret%20of%20Monkey%20Island%2C%20The%20(1990).png'),
(31, 'Metal Slug',                             'Neo Geo',        16.99, 'https://raw.githubusercontent.com/libretro-thumbnails/SNK_-_Neo_Geo/master/Named_Boxarts/Metal%20Slug%20-%20Super%20Vehicle-001.png'),
(32, 'Mortal Kombat',                          'PC',             15.99, 'https://raw.githubusercontent.com/libretro-thumbnails/DOS/master/Named_Boxarts/Mortal%20Kombat.png'),
(33, 'Altered Beast',                          'Mega Drive',     13.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sega_-_Mega_Drive_-_Genesis/master/Named_Boxarts/Altered%20Beast%20(USA%2C%20Europe).png'),
(34, 'Wolfenstein 3D',                         'PC',             11.99, 'https://raw.githubusercontent.com/libretro-thumbnails/DOS/master/Named_Boxarts/Wolfenstein%203D%20(1992).png'),
(35, 'Duke Nukem 3D',                          'PC',             13.99, 'https://raw.githubusercontent.com/libretro-thumbnails/DOS/master/Named_Boxarts/Duke%20Nukem%203D%20(1996).png'),
(36, 'Quake',                                  'PC',             14.99, 'https://raw.githubusercontent.com/libretro-thumbnails/DOS/master/Named_Boxarts/Quake.png'),
(37, 'Prince of Persia',                       'PC',             12.99, 'https://raw.githubusercontent.com/libretro-thumbnails/DOS/master/Named_Boxarts/Prince%20of%20Persia%20(1990).png'),
(38, 'Disney''s Aladdin',                      'Mega Drive',     16.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Sega_-_Mega_Drive_-_Genesis/master/Named_Boxarts/Aladdin%20(USA).png'),
(39, 'Rayman',                                 'PlayStation',    17.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation/master/Named_Boxarts/Rayman%20(USA).png'),
(40, 'Bubble Bobble',                          'NES',            13.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Nintendo_Entertainment_System/master/Named_Boxarts/Bubble%20Bobble%20(USA).png'),
(41, 'Out Run',                                'Mega Drive',     14.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Sega_-_Mega_Drive_-_Genesis/master/Named_Boxarts/OutRun%20(USA%2C%20Europe).png'),
(42, 'Space Invaders',                         'Super Nintendo', 10.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Super_Nintendo_Entertainment_System/master/Named_Boxarts/Space%20Invaders%20(USA).png'),
(43, 'Tomb Raider (1996)',                     'PlayStation',    19.99, 'https://raw.githubusercontent.com/libretro-thumbnails/Sony_-_PlayStation/master/Named_Boxarts/Tomb%20Raider%20(USA).png'),
(44, 'SimCity 2000',                           'PC',             13.99, 'https://raw.githubusercontent.com/libretro-thumbnails/DOS/master/Named_Boxarts/SimCity%202000.png'),
(45, 'Lemmings',                               'Super Nintendo', 12.50, 'https://raw.githubusercontent.com/libretro-thumbnails/Nintendo_-_Super_Nintendo_Entertainment_System/master/Named_Boxarts/Lemmings%20(USA).png')
ON DUPLICATE KEY UPDATE
    titulo = VALUES(titulo),
    plataforma = VALUES(plataforma),
    precio = VALUES(precio),
    caratula_url = VALUES(caratula_url);

-- Tabla de biblioteca personal (juegos comprados por usuario)
CREATE TABLE IF NOT EXISTS MisJuegos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    usuario VARCHAR(50) NOT NULL,
    juego_id INT NOT NULL,
    fecha_compra DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY uq_usuario_juego (usuario, juego_id),
    CONSTRAINT fk_misjuegos_juego FOREIGN KEY (juego_id) REFERENCES Juegos(id) ON DELETE CASCADE
);

-- Tabla de favoritos por usuario
CREATE TABLE IF NOT EXISTS Favoritos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    usuario VARCHAR(50) NOT NULL,
    juego_id INT NOT NULL,
    fecha_alta DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY uq_fav_usuario_juego (usuario, juego_id),
    CONSTRAINT fk_fav_juego FOREIGN KEY (juego_id) REFERENCES Juegos(id) ON DELETE CASCADE
);

-- Tabla de Hall of Fame (récords reales en Cabina CRT)
CREATE TABLE IF NOT EXISTS Puntuaciones (
    id INT AUTO_INCREMENT PRIMARY KEY,
    usuario VARCHAR(50) NOT NULL,
    juego_titulo VARCHAR(120) NOT NULL,
    puntos INT NOT NULL,
    fecha DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

INSERT INTO Puntuaciones (usuario, juego_titulo, puntos)
SELECT * FROM (
    SELECT 'RETRO_KING' AS u, 'Super Mario 64' AS j, 1250 AS p
    UNION ALL SELECT 'PIXEL_WIZARD', 'Tetris', 900
    UNION ALL SELECT 'SONIC_91', 'Sonic the Hedgehog', 650
    UNION ALL SELECT 'ARCADE_BOT', 'Pac-Man', 400
) AS semilla
WHERE NOT EXISTS (SELECT 1 FROM Puntuaciones LIMIT 1);
