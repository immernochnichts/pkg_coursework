using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Laboratory3D
{
    /// <summary>
    /// Звуковые эффекты стендов лаборатории. Записи ударов (бильярдные шары, стена, полая металлическая бочка)
    /// встроены в программу как ресурсы в формате WAV. Перед проигрыванием запись немного изменяется в зависимости
    /// от силы удара: удар слабее - звук тише и глуше (срезаются высокие частоты), массы шаров и степень смятия бочки
    /// слегка меняют высоту тона, а небольшой случайный разброс высоты не дает звукам повторяться один в один.
    /// Готовый звук проигрывается прямо из памяти функцией PlaySound. Одновременно звучит один звук:
    /// в первые мгновения громкий звук не прерывается более тихим.
    /// </summary>
    public static class SoundEngine
    {
        private const int SampleRate = 44100;

        private const uint SND_ASYNC = 0x0001;
        private const uint SND_NODEFAULT = 0x0002;
        private const uint SND_MEMORY = 0x0004;

        [DllImport("winmm.dll")]
        private static extern bool PlaySound(IntPtr pszSound, IntPtr hmod, uint fdwSound);

        private static readonly Random rnd = new Random();

        // исходные записи (загружаются при первом использовании)
        private static bool loaded = false;
        private static float[] clackSample = null;
        private static float[] wallSample = null;
        private static float[] barrelSample = null;

        // буфер проигрываемого звука в неуправляемой памяти (должен существовать, пока звук звучит)
        private static IntPtr buffer = IntPtr.Zero;
        private static int protectedUntil = 0;
        private static float currentLoudness = 0f;

        /// <summary>Звуки включены.</summary>
        public static bool Enabled = true;

        /// <summary>Временное отключение (например, для стенда, который сейчас не на экране).</summary>
        public static bool Muted = false;

        // ---------------------------------------------------------
        // СОБЫТИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Удар стального шара о крышку полой металлической бочки.
        /// speed - скорость удара, t - степень деформации бочки (смятая бочка звучит немного ниже).
        /// </summary>
        public static void BarrelImpact(float speed, float t)
        {
            if (!CanPlay())
                return;

            float loud = Loudness(speed, 8.5f);
            float pitch = (1f - 0.12f * t) * Jitter(0.02f);
            PlayVaried(barrelSample, pitch, loud, 0.85f);
        }

        /// <summary>Падение шара на поверхность стенда: глухой удар (запись удара о стену, тоном ниже).</summary>
        public static void FloorImpact(float speed)
        {
            if (!CanPlay())
                return;

            float loud = Loudness(speed, 7f);
            PlayVaried(wallSample, 0.8f * Jitter(0.03f), loud, 0.9f);
        }

        /// <summary>
        /// Столкновение двух шаров (бильярдные шары). Тяжелые шары звучат чуть ниже.
        /// </summary>
        public static void BallClack(float approachSpeed, float mass1, float mass2)
        {
            if (!CanPlay())
                return;

            float loud = Loudness(approachSpeed, 10f);
            float pitch = (float)Math.Pow(6.0 / (mass1 + mass2), 0.12) * Jitter(0.02f);
            PlayVaried(clackSample, pitch, loud, 1f);
        }

        /// <summary>Шар упирается в границу стенда и мгновенно останавливается: тихий глухой стук.</summary>
        public static void EdgeStop(float speed, float mass)
        {
            if (!CanPlay())
                return;

            float loud = 0.6f * Loudness(speed, 8f);
            float pitch = (float)Math.Pow(3.0 / mass, 0.1) * Jitter(0.03f);
            PlayVaried(wallSample, pitch, loud, 0.9f);
        }

        /// <summary>Удар шара о неподвижную стену. mass - масса шара (тяжелый шар звучит ниже).</summary>
        public static void WallHit(float normalSpeed, float mass)
        {
            if (!CanPlay())
                return;

            float loud = Loudness(normalSpeed, 8f);
            float pitch = (float)Math.Pow(3.0 / mass, 0.1) * Jitter(0.02f);
            PlayVaried(wallSample, pitch, loud, 0.9f);
        }

        /// <summary>Останавливает звучащий звук и освобождает память (при закрытии сцены).</summary>
        public static void Stop()
        {
            try
            {
                PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
            }
            catch (Exception)
            {
            }
            FreeBuffer();
            protectedUntil = 0;
            currentLoudness = 0f;
        }

        // ---------------------------------------------------------
        // ОБРАБОТКА ЗАПИСЕЙ
        // ---------------------------------------------------------

        private static bool CanPlay()
        {
            if (!Enabled || Muted)
                return false;
            if (!loaded)
            {
                loaded = true;
                clackSample = LoadSample("sounds.balls_clack.wav");
                wallSample = LoadSample("sounds.wall_hit.wav");
                barrelSample = LoadSample("sounds.barrel_hit.wav");
            }
            return true;
        }

        // громкость от 0,12 до 1 в зависимости от скорости удара
        private static float Loudness(float speed, float maxSpeed)
        {
            float v = speed / maxSpeed;
            if (v < 0f)
                v = 0f;
            if (v > 1f)
                v = 1f;
            return 0.12f + 0.88f * (float)Math.Pow(v, 0.8);
        }

        // случайный множитель, близкий к единице (разброс +-spread)
        private static float Jitter(float spread)
        {
            return 1f + spread * ((float)rnd.NextDouble() * 2f - 1f);
        }

        // загрузка записи WAV (16 бит, моно) из ресурсов программы; null, если ресурс не найден
        private static float[] LoadSample(string resourceName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                        return null;

                    byte[] data = new byte[stream.Length];
                    int total = 0;
                    while (total < data.Length)
                    {
                        int n = stream.Read(data, total, data.Length - total);
                        if (n <= 0)
                            break;
                        total += n;
                    }

                    // поиск блока данных "data"
                    int pos = 12;
                    while (pos + 8 <= total)
                    {
                        string id = "" + (char)data[pos] + (char)data[pos + 1] + (char)data[pos + 2] + (char)data[pos + 3];
                        int size = BitConverter.ToInt32(data, pos + 4);
                        if (id == "data")
                        {
                            int count = Math.Min(size, total - pos - 8) / 2;
                            float[] samples = new float[count];
                            for (int i = 0; i < count; i++)
                                samples[i] = BitConverter.ToInt16(data, pos + 8 + 2 * i) / 32768f;
                            return samples;
                        }
                        pos += 8 + size;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        /// <summary>
        /// Проигрывает запись, изменив ее по силе удара: высота тона меняется во столько раз, во сколько указано
        /// в pitch (изменяется и длительность), а слабый удар звучит глуше: высокие частоты срезаются фильтром.
        /// </summary>
        private static void PlayVaried(float[] source, float pitch, float loud, float gain)
        {
            if (source == null)
                return;

            // изменение высоты тона перевыборкой с линейной интерполяцией
            int length = (int)(source.Length / pitch);
            float[] s = new float[length];
            for (int i = 0; i < length; i++)
            {
                float pos = i * pitch;
                int k = (int)pos;
                float frac = pos - k;
                float a = source[k];
                float b = k + 1 < source.Length ? source[k + 1] : 0f;
                s[i] = a + (b - a) * frac;
            }

            // слабый удар звучит глуше: фильтр нижних частот (один полюс) с частотой среза, растущей с силой удара
            float alpha = 0.3f + 0.7f * (float)Math.Pow(loud, 1.2);
            if (alpha < 0.999f)
            {
                float y = 0f;
                for (int i = 0; i < length; i++)
                {
                    y += alpha * (s[i] - y);
                    s[i] = y;
                }
            }

            Play(s, loud * gain, loud);
        }

        // нормирует звук так, чтобы его пик соответствовал громкости, и запускает воспроизведение
        private static void Play(float[] samples, float level, float priority)
        {
            if (level > 1f)
                level = 1f;

            // в первые 250 мс громкий звук не прерывается более тихим
            int now = Environment.TickCount;
            if (now < protectedUntil && priority < 0.7f * currentLoudness)
                return;

            float peak = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float a = Math.Abs(samples[i]);
                if (a > peak)
                    peak = a;
            }
            if (peak < 1e-6f)
                return;
            float scale = 0.9f * level / peak;

            // WAV: 16 бит, моно
            int dataSize = samples.Length * 2;
            byte[] wav = new byte[44 + dataSize];
            WriteText(wav, 0, "RIFF");
            WriteInt(wav, 4, 36 + dataSize);
            WriteText(wav, 8, "WAVE");
            WriteText(wav, 12, "fmt ");
            WriteInt(wav, 16, 16);
            wav[20] = 1;                            // PCM
            wav[22] = 1;                            // один канал
            WriteInt(wav, 24, SampleRate);
            WriteInt(wav, 28, SampleRate * 2);
            wav[32] = 2;                            // байт на отсчет
            wav[34] = 16;                           // бит на отсчет
            WriteText(wav, 36, "data");
            WriteInt(wav, 40, dataSize);
            for (int i = 0; i < samples.Length; i++)
            {
                int v = (int)(samples[i] * scale * 32767f);
                if (v > 32767)
                    v = 32767;
                if (v < -32768)
                    v = -32768;
                wav[44 + 2 * i] = (byte)(v & 0xFF);
                wav[45 + 2 * i] = (byte)((v >> 8) & 0xFF);
            }

            try
            {
                IntPtr old = buffer;
                buffer = Marshal.AllocHGlobal(wav.Length);
                Marshal.Copy(wav, 0, buffer, wav.Length);
                PlaySound(buffer, IntPtr.Zero, SND_MEMORY | SND_ASYNC | SND_NODEFAULT);
                if (old != IntPtr.Zero)
                    Marshal.FreeHGlobal(old);

                int ms = (int)(1000.0 * samples.Length / SampleRate);
                protectedUntil = now + Math.Min(ms, 250);
                currentLoudness = priority;
            }
            catch (Exception)
            {
                // нет звуковой подсистемы или библиотеки winmm: звуки отключаются, программа продолжает работу
                Enabled = false;
            }
        }

        private static void FreeBuffer()
        {
            if (buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(buffer);
                buffer = IntPtr.Zero;
            }
        }

        private static void WriteText(byte[] b, int pos, string text)
        {
            for (int i = 0; i < text.Length; i++)
                b[pos + i] = (byte)text[i];
        }

        private static void WriteInt(byte[] b, int pos, int value)
        {
            b[pos] = (byte)(value & 0xFF);
            b[pos + 1] = (byte)((value >> 8) & 0xFF);
            b[pos + 2] = (byte)((value >> 16) & 0xFF);
            b[pos + 3] = (byte)((value >> 24) & 0xFF);
        }
    }
}
