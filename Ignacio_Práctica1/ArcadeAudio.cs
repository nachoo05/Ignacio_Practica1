using System;
using System.IO;
using System.Media;
using System.Threading.Tasks;

namespace CatalogoJuegos
{
    /// <summary>
    /// Sintetizador ligero de efectos de sonido retro 8-bit (onda cuadrada en PCM WAV en memoria).
    /// </summary>
    public static class ArcadeAudio
    {
        public static bool Habilitado { get; set; } = true;

        private static readonly byte[] WavMoneda = GenerarSecuencia(new[] { (988.0, 70), (1319.0, 140) }, 0.14);
        private static readonly byte[] WavCompra = GenerarSecuencia(new[] { (523.25, 80), (659.25, 80), (783.99, 80), (1046.5, 200) }, 0.16);
        private static readonly byte[] WavInicioJuego = GenerarSecuencia(new[] { (659.25, 70), (783.99, 70), (987.77, 70), (1318.5, 190) }, 0.15);
        private static readonly byte[] WavDisparo = GenerarBarrido(920.0, 280.0, 75, 0.11);
        private static readonly byte[] WavImpacto = GenerarBarrido(260.0, 90.0, 95, 0.15);
        private static readonly byte[] WavError = GenerarSecuencia(new[] { (210.0, 110), (150.0, 160) }, 0.14);
        private static readonly byte[] WavClick = GenerarSecuencia(new[] { (740.0, 35) }, 0.08);

        public static void ReproducirMoneda() => ReproducirAsync(WavMoneda);
        public static void ReproducirCompra() => ReproducirAsync(WavCompra);
        public static void ReproducirInicioJuego() => ReproducirAsync(WavInicioJuego);
        public static void ReproducirDisparo() => ReproducirAsync(WavDisparo);
        public static void ReproducirImpacto() => ReproducirAsync(WavImpacto);
        public static void ReproducirError() => ReproducirAsync(WavError);
        public static void ReproducirClick() => ReproducirAsync(WavClick);

        private static void ReproducirAsync(byte[] wavBytes)
        {
            if (!Habilitado) return;

            Task.Run(() =>
            {
                try
                {
                    using var ms = new MemoryStream(wavBytes, writable: false);
                    using var player = new SoundPlayer(ms);
                    player.PlaySync();
                }
                catch
                {
                    // Ignorar si no hay dispositivo de audio disponible
                }
            });
        }

        private static byte[] GenerarSecuencia((double freq, int ms)[] notas, double volumen)
        {
            const int sampleRate = 22050;
            int totalSamples = 0;
            foreach (var (_, ms) in notas) totalSamples += sampleRate * ms / 1000;

            short[] pcm = new short[totalSamples];
            int offset = 0;

            foreach (var (freq, ms) in notas)
            {
                int count = sampleRate * ms / 1000;
                for (int i = 0; i < count; i++)
                {
                    double t = (double)i / sampleRate;
                    double env = 1.0 - (double)i / count * 0.45;
                    double wave = Math.Sin(2.0 * Math.PI * freq * t) >= 0 ? 1.0 : -1.0;
                    pcm[offset + i] = (short)(wave * volumen * env * short.MaxValue);
                }
                offset += count;
            }

            return EmpaquetarWav(pcm, sampleRate);
        }

        private static byte[] GenerarBarrido(double freqInicio, double freqFin, int ms, double volumen)
        {
            const int sampleRate = 22050;
            int count = sampleRate * ms / 1000;
            short[] pcm = new short[count];
            double fase = 0.0;

            for (int i = 0; i < count; i++)
            {
                double progreso = (double)i / count;
                double freq = freqInicio + (freqFin - freqInicio) * progreso;
                fase += 2.0 * Math.PI * freq / sampleRate;
                double env = 1.0 - progreso * 0.65;
                double wave = Math.Sin(fase) >= 0 ? 1.0 : -1.0;
                pcm[i] = (short)(wave * volumen * env * short.MaxValue);
            }

            return EmpaquetarWav(pcm, sampleRate);
        }

        private static byte[] EmpaquetarWav(short[] pcm, int sampleRate)
        {
            using var ms = new MemoryStream(44 + pcm.Length * 2);
            using var bw = new BinaryWriter(ms);

            int dataBytes = pcm.Length * 2;
            bw.Write(new[] { 'R', 'I', 'F', 'F' });
            bw.Write(36 + dataBytes);
            bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' });
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' });
            bw.Write(dataBytes);

            for (int i = 0; i < pcm.Length; i++)
            {
                bw.Write(pcm[i]);
            }

            return ms.ToArray();
        }
    }
}
