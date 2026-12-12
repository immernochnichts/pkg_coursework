using System;
using System.Collections.Generic;
using Tao.OpenGl;
using StalkerOutOfPrimitives;
using StalkerOutOfPrimitives.Gfx;

namespace Stalker3D
{
    /// <summary>
    /// Красное кирпичное здание блокпоста. Здание полое: у него есть пол, потолок, внутренние перегородки,
    /// настоящие оконные и дверные проемы, в здание можно зайти и заглянуть в окна.
    ///
    /// Форма (вид сверху, ось X вправо, ось Z к наблюдателю на юге):
    ///   - основной одноэтажный объем с двускатной ржавой крышей и дощатым фронтоном (x от -22 до -8, z от 7 до 15);
    ///   - позади него (к северу) двухэтажная высокая часть с плоской крышей (x от -22 до -15, z от 1 до 7);
    ///   - рядом с высокой частью низкая пристройка с плоской крышей и парапетом (x от -15 до -8, z от 1 до 7);
    ///   - на восточном торце крыльцо с навесом и дверью, обращенное к площадке.
    /// Окна второго этажа не строятся: верхняя часть высокой части сплошная.
    ///
    /// Стены собираются из параллелепипедов вокруг проемов. Текстурные координаты вычисляются по мировым координатам,
    /// поэтому кладка продолжается на соседних блоках без разрывов.
    /// </summary>
    public class BrickBuilding
    {
        // ---------------------------------------------------------
        // РАЗМЕРЫ (метры)
        // ---------------------------------------------------------

        private const float WallThickness = 0.4f;   // толщина кирпичной стены
        private const float Lining = 0.05f;         // толщина внутренней отделки
        private const float Height = 3.5f;          // высота этажа (до верха стен)
        private const float FloorY = 0.05f;         // уровень пола
        private const float SlabThickness = 0.25f;  // толщина плоской крыши пристройки
        private const float Parapet = 0.45f;        // высота парапета

        // внешние границы здания
        private const float X0 = -22f;
        private const float X1 = -8f;
        private const float Z0 = 1f;
        private const float Z1 = 15f;

        // перегородки: между основным объемом и северной частью (по Z) и между высокой частью и пристройкой (по X)
        private const float PartitionZ = 7f;
        private const float PartitionX = -15f;

        // оконный проем
        private const float WindowWidth = 1.2f;
        private const float WindowBottom = 0.95f;
        private const float WindowTop = 2.35f;

        // дверной проем
        private const float DoorWidth = 1.3f;
        private const float DoorHeight = 2.1f;

        // внешняя дверь на восточном торце
        private const float EntranceZ = 11f;

        // ---------------------------------------------------------

        private class Opening
        {
            public float S0, S1;     // границы проема вдоль стены
            public float Yb, Yt;     // нижняя и верхняя границы по высоте

            public bool IsDoor
            {
                get { return Yb <= 0.001f; }
            }
        }

        // кусок стены между проемами: вдоль стены от A0 до A1, по высоте от Y0 до Y1
        private class Segment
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

        // стена: AlongX = true - вдоль оси X (z = Fixed), иначе вдоль оси Z (x = Fixed)
        private class WallDef
        {
            public bool AlongX;
            public float Fixed;
            public float A0, A1;
            public bool LineMinus;   // внутренняя отделка со стороны меньших координат
            public bool LinePlus;    // внутренняя отделка со стороны больших координат
            public List<Opening> Openings = new List<Opening>();
            public List<Segment> Segments = new List<Segment>();
        }

        private List<WallDef> walls = new List<WallDef>();

        public BrickBuilding()
        {
            float half = WallThickness / 2f;

            // внешние стены (север и юг идут по всей длине, запад и восток - между ними)
            WallDef south = AddWall(true, Z1 - half, X0, X1, false, false);
            south.LineMinus = true;
            AddWindow(south, -18.5f);
            AddWindow(south, -12.5f);

            WallDef north = AddWall(true, Z0 + half, X0, X1, false, false);
            north.LinePlus = true;
            AddWindow(north, -18.5f);
            AddWindow(north, -11.5f);

            WallDef west = AddWall(false, X0 + half, Z0 + WallThickness, Z1 - WallThickness, false, false);
            west.LinePlus = true;
            AddWindow(west, 4f);
            AddWindow(west, 11f);

            WallDef east = AddWall(false, X1 - half, Z0 + WallThickness, Z1 - WallThickness, false, false);
            east.LineMinus = true;
            AddWindow(east, 4f);
            AddDoor(east, EntranceZ);

            // внутренние перегородки (отделка с обеих сторон)
            WallDef partZ = AddWall(true, PartitionZ, X0 + WallThickness, X1 - WallThickness, true, true);
            AddDoor(partZ, -19f);
            AddDoor(partZ, -11.5f);

            WallDef partX = AddWall(false, PartitionX, Z0 + WallThickness, PartitionZ - half, true, true);
            AddDoor(partX, 4f);

            foreach (WallDef w in walls)
                BuildSegments(w);
        }

        private WallDef AddWall(bool alongX, float fixedCoord, float a0, float a1, bool lineMinus, bool linePlus)
        {
            WallDef w = new WallDef();
            w.AlongX = alongX;
            w.Fixed = fixedCoord;
            w.A0 = a0;
            w.A1 = a1;
            w.LineMinus = lineMinus;
            w.LinePlus = linePlus;
            walls.Add(w);
            return w;
        }

        private void AddWindow(WallDef w, float center)
        {
            Opening o = new Opening();
            o.S0 = center - WindowWidth / 2f;
            o.S1 = center + WindowWidth / 2f;
            o.Yb = WindowBottom;
            o.Yt = WindowTop;
            w.Openings.Add(o);
        }

        private void AddDoor(WallDef w, float center)
        {
            Opening o = new Opening();
            o.S0 = center - DoorWidth / 2f;
            o.S1 = center + DoorWidth / 2f;
            o.Yb = 0f;
            o.Yt = DoorHeight;
            w.Openings.Add(o);
        }

        // разбиение стены на блоки: простенки между проемами, участки под окнами и над проемами
        private static void BuildSegments(WallDef w)
        {
            w.Openings.Sort(delegate(Opening a, Opening b) { return a.S0.CompareTo(b.S0); });
            float pos = w.A0;
            foreach (Opening o in w.Openings)
            {
                if (o.S0 > pos)
                    w.Segments.Add(new Segment(pos, o.S0, 0f, Height));
                if (o.Yb > 0.001f)
                    w.Segments.Add(new Segment(o.S0, o.S1, 0f, o.Yb));
                if (o.Yt < Height - 0.001f)
                    w.Segments.Add(new Segment(o.S0, o.S1, o.Yt, Height));
                pos = o.S1;
            }
            if (pos < w.A1)
                w.Segments.Add(new Segment(pos, w.A1, 0f, Height));
        }

        // ---------------------------------------------------------
        // СТОЛКНОВЕНИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Добавляет в список препятствий стены здания. Проходимы только дверные проемы:
        /// окна находятся выше пола, и через них пройти нельзя.
        /// </summary>
        public void AddObstacles(List<Obstacle> list)
        {
            float reach = WallThickness / 2f + Lining;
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

            // стойки навеса над крыльцом
            list.Add(new Obstacle(-5.85f, 9.85f, -5.65f, 10.05f));
            list.Add(new Obstacle(-5.85f, 11.95f, -5.65f, 12.15f));
        }

        private static Obstacle MakeObstacle(WallDef w, float a0, float a1, float reach)
        {
            if (w.AlongX)
                return new Obstacle(a0, w.Fixed - reach, a1, w.Fixed + reach);
            return new Obstacle(w.Fixed - reach, a0, w.Fixed + reach, a1);
        }

        // ---------------------------------------------------------
        // ОТРИСОВКА
        // ---------------------------------------------------------

        public void Draw()
        {
            DrawBrick();
            DrawInterior();
            DrawConcrete();
            DrawWood();
            DrawRoofs();
            Textured.End();
        }

        // кирпичные стены, верхняя часть высокого блока и парапеты
        private void DrawBrick()
        {
            Textured.Begin(GameTextures.ZoneBrick);
            Textured.Color(0.60f, 0.32f, 0.25f, false);

            float half = WallThickness / 2f;
            foreach (WallDef w in walls)
            {
                foreach (Segment s in w.Segments)
                    WallBox(w, s.A0, s.A1, s.Y0, s.Y1, w.Fixed - half, w.Fixed + half, 1f, 1f);
            }

            // второй этаж высокой части: сплошной объем без окон
            WorldBox(X0, Height, Z0, PartitionX, 2f * Height, PartitionZ, 1f, 1f);

            // парапеты плоской крыши пристройки (восточный и северный)
            float roofTop = Height + SlabThickness;
            WorldBox(X1 - WallThickness, roofTop, Z0 + WallThickness, X1, roofTop + Parapet, PartitionZ, 1f, 1f);
            WorldBox(PartitionX, roofTop, Z0, X1, roofTop + Parapet, Z0 + WallThickness, 1f, 1f);
        }

        // внутренняя отделка стен, пол и потолок
        private void DrawInterior()
        {
            // отделка: окрашенная штукатурка (внизу зеленая полоса, выше бежевая), внутри затемнена
            Textured.Begin(GameTextures.ZonePaint);
            Textured.Color(0.70f, 0.68f, 0.62f, true);

            float half = WallThickness / 2f;
            foreach (WallDef w in walls)
            {
                // северная и южная стены идут по всей длине здания: отделку с концов укорачиваем на толщину стены,
                // чтобы она не выходила на наружную грань западной и восточной стен
                float trim = (w.AlongX && Math.Abs(w.A0 - X0) < 0.01f && Math.Abs(w.A1 - X1) < 0.01f) ? WallThickness : 0f;
                foreach (Segment s in w.Segments)
                {
                    float a0 = Math.Max(s.A0, w.A0 + trim);
                    float a1 = Math.Min(s.A1, w.A1 - trim);
                    if (a1 <= a0)
                        continue;
                    if (w.LineMinus)
                        WallBox(w, a0, a1, s.Y0, s.Y1, w.Fixed - half - Lining, w.Fixed - half, 0.4f, 0.2857f);
                    if (w.LinePlus)
                        WallBox(w, a0, a1, s.Y0, s.Y1, w.Fixed + half, w.Fixed + half + Lining, 0.4f, 0.2857f);
                }
            }

            // пол: паркет
            float fx0 = X0 + WallThickness;
            float fx1 = X1 - WallThickness;
            float fz0 = Z0 + WallThickness;
            float fz1 = Z1 - WallThickness;
            Textured.Begin(GameTextures.ZoneParquet);
            Textured.Color(0.60f, 0.55f, 0.50f, true);
            Textured.FloorQuad(fx0, fz0, fx1, fz1, FloorY, 0.4f);

            // потолок: чуть ниже перекрытия, чтобы поверхности не совпадали
            Textured.Begin(GameTextures.ZoneStucco);
            Textured.Color(0.55f, 0.55f, 0.52f, true);
            float cy = Height - 0.03f;
            float u = (fx1 - fx0) * 0.3f;
            float v = (fz1 - fz0) * 0.3f;
            Gl.glNormal3f(0f, -1f, 0f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(fx0, cy, fz0);
            Gl.glTexCoord2f(u, 0f); Gl.glVertex3f(fx1, cy, fz0);
            Gl.glTexCoord2f(u, v); Gl.glVertex3f(fx1, cy, fz1);
            Gl.glTexCoord2f(0f, v); Gl.glVertex3f(fx0, cy, fz1);
            Gl.glEnd();
        }

        // бетонные детали: цоколь, перемычки, подоконники, плита и шапка крыши, крыльцо
        private void DrawConcrete()
        {
            Textured.Begin(GameTextures.ZonePost);

            // цоколь (темный), на восточном торце прерывается у двери
            Textured.Color(0.22f, 0.22f, 0.24f, true);
            float d = 0.04f;
            float ent0 = EntranceZ - DoorWidth / 2f;
            float ent1 = EntranceZ + DoorWidth / 2f;
            WorldBox(X0 - d, 0f, Z1, X1 + d, 0.5f, Z1 + d, 1f, 1f);
            WorldBox(X0 - d, 0f, Z0 - d, X1 + d, 0.5f, Z0, 1f, 1f);
            WorldBox(X0 - d, 0f, Z0, X0, 0.5f, Z1, 1f, 1f);
            WorldBox(X1, 0f, Z0, X1 + d, 0.5f, ent0, 1f, 1f);
            WorldBox(X1, 0f, ent1, X1 + d, 0.5f, Z1, 1f, 1f);

            // плита плоской крыши пристройки и шапка высокой части
            Textured.Color(0.62f, 0.62f, 0.60f, true);
            WorldBox(PartitionX, Height, Z0, X1, Height + SlabThickness, PartitionZ, 0.5f, 0.5f);
            WorldBox(X0 - 0.15f, 2f * Height, Z0 - 0.15f, PartitionX + 0.15f, 2f * Height + 0.2f, PartitionZ + 0.15f, 0.5f, 0.5f);

            // перемычки и подоконники на внешних стенах
            Textured.Color(0.66f, 0.66f, 0.64f, true);
            foreach (WallDef w in walls)
            {
                int outward = OutwardSign(w);
                if (outward == 0)
                    continue;
                float face = w.Fixed + outward * WallThickness / 2f;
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

            // крыльцо у входа
            Textured.Color(0.70f, 0.70f, 0.68f, true);
            WorldBox(X1, 0f, EntranceZ - 1.5f, X1 + 2.3f, 0.12f, EntranceZ + 1.5f, 0.5f, 0.5f);
        }

        // темное дерево: рамы окон, дверная створка, навес и стойки
        private void DrawWood()
        {
            Textured.Begin(GameTextures.ZoneWood);
            Textured.Color(0.30f, 0.26f, 0.22f, true);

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

            // стойки навеса
            WorldBox(-5.85f, 0.12f, 9.85f, -5.65f, 2.65f, 10.05f, 1f, 1f);
            WorldBox(-5.85f, 0.12f, 11.95f, -5.65f, 2.65f, 12.15f, 1f, 1f);

            // навес над крыльцом: серые окрашенные доски
            Textured.Color(0.75f, 0.77f, 0.75f, true);
            WorldBox(X1, 2.65f, EntranceZ - 1.4f, X1 + 2.5f, 2.77f, EntranceZ + 1.4f, 0.8f, 0.8f);

            // входная дверь: створка приоткрыта наружу
            Textured.Begin(GameTextures.ZoneDoor);
            Textured.Color(0.34f, 0.28f, 0.22f, true);
            Gl.glPushMatrix();
            Gl.glTranslatef(X1 + 0.02f, DoorHeight / 2f - 0.02f, EntranceZ - DoorWidth / 2f + 0.05f);
            Gl.glRotatef(75f, 0f, 1f, 0f);
            Gl.glTranslatef(0f, 0f, (DoorWidth - 0.1f) / 2f);
            Textured.Box(0.06f, DoorHeight - 0.05f, DoorWidth - 0.1f, 0.8f);
            Gl.glPopMatrix();
        }

        // рама окна: коробка по краям проема, вертикальный импост и поперечная перекладина
        // (отступ 0.01 м от краев проема исключает совпадение поверхностей)
        private void DrawWindowFrame(WallDef w, Opening o)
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

        // крыша основного объема (двускатная ржавая, дощатый фронтон)
        private void DrawRoofs()
        {
            float cx = (X0 + X1) / 2f;
            Textured.Color(0.95f, 0.88f, 0.82f, true);
            Gl.glPushMatrix();
            Gl.glTranslatef(cx, Height, 11.15f);
            ZoneScene.GableRoof(X1 - X0, 8.7f, 1.9f, GameTextures.ZoneRoofMetal, GameTextures.ZoneWood, 0.25f,
                0.30f, 0.34f, 0.26f);
            Gl.glPopMatrix();
        }

        // ---------------------------------------------------------
        // ВСПОМОГАТЕЛЬНЫЕ ФУНКЦИИ
        // ---------------------------------------------------------

        // сторона наружной стены: +1 - наружу в сторону больших координат, -1 - в сторону меньших,
        // 0 - внутренняя перегородка
        private static int OutwardSign(WallDef w)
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
        private static void WorldBox(float x0, float y0, float z0, float x1, float y1, float z1, float tu, float tv)
        {
            Gl.glBegin(Gl.GL_QUADS);

            // +Z
            Gl.glNormal3f(0f, 0f, 1f);
            Vtx(x0 * tu, y0 * tv, x0, y0, z1);
            Vtx(x1 * tu, y0 * tv, x1, y0, z1);
            Vtx(x1 * tu, y1 * tv, x1, y1, z1);
            Vtx(x0 * tu, y1 * tv, x0, y1, z1);
            // -Z
            Gl.glNormal3f(0f, 0f, -1f);
            Vtx(x1 * tu, y0 * tv, x1, y0, z0);
            Vtx(x0 * tu, y0 * tv, x0, y0, z0);
            Vtx(x0 * tu, y1 * tv, x0, y1, z0);
            Vtx(x1 * tu, y1 * tv, x1, y1, z0);
            // +X
            Gl.glNormal3f(1f, 0f, 0f);
            Vtx(z1 * tu, y0 * tv, x1, y0, z1);
            Vtx(z0 * tu, y0 * tv, x1, y0, z0);
            Vtx(z0 * tu, y1 * tv, x1, y1, z0);
            Vtx(z1 * tu, y1 * tv, x1, y1, z1);
            // -X
            Gl.glNormal3f(-1f, 0f, 0f);
            Vtx(z0 * tu, y0 * tv, x0, y0, z0);
            Vtx(z1 * tu, y0 * tv, x0, y0, z1);
            Vtx(z1 * tu, y1 * tv, x0, y1, z1);
            Vtx(z0 * tu, y1 * tv, x0, y1, z0);
            // +Y
            Gl.glNormal3f(0f, 1f, 0f);
            Vtx(x0 * tu, z1 * tu, x0, y1, z1);
            Vtx(x1 * tu, z1 * tu, x1, y1, z1);
            Vtx(x1 * tu, z0 * tu, x1, y1, z0);
            Vtx(x0 * tu, z0 * tu, x0, y1, z0);
            // -Y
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
