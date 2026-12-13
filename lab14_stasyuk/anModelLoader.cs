using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Tao.OpenGl;
using StalkerOutOfPrimitives.Gfx;

namespace lab14_stasyuk
{
    /// <summary>
    /// Подобъект загружаемой модели (в OBJ - блок "o" или "g" с одним материалом).
    /// Геометрия хранится в виде списка треугольников: для каждой вершины заданы координаты,
    /// текстурные координаты и нормаль.
    /// </summary>
    public class LIMB
    {
        public string Name = "";

        /// <summary>Имя материала (usemtl).</summary>
        public string MaterialName = "";

        /// <summary>Координаты вершин: по три числа (x, y, z) на вершину, вершины идут по три на треугольник.</summary>
        public float[] Vert;

        /// <summary>Текстурные координаты: по два числа (u, v) на вершину; null, если в модели их нет.</summary>
        public float[] TexVert;

        /// <summary>Нормали: по три числа на вершину; null, если в файле их нет (тогда считаются по треугольнику).</summary>
        public float[] Norm;

        /// <summary>Номер дисплейного списка с геометрией подобъекта (без привязки текстуры).</summary>
        public int List = 0;

        /// <summary>Сведения о текстуре подобъекта уже записаны в журнал.</summary>
        public bool Logged = false;

        /// <summary>Количество вершин.</summary>
        public int VertexCount
        {
            get { return Vert == null ? 0 : Vert.Length / 3; }
        }

        /// <summary>Количество треугольников.</summary>
        public int FaceCount
        {
            get { return VertexCount / 3; }
        }

        public bool NeedTexture()
        {
            return TexVert != null;
        }
    }

    /// <summary>
    /// Журнал загрузки моделей: файл model_load.log рядом с исполняемым файлом (перезаписывается при каждом запуске).
    /// Показывает, какие файлы найдены, какие текстуры запрошены и откуда загружены.
    /// </summary>
    public static class ModelLog
    {
        private static string path = null;

        public static void Write(string text)
        {
            try
            {
                if (path == null)
                {
                    path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "model_load.log");
                    File.WriteAllText(path, "", Encoding.UTF8);
                }
                File.AppendAllText(path, text + "\r\n", Encoding.UTF8);
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>Описание материала из файла .mtl.</summary>
    public class ModelMaterial
    {
        public string Name = "";

        /// <summary>Имя файла диффузной текстуры (map_Kd) без пути; пустая строка, если текстуры нет.</summary>
        public string TextureFile = "";

        /// <summary>Диффузный цвет Kd (используется, если текстура не задана).</summary>
        public float R = 0.8f, G = 0.8f, B = 0.8f;
    }

    /// <summary>
    /// Загрузка и отрисовка трехмерной модели из текстового формата Wavefront OBJ (+ MTL).
    /// Файл читается построчно: первое слово строки - ключевое слово
    /// (v - вершина, vt - текстурная координата, vn - нормаль, f - полигон, o/g - новый подобъект,
    /// usemtl - материал подобъекта, mtllib - файл материалов).
    /// Подобъекты хранятся в массиве LIMB, геометрия каждого записывается в дисплейный список.
    /// Текстуры берутся из TextureManager, поэтому работают фильтрация и перезагрузка по F5.
    /// </summary>
    public class anModelLoader
    {
        // имя файла модели
        public string FName = "";

        // папка текстур относительно папки Textures (например, "zone/models")
        public string TextureFolder = "";

        // загружена ли модель
        private bool isLoad = false;

        // подобъекты модели
        private List<LIMB> limbs = new List<LIMB>();

        // материалы по имени
        private Dictionary<string, ModelMaterial> materials = new Dictionary<string, ModelMaterial>();

        // габариты модели (в единицах файла)
        public float MinX, MinY, MinZ, MaxX, MaxY, MaxZ;

        // перевернуть вертикальную текстурную координату (если текстура оказалась вверх ногами)
        public bool FlipV = false;

        // если задано, все подобъекты рисуются этой текстурой (имя в TextureManager), а не текстурами из .mtl
        // (так на ландшафт накладывается трава); цвет используется, когда текстурирование отключено
        public string ForcedTexture = "";
        public float ForcedR = 0.7f, ForcedG = 0.7f, ForcedB = 0.7f;

        // рисовать ли материалы из папки fx как эффекты (полупрозрачные, без освещения, поверх остальной геометрии).
        // По умолчанию выключено: fx_wood_fire в костре - это обычные непрозрачные доски и бревна, а не пламя
        public bool DrawEffects = false;

        // сетка для быстрого поиска высоты поверхности под точкой (строится при первом запросе)
        private List<int>[] heightGrid = null;
        private int heightGridW = 0, heightGridH = 0;
        private float heightGridX0, heightGridZ0;
        private const float HeightCell = 8f;
        // найденные файлы текстур: имя из .mtl -> имя для TextureManager
        private Dictionary<string, string> resolvedTextures = new Dictionary<string, string>();
        private List<int> triLimb = new List<int>();
        private List<int> triIndex = new List<int>();

        // текст последней ошибки загрузки (null, если ошибок не было)
        public static string LastError = null;

        public bool IsLoaded
        {
            get { return isLoad; }
        }

        public int LimbCount
        {
            get { return limbs.Count; }
        }

        public int FaceCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < limbs.Count; i++)
                    n += limbs[i].FaceCount;
                return n;
            }
        }

        // ---------------------------------------------------------
        // ЗАГРУЗКА
        // ---------------------------------------------------------

        /// <summary>
        /// Загружает модель. Вызывать при активном контексте OpenGL (создаются дисплейные списки).
        /// Возвращает 0 при успехе, отрицательное число при ошибке.
        /// </summary>
        public int LoadModel(string fileName, string textureFolder)
        {
            FName = fileName;
            TextureFolder = textureFolder;
            limbs.Clear();
            materials.Clear();
            resolvedTextures.Clear();
            heightGrid = null;
            isLoad = false;

            string path = FindModelFile(fileName);
            if (path == null)
            {
                LastError = "Model '" + fileName + "': file not found";
                Debug.WriteLine(LastError);
                ModelLog.Write("Model NOT FOUND: " + fileName);
                return -1;
            }

            // общие массивы данных файла: индексы граней в OBJ ссылаются на них
            List<float> pos = new List<float>();   // x, y, z
            List<float> tex = new List<float>();   // u, v
            List<float> nor = new List<float>();   // x, y, z

            // временные списки текущего подобъекта
            List<float> cv = new List<float>();
            List<float> ct = new List<float>();
            List<float> cn = new List<float>();
            bool cvHasTex = true;
            bool cvHasNor = true;
            string curName = "model";
            string curMaterial = "";

            try
            {
                using (StreamReader sr = new StreamReader(path))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        line = line.Trim();
                        if (line.Length == 0 || line[0] == '#')
                            continue;

                        string[] w = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        string key = w[0];

                        if (key == "v" && w.Length >= 4)
                        {
                            pos.Add(ParseFloat(w[1]));
                            pos.Add(ParseFloat(w[2]));
                            pos.Add(ParseFloat(w[3]));
                        }
                        else if (key == "vt" && w.Length >= 3)
                        {
                            tex.Add(ParseFloat(w[1]));
                            tex.Add(ParseFloat(w[2]));
                        }
                        else if (key == "vn" && w.Length >= 4)
                        {
                            nor.Add(ParseFloat(w[1]));
                            nor.Add(ParseFloat(w[2]));
                            nor.Add(ParseFloat(w[3]));
                        }
                        else if (key == "mtllib" && w.Length >= 2)
                        {
                            string mtlName = line.Substring(6).Trim();
                            LoadMaterials(Path.Combine(Path.GetDirectoryName(path), mtlName));
                        }
                        else if (key == "o" || key == "g")
                        {
                            // новый подобъект: завершаем предыдущий
                            FinishLimb(cv, ct, cn, cvHasTex, cvHasNor, curName, curMaterial);
                            curName = w.Length >= 2 ? line.Substring(key.Length).Trim() : "model";
                            cvHasTex = true;
                            cvHasNor = true;
                        }
                        else if (key == "usemtl" && w.Length >= 2)
                        {
                            string m = line.Substring(6).Trim();
                            // смена материала внутри подобъекта: геометрия делится на два подобъекта
                            if (cv.Count > 0 && m != curMaterial)
                            {
                                FinishLimb(cv, ct, cn, cvHasTex, cvHasNor, curName, curMaterial);
                                cvHasTex = true;
                                cvHasNor = true;
                            }
                            curMaterial = m;
                        }
                        else if (key == "f" && w.Length >= 4)
                        {
                            // полигон может иметь больше трех вершин: разбиваем веером на треугольники
                            int n = w.Length - 1;
                            int[] iv = new int[n];
                            int[] it = new int[n];
                            int[] inn = new int[n];
                            for (int i = 0; i < n; i++)
                                ParseFaceVertex(w[i + 1], pos.Count / 3, tex.Count / 2, nor.Count / 3,
                                    out iv[i], out it[i], out inn[i]);

                            for (int i = 1; i < n - 1; i++)
                            {
                                int[] a = { 0, i, i + 1 };
                                for (int k = 0; k < 3; k++)
                                {
                                    int j = a[k];
                                    AddVertex(cv, ct, cn, pos, tex, nor, iv[j], it[j], inn[j],
                                        ref cvHasTex, ref cvHasNor);
                                }
                            }
                        }
                    }
                }
                FinishLimb(cv, ct, cn, cvHasTex, cvHasNor, curName, curMaterial);
            }
            catch (Exception ex)
            {
                LastError = "Model '" + fileName + "': " + ex.Message;
                Debug.WriteLine(LastError);
                ModelLog.Write("Model ERROR: " + fileName + ": " + ex.Message);
                return -2;
            }

            if (limbs.Count == 0)
            {
                LastError = "Model '" + fileName + "': no geometry";
                return -3;
            }

            ComputeBounds();
            CreateLists();
            isLoad = true;
            ModelLog.Write("Model OK: " + path + " (подобъектов: " + limbs.Count + ", треугольников: " + FaceCount +
                ", материалов: " + materials.Count + ")");
            return 0;
        }

        // перевод строки в число с точкой независимо от региональных настроек
        private static float ParseFloat(string s)
        {
            return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        // разбор вершины полигона "v", "v/vt", "v//vn" или "v/vt/vn"; индексы в файле начинаются с 1,
        // отрицательные отсчитываются от конца списка. Результат - индексы с нуля (-1, если не задан)
        private static void ParseFaceVertex(string s, int nv, int nt, int nn, out int v, out int t, out int n)
        {
            string[] p = s.Split('/');
            v = ResolveIndex(p[0], nv);
            t = p.Length > 1 && p[1].Length > 0 ? ResolveIndex(p[1], nt) : -1;
            n = p.Length > 2 && p[2].Length > 0 ? ResolveIndex(p[2], nn) : -1;
        }

        private static int ResolveIndex(string s, int count)
        {
            int i = int.Parse(s, CultureInfo.InvariantCulture);
            if (i > 0)
                return i - 1;
            return count + i;
        }

        private void AddVertex(List<float> cv, List<float> ct, List<float> cn,
            List<float> pos, List<float> tex, List<float> nor,
            int iv, int it, int inn, ref bool hasTex, ref bool hasNor)
        {
            cv.Add(pos[iv * 3]);
            cv.Add(pos[iv * 3 + 1]);
            cv.Add(pos[iv * 3 + 2]);

            if (it >= 0 && it * 2 + 1 < tex.Count)
            {
                ct.Add(tex[it * 2]);
                ct.Add(FlipV ? 1f - tex[it * 2 + 1] : tex[it * 2 + 1]);
            }
            else
            {
                hasTex = false;
                ct.Add(0f);
                ct.Add(0f);
            }

            if (inn >= 0 && inn * 3 + 2 < nor.Count)
            {
                cn.Add(nor[inn * 3]);
                cn.Add(nor[inn * 3 + 1]);
                cn.Add(nor[inn * 3 + 2]);
            }
            else
            {
                hasNor = false;
                cn.Add(0f);
                cn.Add(0f);
                cn.Add(0f);
            }
        }

        // сохраняет накопленную геометрию как новый подобъект и очищает временные списки
        private void FinishLimb(List<float> cv, List<float> ct, List<float> cn,
            bool hasTex, bool hasNor, string name, string material)
        {
            if (cv.Count == 0)
                return;

            LIMB l = new LIMB();
            l.Name = name;
            l.MaterialName = material;
            l.Vert = cv.ToArray();
            l.TexVert = hasTex ? ct.ToArray() : null;
            l.Norm = hasNor ? cn.ToArray() : null;
            limbs.Add(l);

            cv.Clear();
            ct.Clear();
            cn.Clear();
        }

        // ---------------------------------------------------------
        // МАТЕРИАЛЫ
        // ---------------------------------------------------------

        private void LoadMaterials(string mtlPath)
        {
            if (!File.Exists(mtlPath))
            {
                Debug.WriteLine("Model: material file not found: " + mtlPath);
                return;
            }

            ModelMaterial cur = null;
            foreach (string raw in File.ReadAllLines(mtlPath))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;

                string[] w = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (w[0] == "newmtl")
                {
                    cur = new ModelMaterial();
                    cur.Name = line.Substring(6).Trim();
                    materials[cur.Name] = cur;
                }
                else if (cur != null && w[0] == "Kd" && w.Length >= 4)
                {
                    cur.R = ParseFloat(w[1]);
                    cur.G = ParseFloat(w[2]);
                    cur.B = ParseFloat(w[3]);
                }
                else if (cur != null && w[0] == "map_Kd" && w.Length >= 2)
                {
                    // в имени оставляем только файл: путь из Blender (в том числе абсолютный) отбрасывается
                    string file = line.Substring(6).Trim();
                    file = file.Replace('\\', '/');
                    int slash = file.LastIndexOf('/');
                    if (slash >= 0)
                        file = file.Substring(slash + 1);
                    cur.TextureFile = file;
                }
            }
        }

        // имя текстуры для TextureManager (относительно папки Textures), "" если текстуры нет.
        // Сначала берется папка TextureFolder; если файла там нет, он ищется по имени в остальных подпапках Textures
        private string TextureNameOf(LIMB l)
        {
            ModelMaterial m;
            if (!materials.TryGetValue(l.MaterialName, out m) || m.TextureFile.Length == 0)
                return "";

            string name = Path.GetFileNameWithoutExtension(m.TextureFile);
            string cached;
            if (resolvedTextures.TryGetValue(name, out cached))
                return cached;

            string wanted = TextureFolder.Length > 0 ? TextureFolder + "/" + name : name;
            string result = wanted;
            if (TextureManager.FindFile(wanted) == null)
            {
                string found = TextureManager.FindByFileName(name);
                if (found != null)
                {
                    result = found;
                    ModelLog.Write("  texture '" + name + "' не найдена в Textures/" + TextureFolder + ", использован файл Textures/" + found);
                }
                else
                {
                    ModelLog.Write("  texture '" + name + "': файл не найден нигде в папке Textures (нужен " + name + ".dds)");
                }
            }
            resolvedTextures[name] = result;
            return result;
        }

        // ---------------------------------------------------------
        // ПОИСК ФАЙЛА
        // ---------------------------------------------------------

        // ищет файл относительно exe, а также относительно каталога проекта (exe лежит в bin\Debug или bin\Release)
        private static string FindModelFile(string name)
        {
            if (File.Exists(name))
                return Path.GetFullPath(name);

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, name),
                Path.Combine(baseDir, Path.Combine("..", Path.Combine("..", name)))
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                    return Path.GetFullPath(candidates[i]);
            }
            return null;
        }

        // ---------------------------------------------------------
        // ГАБАРИТЫ И ДИСПЛЕЙНЫЕ СПИСКИ
        // ---------------------------------------------------------

        private void ComputeBounds()
        {
            MinX = MinY = MinZ = float.MaxValue;
            MaxX = MaxY = MaxZ = float.MinValue;
            for (int i = 0; i < limbs.Count; i++)
            {
                float[] v = limbs[i].Vert;
                for (int k = 0; k < v.Length; k += 3)
                {
                    if (v[k] < MinX) MinX = v[k];
                    if (v[k] > MaxX) MaxX = v[k];
                    if (v[k + 1] < MinY) MinY = v[k + 1];
                    if (v[k + 1] > MaxY) MaxY = v[k + 1];
                    if (v[k + 2] < MinZ) MinZ = v[k + 2];
                    if (v[k + 2] > MaxZ) MaxZ = v[k + 2];
                }
            }
        }

        // для каждого подобъекта создается дисплейный список с геометрией; текстура привязывается при рисовании
        private void CreateLists()
        {
            for (int l = 0; l < limbs.Count; l++)
            {
                LIMB limb = limbs[l];
                limb.List = Gl.glGenLists(1);
                Gl.glNewList(limb.List, Gl.GL_COMPILE);
                Gl.glBegin(Gl.GL_TRIANGLES);

                for (int i = 0; i < limb.FaceCount; i++)
                {
                    int b = i * 3; // номер первой вершины треугольника

                    // если нормали в файле нет, считаем нормаль по трем вершинам (векторное произведение)
                    if (limb.Norm == null)
                    {
                        float[] v = limb.Vert;
                        float ax = v[(b + 1) * 3] - v[b * 3];
                        float ay = v[(b + 1) * 3 + 1] - v[b * 3 + 1];
                        float az = v[(b + 1) * 3 + 2] - v[b * 3 + 2];
                        float bx = v[(b + 2) * 3] - v[b * 3];
                        float by = v[(b + 2) * 3 + 1] - v[b * 3 + 1];
                        float bz = v[(b + 2) * 3 + 2] - v[b * 3 + 2];
                        Gl.glNormal3f(ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx);
                    }

                    for (int k = 0; k < 3; k++)
                    {
                        int j = b + k;
                        if (limb.Norm != null)
                            Gl.glNormal3f(limb.Norm[j * 3], limb.Norm[j * 3 + 1], limb.Norm[j * 3 + 2]);
                        if (limb.TexVert != null)
                            Gl.glTexCoord2f(limb.TexVert[j * 2], limb.TexVert[j * 2 + 1]);
                        Gl.glVertex3f(limb.Vert[j * 3], limb.Vert[j * 3 + 1], limb.Vert[j * 3 + 2]);
                    }
                }

                Gl.glEnd();
                Gl.glEndList();
            }
        }

        // ---------------------------------------------------------
        // ОТРИСОВКА
        // ---------------------------------------------------------

        /// <summary>Рисует модель в текущей системе координат (положение, поворот и масштаб задает вызывающий код).</summary>
        public void DrawModel()
        {
            if (!isLoad)
                return;

            // сначала непрозрачные подобъекты, затем эффекты (прозрачность требует рисования в конце)
            for (int l = 0; l < limbs.Count; l++)
            {
                if (!IsEffect(limbs[l]))
                    DrawLimb(limbs[l]);
            }

            if (DrawEffects)
            {
                bool any = false;
                for (int l = 0; l < limbs.Count; l++)
                {
                    if (IsEffect(limbs[l]))
                    {
                        if (!any)
                        {
                            BeginEffects();
                            any = true;
                        }
                        DrawEffectLimb(limbs[l]);
                    }
                }
                if (any)
                    EndEffects();
            }

            Textured.End();
        }

        // материалы из папки fx (fx\\fx_wood_fire и т. п.) - эффекты, а не обычные поверхности
        private bool IsEffect(LIMB l)
        {
            return DrawEffects && l.MaterialName.StartsWith("fx", StringComparison.OrdinalIgnoreCase);
        }

        private string TextureFor(LIMB l)
        {
            return ForcedTexture.Length > 0 ? ForcedTexture : TextureNameOf(l);
        }

        private void DrawLimb(LIMB limb)
        {
            string texName = TextureFor(limb);

            if (limb.NeedTexture() && texName.Length > 0)
            {
                Texture tex = TextureManager.Get(texName);
                LogLimb(limb, texName, tex);
                Textured.Begin(tex);
                Textured.Color(ForcedR, ForcedG, ForcedB, false);
            }
            else
            {
                LogLimb(limb, texName, null);
                Textured.End();
                ModelMaterial m;
                if (ForcedTexture.Length > 0)
                    Gl.glColor3f(ForcedR, ForcedG, ForcedB);
                else if (materials.TryGetValue(limb.MaterialName, out m))
                    Gl.glColor3f(m.R, m.G, m.B);
                else
                    Gl.glColor3f(0.7f, 0.7f, 0.7f);
            }

            Gl.glCallList(limb.List);
        }

        // при первом рисовании подобъекта в журнал записывается, какая текстура на него наложена
        private void LogLimb(LIMB limb, string texName, Texture tex)
        {
            if (limb.Logged)
                return;
            limb.Logged = true;

            string head = "  " + limb.Name + " [" + limb.MaterialName + "]: ";
            if (tex == null)
                ModelLog.Write(head + "без текстуры" + (limb.NeedTexture() ? "" : " (в модели нет UV)"));
            else if (tex.IsMissing)
                ModelLog.Write(head + "ТЕКСТУРА НЕ ЗАГРУЖЕНА '" + texName + "': " + TextureManager.LastError);
            else
                ModelLog.Write(head + "текстура " + tex.Path + " (" + tex.Width + "x" + tex.Height + (tex.HasAlpha ? ", есть прозрачность" : "") + ")");
        }

        // эффекты светятся сами: без освещения, со смешиванием цветов и без записи в буфер глубины
        private void BeginEffects()
        {
            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glDepthMask(Gl.GL_FALSE);
        }

        private void EndEffects()
        {
            Gl.glDepthMask(Gl.GL_TRUE);
            Gl.glDisable(Gl.GL_BLEND);
            Gl.glDisable(Gl.GL_ALPHA_TEST);
            Gl.glEnable(Gl.GL_LIGHTING);
            Gl.glColor3f(1f, 1f, 1f);
        }

        private void DrawEffectLimb(LIMB limb)
        {
            string texName = TextureNameOf(limb);
            if (!limb.NeedTexture() || texName.Length == 0)
                return;

            Texture tex = TextureManager.Get(texName);
            LogLimb(limb, texName, tex);
            Textured.Begin(tex);
            Gl.glColor3f(1f, 1f, 1f);

            if (tex != null && tex.HasAlpha && !tex.IsMissing)
            {
                // у текстуры есть прозрачность: обычное смешивание, почти прозрачные пикселы отбрасываются
                Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
                Gl.glEnable(Gl.GL_ALPHA_TEST);
                Gl.glAlphaFunc(Gl.GL_GREATER, 0.02f);
            }
            else
            {
                // прозрачности нет (черный фон): цвета складываются, черный цвет ничего не добавляет
                Gl.glBlendFunc(Gl.GL_ONE, Gl.GL_ONE);
                Gl.glDisable(Gl.GL_ALPHA_TEST);
            }

            Gl.glCallList(limb.List);
        }

        // ---------------------------------------------------------
        // ВЫСОТА ПОВЕРХНОСТИ (для ландшафта: камера идет по рельефу)
        // ---------------------------------------------------------

        /// <summary>
        /// Высота (координата Y в системе координат модели) самой верхней поверхности модели над точкой (x, z).
        /// Возвращает false, если над этой точкой модели нет.
        /// </summary>
        public bool GetHeightAt(float x, float z, out float height)
        {
            height = 0f;
            if (!isLoad)
                return false;
            if (heightGrid == null)
                BuildHeightGrid();

            int cx = (int)Math.Floor((x - heightGridX0) / HeightCell);
            int cz = (int)Math.Floor((z - heightGridZ0) / HeightCell);
            if (cx < 0 || cz < 0 || cx >= heightGridW || cz >= heightGridH)
                return false;

            List<int> cell = heightGrid[cz * heightGridW + cx];
            if (cell == null)
                return false;

            bool found = false;
            float best = float.MinValue;
            for (int k = 0; k < cell.Count; k++)
            {
                LIMB limb = limbs[triLimb[cell[k]]];
                int b = triIndex[cell[k]] * 9; // три вершины по три координаты
                float[] v = limb.Vert;

                float ax = v[b], ay = v[b + 1], az = v[b + 2];
                float bx = v[b + 3], by = v[b + 4], bz = v[b + 5];
                float qx = v[b + 6], qy = v[b + 7], qz = v[b + 8];

                // барицентрические координаты точки в проекции треугольника на плоскость XZ
                float d = (bz - qz) * (ax - qx) + (qx - bx) * (az - qz);
                if (Math.Abs(d) < 1e-9f)
                    continue;
                float l1 = ((bz - qz) * (x - qx) + (qx - bx) * (z - qz)) / d;
                float l2 = ((qz - az) * (x - qx) + (ax - qx) * (z - qz)) / d;
                float l3 = 1f - l1 - l2;
                const float eps = -1e-4f;
                if (l1 < eps || l2 < eps || l3 < eps)
                    continue;

                float y = l1 * ay + l2 * by + l3 * qy;
                if (y > best)
                {
                    best = y;
                    found = true;
                }
            }

            height = best;
            return found;
        }

        // треугольники раскладываются по ячейкам сетки на плане, чтобы не перебирать их все при каждом запросе
        private void BuildHeightGrid()
        {
            heightGridX0 = MinX;
            heightGridZ0 = MinZ;
            heightGridW = (int)((MaxX - MinX) / HeightCell) + 1;
            heightGridH = (int)((MaxZ - MinZ) / HeightCell) + 1;
            heightGrid = new List<int>[heightGridW * heightGridH];
            triLimb.Clear();
            triIndex.Clear();

            for (int l = 0; l < limbs.Count; l++)
            {
                float[] v = limbs[l].Vert;
                for (int i = 0; i < limbs[l].FaceCount; i++)
                {
                    int b = i * 9;
                    float minx = Math.Min(v[b], Math.Min(v[b + 3], v[b + 6]));
                    float maxx = Math.Max(v[b], Math.Max(v[b + 3], v[b + 6]));
                    float minz = Math.Min(v[b + 2], Math.Min(v[b + 5], v[b + 8]));
                    float maxz = Math.Max(v[b + 2], Math.Max(v[b + 5], v[b + 8]));

                    int id = triLimb.Count;
                    triLimb.Add(l);
                    triIndex.Add(i);

                    int c0 = (int)((minx - heightGridX0) / HeightCell);
                    int c1 = (int)((maxx - heightGridX0) / HeightCell);
                    int r0 = (int)((minz - heightGridZ0) / HeightCell);
                    int r1 = (int)((maxz - heightGridZ0) / HeightCell);
                    for (int r = r0; r <= r1 && r < heightGridH; r++)
                    {
                        for (int c = c0; c <= c1 && c < heightGridW; c++)
                        {
                            int k = r * heightGridW + c;
                            if (heightGrid[k] == null)
                                heightGrid[k] = new List<int>();
                            heightGrid[k].Add(id);
                        }
                    }
                }
            }
        }

        /// <summary>Освобождает дисплейные списки (вызывать при активном контексте OpenGL).</summary>
        public void Unload()
        {
            for (int l = 0; l < limbs.Count; l++)
            {
                if (limbs[l].List != 0)
                    Gl.glDeleteLists(limbs[l].List, 1);
            }
            limbs.Clear();
            isLoad = false;
        }
    }
}
