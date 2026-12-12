using System;
using System.Collections.Generic;
using Tao.OpenGl;
using StalkerOutOfPrimitives.Gfx;

namespace Stalker3D
{
    /// <summary>
    /// Набор полых стен здания: прямые стены с оконными и дверными проемами, внутренней отделкой,
    /// рамами окон, перемычками и подоконниками, а также прямоугольными препятствиями для столкновений.
    /// Стена собирается из параллелепипедов вокруг проемов, поэтому окна и двери настоящие:
    /// через дверь можно пройти, в окно можно заглянуть. Текстурные координаты вычисляются по мировым координатам,
    /// и рисунок продолжается на соседних блоках без разрывов.
    /// Класс не привязывает текстуры: перед каждой функцией отрисовки вызывающий код выбирает текстуру и цвет.
    /// </summary>
    public class HollowWalls
    {
        public const float Thickness = 0.4f;      // толщина стены
        public const float Lining = 0.05f;        // толщина внутренней отделки

        public const float WindowWidth = 1.2f;
        public const float WindowBottom = 0.95f;
        public const float WindowTop = 2.35f;
        public const float DoorHeight = 2.1f;

        /// <summary>Проем в стене (окно или дверь).</summary>
        public class Opening
        {
            public float S0, S1;     // границы проема вдоль стены
            public float Yb, Yt;     // нижняя и верхняя границы по высоте

            public bool IsDoor
            {
                get { return Yb <= 0.001f; }
            }
        }

        // кусок стены между проемами
        internal class Segment
        {
            public float A0, A1, Y0, Y1;

            public Segment(float a0, float a1, float y0, float y1)
            {
                A0 = a0;
                A1 = a1;
                Y0 = y0;
                Y1 = y1;
            }
        }

        /// <summary>
        /// Стена. AlongX = true: стена идет вдоль оси X (z = Fixed), иначе вдоль оси Z (x = Fixed).
        /// Fixed - координата средней линии стены, A0..A1 - протяженность, Height - высота.
        /// LineMinus / LinePlus - внутренняя отделка со стороны меньших / больших координат.
        /// TrimStart / TrimEnd - на сколько отделка укорочена с концов (чтобы она не выходила на внешнюю грань соседней стены).
        /// </summary>
        public class WallDef
        {
            public bool AlongX;
            public float Fixed;
            public float A0, A1;
            public float Height;
            public bool LineMinus, LinePlus;
            public float TrimStart, TrimEnd;
            public List<Opening> Openings = new List<Opening>();
            internal List<Segment> Segments = new List<Segment>();
        }

        private List<WallDef> walls = new List<WallDef>();

        public WallDef AddWall(bool alongX, float fixedCoord, float a0, float a1, float height,
            bool lineMinus, bool linePlus, float trimStart, float trimEnd)
        {
            WallDef w = new WallDef();
            w.AlongX = alongX;
            w.Fixed = fixedCoord;
            w.A0 = a0;
            w.A1 = a1;
            w.Height = height;
            w.LineMinus = lineMinus;
            w.LinePlus = linePlus;
            w.TrimStart = trimStart;
            w.TrimEnd = trimEnd;
            walls.Add(w);
            return w;
        }

        public void AddWindow(WallDef w, float center)
        {
            Opening o = new Opening();
            o.S0 = center - WindowWidth / 2f;
            o.S1 = center + WindowWidth / 2f;
            o.Yb = WindowBottom;
            o.Yt = WindowTop;
            w.Openings.Add(o);
        }

        public void AddDoor(WallDef w, float center, float width)
        {
            Opening o = new Opening();
            o.S0 = center - width / 2f;
            o.S1 = center + width / 2f;
            o.Yb = 0f;
            o.Yt = DoorHeight;
            w.Openings.Add(o);
        }

        /// <summary>Разбивает стены на блоки; вызывается один раз после добавления всех стен и проемов.</summary>
        public void Finish()
        {
            foreach (WallDef w in walls)
            {
                w.Openings.Sort(delegate(Opening a, Opening b) { return a.S0.CompareTo(b.S0); });
                w.Segments.Clear();
                float pos = w.A0;
                foreach (Opening o in w.Openings)
                {
                    if (o.S0 > pos)
                        w.Segments.Add(new Segment(pos, o.S0, 0f, w.Height));
                    if (o.Yb > 0.001f)
                        w.Segments.Add(new Segment(o.S0, o.S1, 0f, o.Yb));
                    if (o.Yt < w.Height - 0.001f)
                        w.Segments.Add(new Segment(o.S0, o.S1, o.Yt, w.Height));
                    pos = o.S1;
                }
                if (pos < w.A1)
                    w.Segments.Add(new Segment(pos, w.A1, 0f, w.Height));
            }
        }

        // ---------------------------------------------------------
        // СТОЛКНОВЕНИЯ
        // ---------------------------------------------------------

        /// <summary>Добавляет стены в список препятствий; проходимы только дверные проемы (окна расположены выше пола).</summary>
        public void AddObstacles(List<Obstacle> list)
        {
            float reach = Thickness / 2f + Lining;
            foreach (WallDef w in walls)
            {
                float pos = w.A0;
                foreach (Opening o in w.Openings)
                {
                    if (!o.IsDoor)
                        continue;
                    if (o.S0 > pos)
                        list.Add(MakeObstacle(w, pos, o.S0, reach));
                    pos = o.S1;
                }
                if (pos < w.A1)
                    list.Add(MakeObstacle(w, pos, w.A1, reach));
            }
        }

        private static Obstacle MakeObstacle(WallDef w, float a0, float a1, float reach)
        {
            if (w.AlongX)
                return new Obstacle(a0, w.Fixed - reach, a1, w.Fixed + reach);
            return new Obstacle(w.Fixed - reach, a0, w.Fixed + reach, a1);
        }

        // ---------------------------------------------------------
        // ОТРИСОВКА (текстуру и цвет выбирает вызывающий код)
        // ---------------------------------------------------------

        /// <summary>Наружные (несущие) блоки стен на всю толщину.</summary>
        public void DrawOuter(float tu, float tv)
        {
            float half = Thickness / 2f;
            foreach (WallDef w in walls)
            {
                foreach (Segment s in w.Segments)
                    WallBox(w, s.A0, s.A1, s.Y0, s.Y1, w.Fixed - half, w.Fixed + half, tu, tv);
            }
        }

        /// <summary>Внутренняя отделка стен (тонкие блоки на внутренних гранях).</summary>
        public void DrawLining(float tu, float tv)
        {
            float half = Thickness / 2f;
            foreach (WallDef w in walls)
            {
                foreach (Segment s in w.Segments)
                {
                    float a0 = Math.Max(s.A0, w.A0 + w.TrimStart);
                    float a1 = Math.Min(s.A1, w.A1 - w.TrimEnd);
                    if (a1 <= a0)
                        continue;
                    if (w.LineMinus)
                        WallBox(w, a0, a1, s.Y0, s.Y1, w.Fixed - half - Lining, w.Fixed - half, tu, tv);
                    if (w.LinePlus)
                        WallBox(w, a0, a1, s.Y0, s.Y1, w.Fixed + half, w.Fixed + half + Lining, tu, tv);
                }
            }
        }

        /// <summary>Накладки на наружной грани: перемычки над окнами и дверями, подоконники.</summary>
        public void DrawDressings()
        {
            foreach (WallDef w in walls)
            {
                int outward = OutwardSign(w);
                if (outward == 0)
                    continue;
                float face = w.Fixed + outward * Thickness / 2f;
                foreach (Opening o in w.Openings)
                {
                    if (o.IsDoor)
                    {
                        PlateBox(w, o.S0 - 0.2f, o.S1 + 0.2f, o.Yt, o.Yt + 0.22f, face, outward * 0.07f);
                    }
                    else
                    {
                        PlateBox(w, o.S0 - 0.25f, o.S1 + 0.25f, o.Yt, o.Yt + 0.2f, face, outward * 0.07f);
                        PlateBox(w, o.S0 - 0.15f, o.S1 + 0.15f, o.Yb - 0.1f, o.Yb, face, outward * 0.14f);
                    }
                }
            }
        }

        /// <summary>Рамы окон: коробка по краям проема, вертикальный импост и поперечная перекладина.</summary>
        public void DrawWindowFrames()
        {
            foreach (WallDef w in walls)
            {
                if (OutwardSign(w) == 0)
                    continue;
                foreach (Opening o in w.Openings)
                {
                    if (!o.IsDoor)
                        DrawWindowFrame(w, o);
                }
            }
        }

        // отступ 0.01 м от краев проема исключает совпадение поверхностей рамы и стены
        private static void DrawWindowFrame(WallDef w, Opening o)
        {
            float c = (o.S0 + o.S1) / 2f;
            float hw = (o.S1 - o.S0) / 2f;
            float p0 = w.Fixed - 0.04f;
            float p1 = w.Fixed + 0.04f;
            float yb = o.Yb;
            float yt = o.Yt;
            float mid = (yb + yt) / 2f + 0.2f;

            WallBox(w, c - hw + 0.01f, c - hw + 0.08f, yb + 0.01f, yt - 0.01f, p0, p1, 1f, 1f);
            WallBox(w, c + hw - 0.08f, c + hw - 0.01f, yb + 0.01f, yt - 0.01f, p0, p1, 1f, 1f);
            WallBox(w, c - hw + 0.08f, c + hw - 0.08f, yb + 0.01f, yb + 0.08f, p0, p1, 1f, 1f);
            WallBox(w, c - hw + 0.08f, c + hw - 0.08f, yt - 0.08f, yt - 0.01f, p0, p1, 1f, 1f);
            WallBox(w, c - 0.03f, c + 0.03f, yb + 0.08f, yt - 0.08f, p0, p1, 1f, 1f);
            WallBox(w, c - hw + 0.08f, c - 0.03f, mid - 0.03f, mid + 0.03f, p0, p1, 1f, 1f);
            WallBox(w, c + 0.03f, c + hw - 0.08f, mid - 0.03f, mid + 0.03f, p0, p1, 1f, 1f);
        }

        // ---------------------------------------------------------
        // ВСПОМОГАТЕЛЬНЫЕ ФУНКЦИИ
        // ---------------------------------------------------------

        // сторона наружной стены: +1 - наружу в сторону больших координат, -1 - меньших, 0 - внутренняя перегородка
        public static int OutwardSign(WallDef w)
        {
            if (w.LineMinus && w.LinePlus)
                return 0;
            if (w.LineMinus)
                return 1;
            if (w.LinePlus)
                return -1;
            return 0;
        }

        // блок стены: вдоль стены от a0 до a1, по высоте от y0 до y1, поперек от p0 до p1 (мировые координаты)
        private static void WallBox(WallDef w, float a0, float a1, float y0, float y1, float p0, float p1, float tu, float tv)
        {
            if (w.AlongX)
                WorldBox(a0, y0, p0, a1, y1, p1, tu, tv);
            else
                WorldBox(p0, y0, a0, p1, y1, a1, tu, tv);
        }

        // накладка на наружную грань стены (face - координата грани, depth - толщина со знаком в сторону наружу)
        private static void PlateBox(WallDef w, float a0, float a1, float y0, float y1, float face, float depth)
        {
            float p0 = Math.Min(face, face + depth);
            float p1 = Math.Max(face, face + depth);
            WallBox(w, a0, a1, y0, y1, p0, p1, 0.5f, 0.5f);
        }

        /// <summary>
        /// Параллелепипед по мировым координатам. Текстурные координаты равны координатам вершин, умноженным на tu
        /// (по горизонтали) и tv (по вертикали), поэтому соседние блоки продолжают друг друга без швов.
        /// </summary>
        public static void WorldBox(float x0, float y0, float z0, float x1, float y1, float z1, float tu, float tv)
        {
            Gl.glBegin(Gl.GL_QUADS);

            Gl.glNormal3f(0f, 0f, 1f);
            Vtx(x0 * tu, y0 * tv, x0, y0, z1);
            Vtx(x1 * tu, y0 * tv, x1, y0, z1);
            Vtx(x1 * tu, y1 * tv, x1, y1, z1);
            Vtx(x0 * tu, y1 * tv, x0, y1, z1);

            Gl.glNormal3f(0f, 0f, -1f);
            Vtx(x1 * tu, y0 * tv, x1, y0, z0);
            Vtx(x0 * tu, y0 * tv, x0, y0, z0);
            Vtx(x0 * tu, y1 * tv, x0, y1, z0);
            Vtx(x1 * tu, y1 * tv, x1, y1, z0);

            Gl.glNormal3f(1f, 0f, 0f);
            Vtx(z1 * tu, y0 * tv, x1, y0, z1);
            Vtx(z0 * tu, y0 * tv, x1, y0, z0);
            Vtx(z0 * tu, y1 * tv, x1, y1, z0);
            Vtx(z1 * tu, y1 * tv, x1, y1, z1);

            Gl.glNormal3f(-1f, 0f, 0f);
            Vtx(z0 * tu, y0 * tv, x0, y0, z0);
            Vtx(z1 * tu, y0 * tv, x0, y0, z1);
            Vtx(z1 * tu, y1 * tv, x0, y1, z1);
            Vtx(z0 * tu, y1 * tv, x0, y1, z0);

            Gl.glNormal3f(0f, 1f, 0f);
            Vtx(x0 * tu, z1 * tu, x0, y1, z1);
            Vtx(x1 * tu, z1 * tu, x1, y1, z1);
            Vtx(x1 * tu, z0 * tu, x1, y1, z0);
            Vtx(x0 * tu, z0 * tu, x0, y1, z0);

            Gl.glNormal3f(0f, -1f, 0f);
            Vtx(x0 * tu, z0 * tu, x0, y0, z0);
            Vtx(x1 * tu, z0 * tu, x1, y0, z0);
            Vtx(x1 * tu, z1 * tu, x1, y0, z1);
            Vtx(x0 * tu, z1 * tu, x0, y0, z1);

            Gl.glEnd();
        }

        private static void Vtx(float u, float v, float x, float y, float z)
        {
            Gl.glTexCoord2f(u, v);
            Gl.glVertex3f(x, y, z);
        }
    }
}
