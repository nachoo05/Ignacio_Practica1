using System;
using System.Collections.Generic;
using System.Linq;

namespace CatalogoJuegos.JuegosRetro
{
    public record JuegoWebInfo(
        string Titulo,
        string Emoji,
        string Consola,
        string Categoria,
        string ColorNeon,
        string Url)
    {
        public string EtiquetaCorta => $"{Emoji} {Titulo}";
    }

    /// <summary>
    /// Catálogo masivo de 60 clásicos retro jugables directamente en WebView2 (Internet Archive y Google Doodle).
    /// </summary>
    public static class CatalogoWebJuegos
    {
        public const string TodasLasCategorias = "★ Todos los géneros";

        public static readonly IReadOnlyList<JuegoWebInfo> Juegos = new List<JuegoWebInfo>
        {
            // --- SHOOTERS / ACCIÓN (14) ---
            new("Doom (1993)", "💀", "PC / DOS", "Shooters", "#FF007F", "https://archive.org/embed/msdos_DOOM_1993"),
            new("Doom II: Hell on Earth", "🔥", "PC / DOS", "Shooters", "#FF0055", "https://archive.org/embed/doomII"),
            new("Wolfenstein 3D", "🔫", "PC / DOS", "Shooters", "#FF007F", "https://archive.org/embed/msdos_Wolfenstein_3D_1992"),
            new("Duke Nukem 3D", "😎", "PC / DOS", "Shooters", "#FFE600", "https://archive.org/embed/msdos_Duke_Nukem_3D_-_Atomic_Edition_1996"),
            new("Quake", "⚡", "PC / DOS", "Shooters", "#BD00FF", "https://archive.org/embed/QUAKE_201806"),
            new("Heretic", "🧙", "PC / DOS", "Shooters", "#BD00FF", "https://archive.org/embed/msdos_Heretic_1994"),
            new("Metal Slug", "🪖", "Neo Geo Arcade", "Shooters", "#00FF66", "https://archive.org/embed/arcade_mslug"),
            new("Metal Slug 2", "💥", "Neo Geo Arcade", "Shooters", "#00FF66", "https://archive.org/embed/arcade_mslug2"),
            new("Metal Slug 3", "🚀", "Neo Geo Arcade", "Shooters", "#00FF66", "https://archive.org/embed/arcade_mslug3"),
            new("Metal Slug X", "💣", "Neo Geo Arcade", "Shooters", "#00FF66", "https://archive.org/embed/arcade_mslugx"),
            new("Space Invaders", "👾", "Arcade", "Shooters", "#00F0FF", "https://archive.org/embed/arcade_invaders"),
            new("Galaga '88", "🛸", "Arcade", "Shooters", "#00F0FF", "https://archive.org/embed/arcade_galaga88"),
            new("1942", "✈️", "Arcade", "Shooters", "#00F0FF", "https://archive.org/embed/arcade_1942"),
            new("R-Type", "☄️", "Arcade", "Shooters", "#FF007F", "https://archive.org/embed/arcade_rtype"),

            // --- LUCHA / BEAT 'EM UP (10) ---
            new("Street Fighter II", "🥊", "PC / Arcade", "Lucha", "#FFE600", "https://archive.org/embed/msdos_Street_Fighter_II_The_World_Warrior_1993"),
            new("Mortal Kombat", "🐉", "PC / Arcade", "Lucha", "#FF0055", "https://archive.org/embed/msdos_Mortal_Kombat_1993"),
            new("The King of Fighters '97", "🔥", "Neo Geo Arcade", "Lucha", "#FF007F", "https://archive.org/embed/arcade_kof97"),
            new("The King of Fighters '98", "🏆", "Neo Geo Arcade", "Lucha", "#FFE600", "https://archive.org/embed/arcade_kof98umh"),
            new("Samurai Shodown II", "⚔️", "Neo Geo Arcade", "Lucha", "#BD00FF", "https://archive.org/embed/arcade_samsho2"),
            new("Double Dragon", "🥋", "Neo Geo Arcade", "Lucha", "#FF007F", "https://archive.org/embed/arcade_doubledr"),
            new("Streets of Rage 2", "👊", "Mega Drive", "Lucha", "#00F0FF", "https://archive.org/embed/sg_Streets_of_Rage_2_1992_Sega_US"),
            new("Golden Axe", "🪓", "Mega Drive", "Lucha", "#FFE600", "https://archive.org/embed/sg_Golden_Axe_Rev_1_1989_Sega"),
            new("Altered Beast", "🐺", "Arcade", "Lucha", "#BD00FF", "https://archive.org/embed/arcade_altbeast"),
            new("Shinobi", "🥷", "Arcade", "Lucha", "#00F0FF", "https://archive.org/embed/arcade_shinobi"),

            // --- PLATAFORMAS (12) ---
            new("Super Mario World", "🍄", "Super Nintendo", "Plataformas", "#FF0055", "https://archive.org/embed/super-mario-world-usa_202406"),
            new("Donkey Kong Country", "🦍", "Super Nintendo", "Plataformas", "#FFE600", "https://archive.org/embed/dkc_snes_2"),
            new("Sonic the Hedgehog 2", "🦔", "Mega Drive", "Plataformas", "#00F0FF", "https://archive.org/embed/sonic-the-hedgehog-2-anniversary-edition"),
            new("Prince of Persia", "🗡️", "PC / DOS", "Plataformas", "#FFE600", "https://archive.org/embed/msdos_Prince_of_Persia_1990"),
            new("Prince of Persia 2", "🏜️", "PC / DOS", "Plataformas", "#FFE600", "https://archive.org/embed/msdos_Prince_of_Persia_2_-_The_Shadow__The_Flame_1993"),
            new("Disney's Aladdin", "🧞", "PC / DOS", "Plataformas", "#BD00FF", "https://archive.org/embed/msdos_Disneys_Aladdin_1994"),
            new("The Lion King", "🦁", "PC / DOS", "Plataformas", "#FFE600", "https://archive.org/embed/msdos_Lion_King_The_1994"),
            new("Rayman", "✨", "PC / DOS", "Plataformas", "#00F0FF", "https://archive.org/embed/msdos_Rayman_1995"),
            new("Jazz Jackrabbit", "🐇", "PC / DOS", "Plataformas", "#00FF66", "https://archive.org/embed/msdos_Jazz_Jackrabbit_1994"),
            new("Prehistorik 2", "🦴", "PC / DOS", "Plataformas", "#FF8800", "https://archive.org/embed/msdos_Prehistorik_2_1993"),
            new("Commander Keen 4", "🪖", "PC / DOS", "Plataformas", "#00F0FF", "https://archive.org/embed/Keen4e-sw"),
            new("Ghosts 'N Goblins", "👻", "PC / Arcade", "Plataformas", "#BD00FF", "https://archive.org/embed/msdos_Ghosts_N_Goblins_1987"),

            // --- ARCADE CLÁSICO (14) ---
            new("Pac-Man", "🟡", "Arcade / Doodle", "Arcade", "#FFE600", "https://www.google.com/logos/2010/pacman10-i.html"),
            new("Ms. Pac-Man / Galaga", "🍒", "Arcade", "Arcade", "#FF007F", "https://archive.org/embed/arcade_20pacgal"),
            new("Tetris", "🧱", "Arcade", "Arcade", "#00F0FF", "https://archive.org/embed/arcade_atetris"),
            new("Bubble Bobble", "🫧", "PC / Arcade", "Arcade", "#00FF66", "https://archive.org/embed/msdos_Bubble_Bobble_1988"),
            new("Super Pang", "🎈", "Arcade", "Arcade", "#FF007F", "https://archive.org/embed/arcade_spang"),
            new("Neo Bomberman", "💣", "Neo Geo Arcade", "Arcade", "#FFE600", "https://archive.org/embed/arcade_neobombe"),
            new("Out Run", "🏎️", "Arcade", "Arcade", "#FF0055", "https://archive.org/embed/arcade_outrun"),
            new("Pole Position", "🏁", "Arcade", "Arcade", "#00F0FF", "https://archive.org/embed/arcade_polepos"),
            new("Dig Dug", "⛏️", "Arcade", "Arcade", "#FFE600", "https://archive.org/embed/arcade_digdug"),
            new("Frogger", "🐸", "Arcade", "Arcade", "#00FF66", "https://archive.org/embed/frogger_mame"),
            new("Donkey Kong (1983)", "🛢️", "PC / Arcade", "Arcade", "#FF0055", "https://archive.org/embed/msdos_Donkey_Kong_1983"),
            new("Paperboy", "📰", "Arcade", "Arcade", "#00F0FF", "https://archive.org/embed/arcade_paperboy"),
            new("Tournament Arkanoid", "🏓", "Arcade", "Arcade", "#BD00FF", "https://archive.org/embed/arcade_arkatour"),
            new("Gauntlet", "🛡️", "Arcade", "Arcade", "#FFE600", "https://archive.org/embed/arcade_gauntlet"),

            // --- AVENTURA / ESTRATEGIA (10) ---
            new("The Secret of Monkey Island", "🏴‍☠️", "PC / DOS", "Aventura", "#00FF66", "https://archive.org/embed/msdos_Secret_of_Monkey_Island_The_1990"),
            new("Indiana Jones: Fate of Atlantis", "🤠", "PC / DOS", "Aventura", "#FFE600", "https://archive.org/embed/IndianaJones_Atlantis"),
            new("Full Throttle", "🏍️", "PC / DOS", "Aventura", "#FF007F", "https://archive.org/embed/msdos_Full_Throttle_1995"),
            new("Tomb Raider (1996)", "🏛️", "PC / DOS", "Aventura", "#00F0FF", "https://archive.org/embed/tomb_raider_1996"),
            new("Alone in the Dark", "🕯️", "PC / DOS", "Aventura", "#BD00FF", "https://archive.org/embed/msdos_Alone_in_the_Dark_1992"),
            new("SimCity 2000", "🏙️", "PC / DOS", "Estrategia", "#00F0FF", "https://archive.org/embed/SimCity-2"),
            new("Sid Meier's Civilization", "🌍", "PC / DOS", "Estrategia", "#FFE600", "https://archive.org/embed/CIVILIZATION_201902"),
            new("Dune II", "🏜️", "PC / DOS", "Estrategia", "#FF8800", "https://archive.org/embed/DuneII"),
            new("Lemmings", "🟢", "PC / DOS", "Estrategia", "#00FF66", "https://archive.org/embed/lemmings_original_ms-dos_201705"),
            new("Worms", "🪱", "Mega Drive", "Estrategia", "#FF007F", "https://archive.org/embed/sg_Worms_1995_Team17_EU_en")
        };

        public static IReadOnlyList<string> Categorias { get; } = new[]
        {
            TodasLasCategorias,
            "Shooters",
            "Lucha",
            "Plataformas",
            "Arcade",
            "Aventura",
            "Estrategia"
        };

        public static JuegoWebInfo? BuscarParaTitulo(string? titulo)
        {
            if (string.IsNullOrWhiteSpace(titulo)) return null;
            string t = titulo.Trim().ToLowerInvariant();

            // Coincidencia exacta primero
            var exacto = Juegos.FirstOrDefault(j => string.Equals(j.Titulo, titulo.Trim(), StringComparison.OrdinalIgnoreCase));
            if (exacto != null) return exacto;

            if (t.Contains("doom ii")) return Juegos.First(j => j.Titulo == "Doom II: Hell on Earth");
            if (t.Contains("doom")) return Juegos.First(j => j.Titulo == "Doom (1993)");
            if (t.Contains("wolfenstein")) return Juegos.First(j => j.Titulo == "Wolfenstein 3D");
            if (t.Contains("duke nukem")) return Juegos.First(j => j.Titulo == "Duke Nukem 3D");
            if (t.Contains("quake")) return Juegos.First(j => j.Titulo == "Quake");
            if (t.Contains("metal slug")) return Juegos.First(j => j.Titulo == "Metal Slug");
            if (t.Contains("mortal kombat")) return Juegos.First(j => j.Titulo == "Mortal Kombat");
            if (t.Contains("altered beast")) return Juegos.First(j => j.Titulo == "Altered Beast");
            if (t.Contains("prince of persia")) return Juegos.First(j => j.Titulo == "Prince of Persia");
            if (t.Contains("aladdin")) return Juegos.First(j => j.Titulo == "Disney's Aladdin");
            if (t.Contains("rayman")) return Juegos.First(j => j.Titulo == "Rayman");
            if (t.Contains("bubble bobble")) return Juegos.First(j => j.Titulo == "Bubble Bobble");
            if (t.Contains("out run") || t.Contains("outrun")) return Juegos.First(j => j.Titulo == "Out Run");
            if (t.Contains("space invaders")) return Juegos.First(j => j.Titulo == "Space Invaders");
            if (t.Contains("tomb raider")) return Juegos.First(j => j.Titulo == "Tomb Raider (1996)");
            if (t.Contains("simcity")) return Juegos.First(j => j.Titulo == "SimCity 2000");
            if (t.Contains("lemmings")) return Juegos.First(j => j.Titulo == "Lemmings");
            if (t.Contains("pac-man") || t.Contains("pacman")) return Juegos.First(j => j.Titulo == "Pac-Man");
            if (t.Contains("tetris")) return Juegos.First(j => j.Titulo == "Tetris");
            if (t.Contains("street fighter")) return Juegos.First(j => j.Titulo == "Street Fighter II");
            if (t.Contains("streets of rage")) return Juegos.First(j => j.Titulo == "Streets of Rage 2");
            if (t.Contains("golden axe")) return Juegos.First(j => j.Titulo == "Golden Axe");
            if (t.Contains("monkey island")) return Juegos.First(j => j.Titulo == "The Secret of Monkey Island");
            if (t.Contains("donkey kong country")) return Juegos.First(j => j.Titulo == "Donkey Kong Country");
            if (t.Contains("super mario world")) return Juegos.First(j => j.Titulo == "Super Mario World");
            if (t.Contains("sonic the hedgehog 2")) return Juegos.First(j => j.Titulo == "Sonic the Hedgehog 2");

            return null;
        }

        public static string NormalizarUrl(string entrada)
        {
            string limpia = (entrada ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(limpia)) return "https://www.google.com/logos/2010/pacman10-i.html";
            if (!limpia.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !limpia.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                limpia = "https://" + limpia;
            }
            return limpia;
        }
    }
}
