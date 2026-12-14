using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace lab15_stasyuk
{
    /// <summary>
    /// Звук из WAV-записи (16 бит, PCM), встроенной в программу как ресурс. Проигрывается через waveOut (winmm.dll),
    /// поэтому несколько звуков звучат одновременно и независимо: взрыв не прерывает звук костра.
    /// Звук можно проиграть один раз или зациклить без пауз; громкость задается числом от 0 до 1
    /// и применяется к копии отсчетов в памяти (в том числе во время звучания).
    /// Если звуковой подсистемы нет, все вызовы безопасно ничего не делают.
    /// </summary>
    public class WaveSound : IDisposable
    {
        private const uint WAVE_MAPPER = 0xFFFFFFFF;
        private const uint WHDR_BEGINLOOP = 0x00000004;
        private const uint WHDR_ENDLOOP = 0x00000008;

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveFormat
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHeader
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr hwo, uint deviceId, ref WaveFormat format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr hwo);
        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr header, int size);
        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr header, int size);
        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr hwo, IntPtr header, int size);
        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr hwo);

        private WaveFormat format;
        private short[] samples;      // исходные отсчеты
        private short[] scaled;       // отсчеты с учетом громкости
        private IntPtr dataPtr = IntPtr.Zero;
        private IntPtr headerPtr = IntPtr.Zero;
        private int headerSize;
        private IntPtr device = IntPtr.Zero;
        private bool prepared = false;
        private bool failed = false;
        private float volume = -1f;

        private bool playing = false;
        private bool looping = false;

        private WaveSound()
        {
        }

        /// <summary>Звук звучит (для зацикленного звука - пока не вызван Stop).</summary>
        public bool IsPlaying
        {
            get { return playing; }
        }

        public bool IsLooping
        {
            get { return playing && looping; }
        }

        /// <summary>Загружает звук из встроенного ресурса; null, если ресурса нет или формат не подходит.</summary>
        public static WaveSound FromResource(string resourceName)
        {
            try
            {
                byte[] bytes;
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
                {
                    if (s == null)
                        return null;
                    bytes = new byte[s.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int n = s.Read(bytes, read, bytes.Length - read);
                        if (n <= 0)
                            break;
                        read += n;
                    }
                }
                return Parse(bytes);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // разбор файла WAV: блоки "fmt " (формат) и "data" (отсчеты)
        private static WaveSound Parse(byte[] b)
        {
            if (b.Length < 44 || b[0] != 'R' || b[1] != 'I' || b[2] != 'F' || b[3] != 'F')
                return null;

            WaveSound w = new WaveSound();
            bool haveFormat = false;
            int pos = 12;
            while (pos + 8 <= b.Length)
            {
                string id = "" + (char)b[pos] + (char)b[pos + 1] + (char)b[pos + 2] + (char)b[pos + 3];
                int size = BitConverter.ToInt32(b, pos + 4);
                int body = pos + 8;
                if (id == "fmt ")
                {
                    w.format.wFormatTag = BitConverter.ToUInt16(b, body);
                    w.format.nChannels = BitConverter.ToUInt16(b, body + 2);
                    w.format.nSamplesPerSec = BitConverter.ToUInt32(b, body + 4);
                    w.format.nAvgBytesPerSec = BitConverter.ToUInt32(b, body + 8);
                    w.format.nBlockAlign = BitConverter.ToUInt16(b, body + 12);
                    w.format.wBitsPerSample = BitConverter.ToUInt16(b, body + 14);
                    w.format.cbSize = 0;
                    haveFormat = true;
                }
                else if (id == "data" && haveFormat)
                {
                    if (w.format.wFormatTag != 1 || w.format.wBitsPerSample != 16)
                        return null;
                    if (body + size > b.Length)
                        size = b.Length - body;
                    int count = size / 2;
                    w.samples = new short[count];
                    for (int i = 0; i < count; i++)
                        w.samples[i] = BitConverter.ToInt16(b, body + 2 * i);
                    w.scaled = new short[count];

                    w.dataPtr = Marshal.AllocHGlobal(count * 2);
                    w.headerSize = Marshal.SizeOf(typeof(WaveHeader));
                    w.headerPtr = Marshal.AllocHGlobal(w.headerSize);
                    return w;
                }
                pos = body + size + (size & 1);
            }
            return null;
        }

        // ---------------------------------------------------------
        // ВОСПРОИЗВЕДЕНИЕ
        // ---------------------------------------------------------

        /// <summary>Проигрывает звук один раз с начала.</summary>
        public void Play(float vol)
        {
            Start(vol, false);
        }

        /// <summary>Проигрывает звук по кругу без пауз, пока не вызван Stop.</summary>
        public void PlayLoop(float vol)
        {
            Start(vol, true);
        }

        /// <summary>Меняет громкость (0..1), в том числе у звучащего звука.</summary>
        public void SetVolume(float vol)
        {
            if (samples == null || failed)
                return;
            vol = Clamp01(vol);
            if (Math.Abs(vol - volume) < 0.005f)
                return;
            ApplyVolume(vol);
        }

        public void Stop()
        {
            playing = false;
            if (device != IntPtr.Zero)
            {
                try
                {
                    waveOutReset(device);
                }
                catch (Exception)
                {
                    failed = true;
                }
            }
        }

        private void Start(float vol, bool loop)
        {
            if (samples == null || failed)
                return;
            try
            {
                if (device == IntPtr.Zero)
                {
                    int r = waveOutOpen(out device, WAVE_MAPPER, ref format, IntPtr.Zero, IntPtr.Zero, 0);
                    if (r != 0)
                    {
                        device = IntPtr.Zero;
                        failed = true;
                        return;
                    }
                }

                // сначала останавливаем предыдущее воспроизведение этого звука
                waveOutReset(device);
                if (prepared)
                {
                    waveOutUnprepareHeader(device, headerPtr, headerSize);
                    prepared = false;
                }

                ApplyVolume(Clamp01(vol));

                WaveHeader h = new WaveHeader();
                h.lpData = dataPtr;
                h.dwBufferLength = (uint)(samples.Length * 2);
                Marshal.StructureToPtr(h, headerPtr, false);
                if (waveOutPrepareHeader(device, headerPtr, headerSize) != 0)
                    return;
                prepared = true;

                if (loop)
                {
                    // зацикливание: весь буфер - один повторяемый фрагмент
                    h = (WaveHeader)Marshal.PtrToStructure(headerPtr, typeof(WaveHeader));
                    h.dwFlags |= WHDR_BEGINLOOP | WHDR_ENDLOOP;
                    h.dwLoops = 0x7FFFFFFF;
                    Marshal.StructureToPtr(h, headerPtr, false);
                }

                waveOutWrite(device, headerPtr, headerSize);
                playing = true;
                looping = loop;
            }
            catch (Exception)
            {
                // нет звуковой подсистемы или библиотеки winmm: звук отключается, программа продолжает работу
                failed = true;
                playing = false;
            }
        }

        // громкость применяется к копии отсчетов в неуправляемой памяти, откуда их читает звуковое устройство
        private void ApplyVolume(float vol)
        {
            volume = vol;
            for (int i = 0; i < samples.Length; i++)
                scaled[i] = (short)(samples[i] * vol);
            Marshal.Copy(scaled, 0, dataPtr, scaled.Length);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        public void Dispose()
        {
            try
            {
                if (device != IntPtr.Zero)
                {
                    waveOutReset(device);
                    if (prepared)
                        waveOutUnprepareHeader(device, headerPtr, headerSize);
                    waveOutClose(device);
                }
            }
            catch (Exception)
            {
            }
            device = IntPtr.Zero;
            prepared = false;
            playing = false;

            if (dataPtr != IntPtr.Zero)
                Marshal.FreeHGlobal(dataPtr);
            if (headerPtr != IntPtr.Zero)
                Marshal.FreeHGlobal(headerPtr);
            dataPtr = IntPtr.Zero;
            headerPtr = IntPtr.Zero;
        }
    }
}
