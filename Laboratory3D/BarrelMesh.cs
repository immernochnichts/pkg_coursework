using System;
using System.Collections.Generic;
using Tao.OpenGl;

namespace Laboratory3D
{
    /// <summary>
    /// Сетка бочки (нефтяной баррель): цилиндр с тремя ребрами жесткости, утопленной крышкой
    /// с бортиком и двумя пробками. Все элементы строятся программно.
    /// Существует два состояния сетки: исходная бочка и максимально смятая бочка ("гармошка").
    /// Топология сетки в обоих состояниях одинакова (одинаковые номера вершин и треугольников),
    /// поэтому промежуточное состояние получается линейной интерполяцией положений вершин
    /// с параметром t от 0 (исходная бочка) до 1 (смятая бочка). Крышка и пробки при смятии
    /// смещаются и наклоняются вместе с верхним краем бочки.
    /// </summary>
    public class BarrelMesh
    {
        // количество колец по высоте и вершин в кольце
        public const int Rings = 64;
        public const int Segments = 36;

        // количество вершин в окружности пробки и количество пробок
        private const int BungSegments = 16;
        private const int BungCount = 2;

        // размеры исходной бочки
        public const float Radius = 0.7f;
        public const float Height = 1.6f;

        // ребра жесткости (высота относительно радиуса)
        private const float RibHeight = 0.05f;

        // бортик крышки: глубина утопления крышки и ширина бортика
        private const float RimDepth = 0.06f;
        private const float RimWidth = 0.05f;

        // пробки на крышке: положение центра (x, z), радиус и высота
        private static readonly float[] BungX = { -0.30f, 0.26f };
        private static readonly float[] BungZ = { 0.05f, 0.24f };
        private static readonly float[] BungRadius = { 0.11f, 0.06f };
        private static readonly float[] BungHeight = { 0.045f, 0.03f };

        // параметры смятой бочки
        private const float CrushedHeight = 0.42f;   // высота смятой бочки относительно исходной
        private const int Folds = 5;                 // количество складок гармошки
        private const float FoldAmplitude = 0.19f;   // глубина складок (доля радиуса)
        private const float Bulge = 0.08f;           // общее увеличение радиуса при сжатии
        private const float Lean = 0.10f;            // наклон верхней части (доля радиуса)
        private const float LidTilt = 0.05f;         // разность высот верхнего края при смятии (доля высоты)
        private const float TiltPhase = 0.8f;        // направление наклона (радианы)

        // нумерация вершин: боковая поверхность, кольцо нижней крышки, бортик (4 кольца),
        // кольцо крышки, центры крышек, пробки
        private const int SideVertices = Rings * Segments;
        private const int BottomRingStart = SideVertices;
        private const int RimOuterStart = BottomRingStart + Segments;      // верхний край боковой стенки
        private const int RimInnerStart = RimOuterStart + Segments;        // внутренний край плоской части бортика
        private const int WallTopStart = RimInnerStart + Segments;         // верх внутренней стенки бортика
        private const int WallBottomStart = WallTopStart + Segments;       // низ внутренней стенки бортика
        private const int LidRingStart = WallBottomStart + Segments;       // край крышки
        private const int BottomCenter = LidRingStart + Segments;
        private const int LidCenter = BottomCenter + 1;
        private const int BungStart = LidCenter + 1;
        private const int BungVertices = 3 * BungSegments + 1;            // боковая стенка (2 кольца), кольцо верха, центр верха
        public const int VertexCount = BungStart + BungCount * BungVertices;

        public float[] Positions = new float[VertexCount * 3];
        public float[] Normals = new float[VertexCount * 3];
        public float[] Colors = new float[VertexCount * 3];

        /// <summary>Текстурные координаты (u, v) вершин.</summary>
        public float[] TexCoords = new float[VertexCount * 2];

        // сколько раз текстура повторяется вокруг бочки; v на боковой поверхности меняется от 0 до TilesAlong
        private const float TilesAround = 3f;
        private const float TilesAlong = 1.5f;

        // индексы треугольников (общие для всех состояний бочки)
        private static int[] indices = null;

        public static int[] Indices
        {
            get
            {
                if (indices == null)
                    indices = BuildIndices();
                return indices;
            }
        }

        // ---------------------------------------------------------
        // ТОПОЛОГИЯ
        // ---------------------------------------------------------

        private static int Side(int ring, int segment)
        {
            return ring * Segments + segment;
        }

        // два треугольника ячейки: вершины a, b - одна сторона, c, d - противоположная;
        // порядок выбран так, чтобы нормаль была направлена наружу (для боковой стенки и пробок)
        private static void AddQuad(List<int> list, int a, int b, int c, int d)
        {
            list.Add(a); list.Add(c); list.Add(b);
            list.Add(b); list.Add(c); list.Add(d);
        }

        private static int[] BuildIndices()
        {
            List<int> list = new List<int>();

            // боковая поверхность
            for (int j = 0; j < Rings - 1; j++)
            {
                for (int k = 0; k < Segments; k++)
                {
                    int k1 = (k + 1) % Segments;
                    AddQuad(list, Side(j, k), Side(j, k1), Side(j + 1, k), Side(j + 1, k1));
                }
            }

            for (int k = 0; k < Segments; k++)
            {
                int k1 = (k + 1) % Segments;
                // нижняя крышка (нормаль вниз)
                list.Add(BottomCenter); list.Add(BottomRingStart + k); list.Add(BottomRingStart + k1);
                // плоская часть бортика (нормаль вверх)
                AddQuad(list, RimOuterStart + k, RimOuterStart + k1, RimInnerStart + k, RimInnerStart + k1);
                // внутренняя стенка бортика (нормаль направлена к оси бочки)
                AddQuad(list, WallTopStart + k, WallTopStart + k1, WallBottomStart + k, WallBottomStart + k1);
                // крышка (нормаль вверх)
                list.Add(LidCenter); list.Add(LidRingStart + k1); list.Add(LidRingStart + k);
            }

            // пробки
            for (int b = 0; b < BungCount; b++)
            {
                int start = BungStart + b * BungVertices;
                int bottomRing = start;
                int topRing = start + BungSegments;
                int capRing = start + 2 * BungSegments;
                int capCenter = start + 3 * BungSegments;
                for (int k = 0; k < BungSegments; k++)
                {
                    int k1 = (k + 1) % BungSegments;
                    AddQuad(list, bottomRing + k, bottomRing + k1, topRing + k, topRing + k1);
                    list.Add(capCenter); list.Add(capRing + k1); list.Add(capRing + k);
                }
            }
            return list.ToArray();
        }

        // ---------------------------------------------------------
        // ПРОФИЛЬ И ФОРМЫ
        // ---------------------------------------------------------

        // вклад ребер жесткости в профиль (три ребра: внизу, посередине и вверху)
        private static float RibAmount(float u)
        {
            float sum = 0f;
            float[] ribs = { 0.10f, 0.50f, 0.90f };
            for (int i = 0; i < ribs.Length; i++)
            {
                float x = (u - ribs[i]) / 0.025f;
                sum += (float)Math.Exp(-x * x);
            }
            return sum;
        }

        // радиус исходной бочки на относительной высоте u (от 0 до 1): цилиндр с тремя ребрами
        private static float Profile(float u)
        {
            return Radius * (1f + RibHeight * RibAmount(u));
        }

        // точка бокового кольца j, сегмента k исходной бочки
        private static void IntactPoint(int j, int k, out float x, out float y, out float z)
        {
            float u = (float)j / (Rings - 1);
            double theta = 2.0 * Math.PI * k / Segments;
            float r = Profile(u);
            x = r * (float)Math.Cos(theta);
            y = Height * u;
            z = r * (float)Math.Sin(theta);
        }

        // точка бокового кольца j, сегмента k смятой бочки
        private static void CrushedPoint(int j, int k, out float x, out float y, out float z)
        {
            float u = (float)j / (Rings - 1);
            double theta = 2.0 * Math.PI * k / Segments;
            float cosT = (float)Math.Cos(theta);
            float sinT = (float)Math.Sin(theta);

            // бочка сжата неравномерно: с одной стороны сильнее, поэтому верхняя крышка наклонена
            float heightScale = CrushedHeight + LidTilt * (float)Math.Cos(theta - TiltPhase);
            // складки теснее у верхней части (бочка сминается сверху)
            float g = 1f - (float)Math.Pow(1f - u, 1.5);
            y = Height * heightScale * g;

            // огибающая: у краев бочки форма не меняется
            float env = (float)Math.Pow(Math.Sin(Math.PI * u), 0.7);
            // неравномерный шаг складок
            float uf = u + 0.025f * (float)Math.Sin(4.0 * Math.PI * u + 1.0);
            // складки гармошки (фаза слегка зависит от угла, чтобы складки не были идеальными кольцами)
            float fold = (float)Math.Cos(2.0 * Math.PI * Folds * uf + 0.35 * cosT);
            // неодинаковая глубина складок по окружности
            float amplitude = FoldAmplitude * (1f + 0.35f * (float)Math.Sin(3.0 * theta + 4.0 * u));
            // плавная неровность поверхности
            float noise = 0.6f * (float)Math.Sin(2.0 * theta + 5.0 * u) + 0.4f * (float)Math.Sin(3.0 * theta - 9.0 * u + 1.3);
            float m = 1f + env * (Bulge + amplitude * fold + 0.03f * noise);
            float r = Profile(u) * m;

            // наклон верхней части
            float lean = Lean * Radius * u * u;
            x = r * cosT + lean;
            z = r * sinT;
        }

        /// <summary>
        /// Точка на крышке с координатами (x0, z0) относительно оси бочки и высотой dy над плоскостью крышки.
        /// В исходной бочке плоскость крышки горизонтальна. В смятой бочке она опускается, смещается
        /// и наклоняется вместе с верхним краем (плоскость проходит через верхнее кольцо боковой поверхности).
        /// </summary>
        private static void LidPoint(float x0, float z0, float dy, bool crushed, out float x, out float y, out float z)
        {
            if (!crushed)
            {
                x = x0;
                y = Height - RimDepth + dy;
                z = z0;
            }
            else
            {
                x = x0 + Lean * Radius;
                y = Height * CrushedHeight
                    + LidTilt * Height * ((float)Math.Cos(TiltPhase) * x0 + (float)Math.Sin(TiltPhase) * z0) / Radius
                    - RimDepth + dy;
                z = z0;
            }
        }

        /// <summary>
        /// Высота плоскости крышки на оси бочки (над основанием) при степени деформации t от 0 до 1.
        /// Совпадает с положением центра крышки в сетке, получаемой интерполяцией.
        /// </summary>
        public static float LidHeight(float t)
        {
            return (1f - t) * (Height - RimDepth) + t * (Height * CrushedHeight - RimDepth);
        }

        // ---------------------------------------------------------
        // ЦВЕТА
        // ---------------------------------------------------------

        // цвет боковой поверхности: темно-серый, ребра темнее, с легкой неравномерностью (потертость)
        private static void SideColor(float u, double theta, out float r, out float g, out float b)
        {
            //float rib = Math.Min(1f, RibAmount(u));
            //float streak = 1f + 0.08f * (float)Math.Sin(5.0 * theta + 3.0 * u) + 0.05f * (float)Math.Sin(11.0 * theta - 7.0 * u);
            //r = (0.27f + (0.20f - 0.27f) * rib) * streak;
            //g = (0.28f + (0.21f - 0.28f) * rib) * streak;
            //b = (0.29f + (0.22f - 0.29f) * rib) * streak;

            r = 1f;
            g = 1f;
            b = 1f;
        }

        // ---------------------------------------------------------
        // СОЗДАНИЕ СЕТОК
        // ---------------------------------------------------------

        /// <summary>
        /// Создает сетку бочки: исходную (crushed = false) или максимально смятую (crushed = true).
        /// </summary>
        public static BarrelMesh Create(bool crushed)
        {
            BarrelMesh mesh = new BarrelMesh();

            // боковая поверхность
            for (int j = 0; j < Rings; j++)
            {
                float u = (float)j / (Rings - 1);
                for (int k = 0; k < Segments; k++)
                {
                    double theta = 2.0 * Math.PI * k / Segments;
                    float cr, cg, cb;
                    SideColor(u, theta, out cr, out cg, out cb);
                    float x, y, z;
                    if (crushed)
                        CrushedPoint(j, k, out x, out y, out z);
                    else
                        IntactPoint(j, k, out x, out y, out z);
                    mesh.SetVertex(Side(j, k), x, y, z, cr, cg, cb);
                }
            }

            // кольцо нижней крышки и верхний край бортика повторяют положение крайних колец боковой поверхности,
            // но являются отдельными вершинами, чтобы ребра оставались четкими
            for (int k = 0; k < Segments; k++)
            {
                mesh.CopyVertex(BottomRingStart + k, Side(0, k), 0.30f, 0.31f, 0.32f);
                mesh.CopyVertex(RimOuterStart + k, Side(Rings - 1, k), 0.34f, 0.35f, 0.36f);
            }

            // внутренние кольца бортика и крышки
            float rho = Radius - RimWidth;
            for (int k = 0; k < Segments; k++)
            {
                double theta = 2.0 * Math.PI * k / Segments;
                float x0 = rho * (float)Math.Cos(theta);
                float z0 = rho * (float)Math.Sin(theta);
                float x, y, z;

                LidPoint(x0, z0, RimDepth, crushed, out x, out y, out z);
                mesh.SetVertex(RimInnerStart + k, x, y, z, 0.34f, 0.35f, 0.36f);
                mesh.SetVertex(WallTopStart + k, x, y, z, 0.22f, 0.23f, 0.24f);

                LidPoint(x0, z0, 0f, crushed, out x, out y, out z);
                mesh.SetVertex(WallBottomStart + k, x, y, z, 0.22f, 0.23f, 0.24f);
                mesh.SetVertex(LidRingStart + k, x, y, z, 0.30f, 0.31f, 0.32f);
            }

            // центры крышек
            float cx, cy, cz;
            mesh.SetVertex(BottomCenter, 0f, 0f, 0f, 0.30f, 0.31f, 0.32f);
            LidPoint(0f, 0f, 0f, crushed, out cx, out cy, out cz);
            mesh.SetVertex(LidCenter, cx, cy, cz, 0.30f, 0.31f, 0.32f);

            // пробки: боковая стенка (нижнее и верхнее кольца), кольцо верха и центр верха
            for (int b = 0; b < BungCount; b++)
            {
                int start = BungStart + b * BungVertices;
                for (int k = 0; k < BungSegments; k++)
                {
                    double phi = 2.0 * Math.PI * k / BungSegments;
                    float px = BungX[b] + BungRadius[b] * (float)Math.Cos(phi);
                    float pz = BungZ[b] + BungRadius[b] * (float)Math.Sin(phi);
                    float x, y, z;

                    LidPoint(px, pz, 0f, crushed, out x, out y, out z);
                    mesh.SetVertex(start + k, x, y, z, 0.35f, 0.35f, 0.37f);

                    LidPoint(px, pz, BungHeight[b], crushed, out x, out y, out z);
                    mesh.SetVertex(start + BungSegments + k, x, y, z, 0.35f, 0.35f, 0.37f);
                    mesh.SetVertex(start + 2 * BungSegments + k, x, y, z, 0.13f, 0.13f, 0.14f);
                }
                LidPoint(BungX[b], BungZ[b], BungHeight[b], crushed, out cx, out cy, out cz);
                mesh.SetVertex(start + 3 * BungSegments, cx, cy, cz, 0.13f, 0.13f, 0.14f);
            }

            mesh.ComputeNormals();
            mesh.ComputeTexCoords();
            return mesh;
        }

        private void SetVertex(int index, float x, float y, float z, float r, float g, float b)
        {
            Positions[index * 3] = x;
            Positions[index * 3 + 1] = y;
            Positions[index * 3 + 2] = z;
            Colors[index * 3] = r;
            Colors[index * 3 + 1] = g;
            Colors[index * 3 + 2] = b;
        }

        // текстурные координаты: боковая поверхность - цилиндрическая развертка, остальное - проекция на плоскость XZ
        private void ComputeTexCoords()
        {
            for (int v = 0; v < VertexCount; v++)
            {
                float u = (Positions[v * 3] / Radius * 0.5f + 0.5f) * 0.95f;
                float w = (Positions[v * 3 + 2] / Radius * 0.5f + 0.5f) * 0.95f;
                TexCoords[v * 2] = u;
                TexCoords[v * 2 + 1] = w;
            }
            for (int j = 0; j < Rings; j++)
            {
                for (int k = 0; k < Segments; k++)
                {
                    int v = Side(j, k);
                    TexCoords[v * 2] = (float)k / Segments * TilesAround;
                    TexCoords[v * 2 + 1] = (float)j / (Rings - 1) * TilesAlong;
                }
            }
        }

        // вершина с положением другой вершины и заданным цветом
        private void CopyVertex(int index, int source, float r, float g, float b)
        {
            SetVertex(index, Positions[source * 3], Positions[source * 3 + 1], Positions[source * 3 + 2], r, g, b);
        }

        // ---------------------------------------------------------
        // ДЕФОРМАЦИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Устанавливает форму этой бочки как промежуточное состояние между исходной
        /// и смятой бочкой: вершина = исходная + t * (смятая - исходная).
        /// </summary>
        public void Morph(BarrelMesh intact, BarrelMesh crushed, float t)
        {
            if (t < 0f)
                t = 0f;
            if (t > 1f)
                t = 1f;
            for (int i = 0; i < Positions.Length; i++)
            {
                Positions[i] = intact.Positions[i] + t * (crushed.Positions[i] - intact.Positions[i]);
            }
            // цвета и текстурные координаты не меняются
            Array.Copy(intact.Colors, Colors, Colors.Length);
            Array.Copy(intact.TexCoords, TexCoords, TexCoords.Length);
            ComputeNormals();
        }

        // вычисление нормалей: нормали граней, взвешенные по площади, суммируются в вершинах
        public void ComputeNormals()
        {
            Array.Clear(Normals, 0, Normals.Length);
            int[] idx = Indices;
            for (int i = 0; i < idx.Length; i += 3)
            {
                int a = idx[i] * 3;
                int b = idx[i + 1] * 3;
                int c = idx[i + 2] * 3;
                float ux = Positions[b] - Positions[a];
                float uy = Positions[b + 1] - Positions[a + 1];
                float uz = Positions[b + 2] - Positions[a + 2];
                float vx = Positions[c] - Positions[a];
                float vy = Positions[c + 1] - Positions[a + 1];
                float vz = Positions[c + 2] - Positions[a + 2];
                float nx = uy * vz - uz * vy;
                float ny = uz * vx - ux * vz;
                float nz = ux * vy - uy * vx;
                AddNormal(a, nx, ny, nz);
                AddNormal(b, nx, ny, nz);
                AddNormal(c, nx, ny, nz);
            }
            for (int i = 0; i < Normals.Length; i += 3)
            {
                float len = (float)Math.Sqrt(Normals[i] * Normals[i] + Normals[i + 1] * Normals[i + 1] + Normals[i + 2] * Normals[i + 2]);
                if (len > 1e-8f)
                {
                    Normals[i] /= len;
                    Normals[i + 1] /= len;
                    Normals[i + 2] /= len;
                }
            }
        }

        private void AddNormal(int index, float nx, float ny, float nz)
        {
            Normals[index] += nx;
            Normals[index + 1] += ny;
            Normals[index + 2] += nz;
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Рисует бочку: основание лежит на плоскости y = 0, ось направлена вдоль оси Y.
        /// </summary>
        public void Draw()
        {
            int[] idx = Indices;
            Gl.glBegin(Gl.GL_TRIANGLES);
            float[] u = new float[3];
            for (int i = 0; i < idx.Length; i += 3)
            {
                // шов развертки: у треугольника, пересекающего шов, к малым u прибавляется период повторения
                for (int c = 0; c < 3; c++)
                    u[c] = TexCoords[idx[i + c] * 2];
                float min = Math.Min(u[0], Math.Min(u[1], u[2]));
                float max = Math.Max(u[0], Math.Max(u[1], u[2]));
                if (max - min > TilesAround / 2f)
                {
                    for (int c = 0; c < 3; c++)
                        if (u[c] < TilesAround / 2f)
                            u[c] += TilesAround;
                }

                for (int c = 0; c < 3; c++)
                {
                    int vi = idx[i + c];
                    int v = vi * 3;
                    Gl.glColor3f(Colors[v], Colors[v + 1], Colors[v + 2]);
                    Gl.glNormal3f(Normals[v], Normals[v + 1], Normals[v + 2]);
                    Gl.glTexCoord2f(u[c], TexCoords[vi * 2 + 1]);
                    Gl.glVertex3f(Positions[v], Positions[v + 1], Positions[v + 2]);
                }
            }
            Gl.glEnd();
        }
    }
}
