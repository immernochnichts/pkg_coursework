using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Tao.DevIl;
using Tao.OpenGl;

namespace StalkerOutOfPrimitives.Gfx
{
    /// <summary>Режим фильтрации текстур.</summary>
    public enum TextureFilter
    {
        Nearest,        // ближайший тексель, без сглаживания
        Bilinear,       // билинейная фильтрация
        Trilinear,      // билинейная фильтрация и мипмапы (смешивание уровней)
        Anisotropic     // трилинейная фильтрация и анизотропия (четкость под острым углом)
    }

    /// <summary>
    /// Загрузка и хранение текстур.
    ///
    /// Использование: положите файл в папку Textures проекта (подпапки допустимы) и запросите его по имени:
    ///     Texture t = TextureManager.Get("terrain/terr_dirt");
    /// Расширение можно не указывать: ищутся .dds, .png, .tga, .jpg, .jpeg, .bmp. Файлы .dds из игры
    /// S.T.A.L.K.E.R. (DXT1, DXT3, DXT5 и несжатые) загружаются без преобразования. Для чтения изображений
    /// используется библиотека DevIL (Tao.DevIl); если она недоступна, png, jpg и bmp читаются средствами .NET.
    /// Если файл не найден или не читается, возвращается заметная шахматная заглушка, программа не прекращает работу,
    /// а причина записывается в LastError.
    ///
    /// Папка Textures ищется рядом с исполняемым файлом и (для запуска из Visual Studio) в каталоге проекта.
    /// </summary>
    public static class TextureManager
    {
        private static readonly string[] Extensions = { ".dds", ".png", ".tga", ".jpg", ".jpeg", ".bmp" };

        private static Dictionary<string, Texture> cache = new Dictionary<string, Texture>();
        private static Texture missing = null;
        private static List<string> roots = null;

        private static bool devilReady = false;
        private static bool devilFailed = false;

        private static TextureFilter filter = TextureFilter.Trilinear;
        private static float maxAnisotropy = -1f;

        /// <summary>Текстурирование включено (при false объекты рисуются только цветом).</summary>
        public static bool Enabled = true;

        /// <summary>Последнее сообщение об ошибке загрузки (null, если ошибок не было).</summary>
        public static string LastError = null;

        // ---------------------------------------------------------
        // ПОЛУЧЕНИЕ ТЕКСТУР
        // ---------------------------------------------------------

        /// <summary>
        /// Возвращает текстуру по имени (относительно папки Textures). Загруженные текстуры хранятся в кэше.
        /// Никогда не возвращает null: при ошибке возвращается шахматная заглушка.
        /// </summary>
        public static Texture Get(string name)
        {
            string key = name.Replace('\\', '/').ToLowerInvariant();
            Texture t;
            if (cache.TryGetValue(key, out t))
                return t;

            t = Load(name);
            cache[key] = t;
            return t;
        }

        /// <summary>
        /// То же, что Get(name), но дополнительно задает режим краев: clamp = true - края растягиваются
        /// (атласы, интерфейс, карты), false - текстура повторяется. Дешевый вызов, можно делать каждый кадр.
        /// </summary>
        public static Texture Get(string name, bool clamp)
        {
            Texture t = Get(name);
            if (t.Clamp != clamp)
            {
                t.Clamp = clamp;
                ApplyParameters(t);
            }
            return t;
        }

        /// <summary>
        /// Ищет файл текстуры: по точному имени, затем с каждым из поддерживаемых расширений
        /// (в том числе вместо указанного расширения). Возвращает null, если файл не найден.
        /// </summary>
        public static string FindFile(string name)
        {
            string relative = name.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            foreach (string root in GetRoots())
            {
                string full = Path.Combine(root, relative);
                if (File.Exists(full))
                    return full;
                foreach (string ext in Extensions)
                {
                    if (File.Exists(full + ext))
                        return full + ext;
                    string replaced = Path.ChangeExtension(full, ext);
                    if (File.Exists(replaced))
                        return replaced;
                }
            }
            return null;
        }

        /// <summary>
        /// Ищет файл текстуры по имени (без пути) во всех подпапках Textures. Возвращает путь относительно
        /// папки Textures (с расширением), который можно передать в Get, или null, если файла нет нигде.
        /// </summary>
        public static string FindByFileName(string fileNameWithoutExtension)
        {
            foreach (string root in GetRoots())
            {
                foreach (string ext in Extensions)
                {
                    string[] found;
                    try
                    {
                        found = Directory.GetFiles(root, fileNameWithoutExtension + ext, SearchOption.AllDirectories);
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                    if (found.Length > 0)
                        return found[0].Substring(root.Length).TrimStart('\\', '/').Replace('\\', '/');
                }
            }
            return null;
        }

        private static List<string> GetRoots()
        {
            if (roots == null)
            {
                roots = new List<string>();
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;

                // каталог проекта: при запуске из Visual Studio exe лежит в bin\Debug или bin\Release,
                // поэтому новые текстуры подхватываются без копирования
                AddRoot(Path.Combine(baseDir, Path.Combine("..", Path.Combine("..", "Textures"))));
                AddRoot(Path.Combine(baseDir, "Textures"));
            }
            return roots;
        }

        private static void AddRoot(string path)
        {
            string full = Path.GetFullPath(path);
            if (Directory.Exists(full) && !roots.Contains(full))
                roots.Add(full);
        }

        // ---------------------------------------------------------
        // НАСТРОЙКИ
        // ---------------------------------------------------------

        /// <summary>Режим фильтрации всех текстур.</summary>
        public static TextureFilter Filter
        {
            get { return filter; }
            set
            {
                filter = value;
                foreach (Texture t in cache.Values)
                    ApplyParameters(t);
                if (missing != null)
                    ApplyParameters(missing);
            }
        }

        /// <summary>Переключает режим фильтрации на следующий.</summary>
        public static void NextFilter()
        {
            Filter = (TextureFilter)(((int)filter + 1) % 4);
        }

        /// <summary>Строка состояния для вывода на экран.</summary>
        public static string StatusLine
        {
            get
            {
                return "textures: " + (Enabled ? "on" : "off") + "   filter: " + filter.ToString().ToLowerInvariant()
                    + "   loaded: " + cache.Count;
            }
        }

        /// <summary>
        /// Удаляет все текстуры из памяти видеоадаптера. Следующий запрос Get загрузит файлы заново,
        /// поэтому после замены файла текстуры достаточно вызвать Reload, не перезапуская программу.
        /// Вызывать нужно при активном контексте OpenGL.
        /// </summary>
        public static void Reload()
        {
            foreach (Texture t in cache.Values)
                Delete(t);
            cache.Clear();
            if (missing != null)
            {
                Delete(missing);
                missing = null;
            }
            roots = null;
            LastError = null;
        }

        private static void Delete(Texture t)
        {
            try
            {
                int[] ids = { t.Id };
                Gl.glDeleteTextures(1, ids);
            }
            catch (Exception)
            {
            }
        }

        // ---------------------------------------------------------
        // ЗАГРУЗКА
        // ---------------------------------------------------------

        private static Texture Load(string name)
        {
            string path = FindFile(name);
            if (path == null)
                return Fail(name, "file not found (looked in " + string.Join("; ", GetRoots().ToArray()) + ")");

            int width;
            int height;
            byte[] rgba = ReadPixels(path, out width, out height);
            if (rgba == null)
                return Fail(name, "cannot read " + path);

            Texture t = new Texture();
            t.Name = name;
            t.Path = path;
            t.Width = width;
            t.Height = height;
            t.HasAlpha = DetectAlpha(rgba);
            Upload(t, rgba);
            return t;
        }

        private static Texture Fail(string name, string reason)
        {
            LastError = "Texture '" + name + "': " + reason;
            Debug.WriteLine(LastError);
            return GetMissing();
        }

        // изображение 4 байта на пиксел (R, G, B, A), первая строка - нижняя (как ожидает OpenGL); null при ошибке
        private static byte[] ReadPixels(string path, out int width, out int height)
        {
            width = 0;
            height = 0;

            if (!devilFailed)
            {
                try
                {
                    byte[] data = ReadWithDevil(path, out width, out height);
                    if (data != null)
                        return data;
                }
                catch (Exception ex)
                {
                    // библиотека DevIL не найдена или не работает: дальше используется запасной способ
                    devilFailed = true;
                    Debug.WriteLine("DevIL unavailable: " + ex.Message);
                }
            }

            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".gif")
            {
                try
                {
                    return ReadWithGdi(path, out width, out height);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("GDI+ cannot read " + path + ": " + ex.Message);
                }
            }
            return null;
        }

        private static void InitDevil()
        {
            if (devilReady)
                return;
            Il.ilInit();
            // изображения приводятся к началу координат в левом нижнем углу, как в OpenGL
            Il.ilEnable(Il.IL_ORIGIN_SET);
            Il.ilOriginFunc(Il.IL_ORIGIN_LOWER_LEFT);
            devilReady = true;
        }

        // чтение через DevIL (dds, tga, png, jpg, bmp и другие форматы); сжатые форматы разворачиваются в RGBA
        private static byte[] ReadWithDevil(string path, out int width, out int height)
        {
            width = 0;
            height = 0;
            InitDevil();

            int image;
            Il.ilGenImages(1, out image);
            Il.ilBindImage(image);
            try
            {
                if (!Il.ilLoadImage(path))
                    return null;
                if (!Il.ilConvertImage(Il.IL_RGBA, Il.IL_UNSIGNED_BYTE))
                    return null;

                width = Il.ilGetInteger(Il.IL_IMAGE_WIDTH);
                height = Il.ilGetInteger(Il.IL_IMAGE_HEIGHT);
                if (width <= 0 || height <= 0)
                    return null;

                byte[] data = new byte[width * height * 4];
                Marshal.Copy(Il.ilGetData(), data, 0, data.Length);
                return data;
            }
            finally
            {
                Il.ilDeleteImages(1, ref image);
            }
        }

        // запасное чтение средствами .NET (png, jpg, bmp, gif)
        private static byte[] ReadWithGdi(string path, out int width, out int height)
        {
            using (Bitmap bmp = new Bitmap(path))
            {
                width = bmp.Width;
                height = bmp.Height;
                BitmapData bd = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                byte[] src = new byte[bd.Stride * height];
                Marshal.Copy(bd.Scan0, src, 0, src.Length);
                bmp.UnlockBits(bd);

                // BGRA -> RGBA, строки в обратном порядке (начало координат OpenGL внизу)
                byte[] dst = new byte[width * height * 4];
                for (int y = 0; y < height; y++)
                {
                    int sy = height - 1 - y;
                    for (int x = 0; x < width; x++)
                    {
                        int s = sy * bd.Stride + x * 4;
                        int d = (y * width + x) * 4;
                        dst[d] = src[s + 2];
                        dst[d + 1] = src[s + 1];
                        dst[d + 2] = src[s];
                        dst[d + 3] = src[s + 3];
                    }
                }
                return dst;
            }
        }

        private static bool DetectAlpha(byte[] rgba)
        {
            for (int i = 3; i < rgba.Length; i += 4)
            {
                if (rgba[i] < 250)
                    return true;
            }
            return false;
        }

        // ---------------------------------------------------------
        // ЗАГРУЗКА В ВИДЕОПАМЯТЬ
        // ---------------------------------------------------------

        private static void Upload(Texture t, byte[] rgba)
        {
            int id;
            Gl.glGenTextures(1, out id);
            t.Id = id;
            Gl.glBindTexture(Gl.GL_TEXTURE_2D, id);
            Gl.glPixelStorei(Gl.GL_UNPACK_ALIGNMENT, 1);

            // мипмапы строятся функцией GLU (размеры, не равные степени двойки, она приводит сама)
            GCHandle handle = GCHandle.Alloc(rgba, GCHandleType.Pinned);
            try
            {
                Glu.gluBuild2DMipmaps(Gl.GL_TEXTURE_2D, (int)Gl.GL_RGBA, t.Width, t.Height,
                    Gl.GL_RGBA, Gl.GL_UNSIGNED_BYTE, handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }

            ApplyParameters(t);
        }

        // параметры фильтрации и повторения текстуры
        private static void ApplyParameters(Texture t)
        {
            Gl.glBindTexture(Gl.GL_TEXTURE_2D, t.Id);

            int minFilter;
            int magFilter;
            switch (filter)
            {
                case TextureFilter.Nearest:
                    minFilter = Gl.GL_NEAREST;
                    magFilter = Gl.GL_NEAREST;
                    break;
                case TextureFilter.Bilinear:
                    minFilter = Gl.GL_LINEAR;
                    magFilter = Gl.GL_LINEAR;
                    break;
                default:
                    minFilter = Gl.GL_LINEAR_MIPMAP_LINEAR;
                    magFilter = Gl.GL_LINEAR;
                    break;
            }
            Gl.glTexParameteri(Gl.GL_TEXTURE_2D, Gl.GL_TEXTURE_MIN_FILTER, minFilter);
            Gl.glTexParameteri(Gl.GL_TEXTURE_2D, Gl.GL_TEXTURE_MAG_FILTER, magFilter);

            int wrap = t.Clamp ? Gl.GL_CLAMP_TO_EDGE : Gl.GL_REPEAT;
            Gl.glTexParameteri(Gl.GL_TEXTURE_2D, Gl.GL_TEXTURE_WRAP_S, wrap);
            Gl.glTexParameteri(Gl.GL_TEXTURE_2D, Gl.GL_TEXTURE_WRAP_T, wrap);

            // анизотропная фильтрация (расширение GL_EXT_texture_filter_anisotropic)
            float aniso = 1f;
            if (filter == TextureFilter.Anisotropic)
                aniso = Math.Min(8f, GetMaxAnisotropy());
            if (aniso > 1f)
                Gl.glTexParameterf(Gl.GL_TEXTURE_2D, 0x84FE, aniso);
            else if (GetMaxAnisotropy() > 1f)
                Gl.glTexParameterf(Gl.GL_TEXTURE_2D, 0x84FE, 1f);
        }

        private static float GetMaxAnisotropy()
        {
            if (maxAnisotropy >= 0f)
                return maxAnisotropy;

            maxAnisotropy = 0f;
            try
            {
                string extensions = Gl.glGetString(Gl.GL_EXTENSIONS);
                if (extensions != null && extensions.Contains("GL_EXT_texture_filter_anisotropic"))
                {
                    float[] value = new float[1];
                    Gl.glGetFloatv(0x84FF, value);
                    maxAnisotropy = value[0];
                }
            }
            catch (Exception)
            {
            }
            return maxAnisotropy;
        }

        // заглушка "текстура не найдена": шахматное поле, которое трудно не заметить
        private static Texture GetMissing()
        {
            if (missing != null)
                return missing;

            const int size = 64;
            byte[] data = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool magenta = ((x / 8) + (y / 8)) % 2 == 0;
                    int i = (y * size + x) * 4;
                    data[i] = magenta ? (byte)255 : (byte)0;
                    data[i + 1] = 0;
                    data[i + 2] = magenta ? (byte)255 : (byte)0;
                    data[i + 3] = 255;
                }
            }

            missing = new Texture();
            missing.Name = "(missing)";
            missing.Width = size;
            missing.Height = size;
            missing.IsMissing = true;
            Upload(missing, data);
            return missing;
        }
    }
}
