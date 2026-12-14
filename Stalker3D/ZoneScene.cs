using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Tao.OpenGl;
using Tao.Platform.Windows;
using StalkerOutOfPrimitives;
using StalkerOutOfPrimitives.Gfx;
using lab14_stasyuk;
using lab15_stasyuk;

namespace Stalker3D
{
    /// <summary>Препятствие: прямоугольник на плоскости XZ (вид сверху), через который игрок пройти не может.</summary>
    public class Obstacle
    {
        public float X0, Z0, X1, Z1;

        public Obstacle(float x0, float z0, float x1, float z1)
        {
            X0 = Math.Min(x0, x1);
            Z0 = Math.Min(z0, z1);
            X1 = Math.Max(x0, x1);
            Z1 = Math.Max(z0, z1);
        }
    }

    /// <summary>
    /// 3D сцена "Зона": упрощенная территория блокпоста на Кордоне, обнесенная забором.
    /// Территория: ограждение из бетонных столбов и деревянных панелей, бетонная площадка, ангар с шиферной крышей,
    /// кирпичное двухэтажное здание, две сторожевые вышки, будка, мачта с прожекторами,
    /// ворота и шлагбаум. Небо - кубическая карта (шесть текстур). Все объекты строятся из примитивов OpenGL
    /// (параллелепипеды, призмы, цилиндры), модели из графических редакторов не используются.
    /// Циклическая анимация: вращаются прожекторы мачты, поднимается и опускается шлагбаум.
    /// По сцене можно ходить (класс FpsController), стены, здания и ограждение непроходимы.
    /// Кроме того, в сцену загружаются модели из файлов OBJ (ландшафт, УАЗ, БТР, костер, канистра и коробки); их можно скрыть
    /// в меню Настройки, тогда сцена возвращается к плоской земле и объектам из примитивов.
    /// Системы частиц: по клавише E взрывается канистра (спрайт взрыва, звук, искры, разлет кусков деревянных коробок),
    /// клавиша R восстанавливает канистру и коробки; в костре горит анимированный огонь со звуком.
    /// </summary>
    public class ZoneScene
    {
        // ---------------------------------------------------------
        // ГЕОМЕТРИЯ ТЕРРИТОРИИ (единица длины - метр)
        // ---------------------------------------------------------

        // ограждение занимает прямоугольник от -FenceHalfX до FenceHalfX и от -FenceHalfZ до FenceHalfZ
        private const float FenceHalfX = 24f;
        private const float FenceHalfZ = 18f;
        private const float FenceHeight = 2.2f;

        // проем ворот в южной стороне ограждения (по оси X)
        private const float GateX0 = -9f;
        private const float GateX1 = -3f;

        // размеры игрока для столкновений
        private const float PlayerRadius = 0.35f;
        private const float EyeHeight = 1.7f;

        // размер кубической карты неба (расстояние от наблюдателя до грани)
        private const float SkyRadius = 50f;

        // ---------------------------------------------------------

        private SimpleOpenGlControl AnT;
        private FpsController fps;

        // квадрик для цилиндров (с текстурными координатами)
        private Glu.GLUquadric quadric;

        private bool isOpen = false;

        // время, прошедшее с открытия сцены (секунды), для циклической анимации
        private Stopwatch clock = new Stopwatch();
        private float time = 0f;

        // прямоугольники на плане (вид сверху), через которые игрок пройти не может
        private List<Obstacle> obstacles = new List<Obstacle>();

        // красное кирпичное здание (полое, с проемами и комнатами)
        private BrickBuilding brick = new BrickBuilding();

        // казарма (полая, с тамбуром)
        private Barracks barracks = new Barracks();

        // модели, импортированные из файлов OBJ (см. lab14_stasyuk)
        private List<ModelInstance> models = new List<ModelInstance>();

        // импортированный ландшафт (рельеф с холмами); пока он не загружен или скрыт, земля плоская
        private ModelInstance terrain = new ModelInstance("Models/zone/landscape.obj", "zone", 0f, 0f, 0f, 0f, 1f);

        // взрыв канистры с разрушаемыми коробками и огонь костра (см. lab15_stasyuk)
        private ExplosionDemo blast;
        private CampfireFire campfireFire;

        // оси камеры в мировых координатах (для спрайтов, повернутых к наблюдателю) и признак паузы (открыто меню)
        private float[] viewMatrix = new float[16];
        private float[] camRight = { 1f, 0f, 0f };
        private float[] camUp = { 0f, 1f, 0f };
        private bool paused = false;

        public ZoneScene(SimpleOpenGlControl openGlControl, FpsController controller)
        {
            AnT = openGlControl;
            fps = controller;
        }

        /// <summary>Сцена открыта и отображается.</summary>
        public bool IsOpen
        {
            get { return isOpen; }
        }

        /// <summary>
        /// Разрешено ли управление камерой (отключается, пока открыто игровое меню).
        /// </summary>
        public bool InputEnabled
        {
            get { return fps.Active; }
            set
            {
                fps.Active = value && isOpen;
                paused = !value;
                // пока открыто меню, звуки не должны звучать
                if (!value)
                    StopSounds();
            }
        }

        // ---------------------------------------------------------
        // ОТКРЫТИЕ И ЗАКРЫТИЕ СЦЕНЫ
        // ---------------------------------------------------------

        public void Open()
        {
            if (isOpen)
                return;

            // цвет, которым заполняется экран перед отрисовкой (виден, только если не загружено небо)
            Gl.glClearColor(0.45f, 0.50f, 0.62f, 1.0f);

            Gl.glEnable(Gl.GL_DEPTH_TEST);
            Gl.glShadeModel(Gl.GL_SMOOTH);

            // освещение: цвет объектов задается функцией glColor и умножается на текстуру
            Gl.glEnable(Gl.GL_LIGHTING);
            Gl.glEnable(Gl.GL_LIGHT0);
            Gl.glEnable(Gl.GL_COLOR_MATERIAL);
            Gl.glColorMaterial(Gl.GL_FRONT_AND_BACK, Gl.GL_AMBIENT_AND_DIFFUSE);
            Gl.glEnable(Gl.GL_NORMALIZE);

            // закат: холодный рассеянный свет неба и теплый свет низкого солнца
            float[] ambient = { 0.38f, 0.40f, 0.48f, 1.0f };
            float[] diffuse = { 1.00f, 0.86f, 0.66f, 1.0f };
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_AMBIENT, ambient);
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_DIFFUSE, diffuse);

            // туман: дальние объекты растворяются в дымке
            float[] fogColor = { 0.48f, 0.50f, 0.58f, 1.0f };
            Gl.glEnable(Gl.GL_FOG);
            Gl.glFogi(Gl.GL_FOG_MODE, Gl.GL_LINEAR);
            Gl.glFogfv(Gl.GL_FOG_COLOR, fogColor);
            Gl.glFogf(Gl.GL_FOG_START, 45f);
            Gl.glFogf(Gl.GL_FOG_END, 130f);

            quadric = Glu.gluNewQuadric();
            Glu.gluQuadricNormals(quadric, Glu.GLU_SMOOTH);
            Glu.gluQuadricTexture(quadric, Gl.GL_TRUE);

            BuildObstacles();
            BuildModels();

            // наблюдатель стоит на дороге перед воротами и смотрит на территорию
            fps.X = -6f;
            fps.Y = EyeHeight;
            fps.Z = 26f;
            fps.Yaw = 0f;
            fps.Pitch = 0f;
            fps.LimitX = 60f;
            fps.LimitZ = 60f;

            SetPerspective();
            AnT.Resize += new EventHandler(AnT_Resize);

            clock.Reset();
            clock.Start();
            time = 0f;

            isOpen = true;
            fps.Attach();
            fps.ActionKey += new KeyEventHandler(OnActionKey);
            paused = false;

            // при каждом открытии сцены канистра и коробки стоят на месте
            if (blast != null)
                blast.Restore();
        }

        public void Close()
        {
            if (!isOpen)
                return;

            fps.ActionKey -= new KeyEventHandler(OnActionKey);
            fps.Detach();
            AnT.Resize -= new EventHandler(AnT_Resize);

            if (blast != null)
                blast.Shutdown();
            if (campfireFire != null)
                campfireFire.Shutdown();
            clock.Stop();

            Glu.gluDeleteQuadric(quadric);

            Textured.End();
            Gl.glDisable(Gl.GL_BLEND);
            Gl.glDisable(Gl.GL_POLYGON_OFFSET_FILL);
            Gl.glDisable(Gl.GL_FOG);
            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glDisable(Gl.GL_LIGHT0);
            Gl.glDisable(Gl.GL_DEPTH_TEST);

            isOpen = false;
        }

        // ---------------------------------------------------------
        // ПРОЕКЦИЯ
        // ---------------------------------------------------------

        private void SetPerspective()
        {
            if (AnT.Width <= 0 || AnT.Height <= 0)
                return;

            Gl.glViewport(0, 0, AnT.Width, AnT.Height);
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glLoadIdentity();
            Glu.gluPerspective(60.0, (double)AnT.Width / (double)AnT.Height, 0.2, 200.0);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glLoadIdentity();
        }

        private void AnT_Resize(object sender, EventArgs e)
        {
            SetPerspective();
        }

        // ---------------------------------------------------------
        // СТОЛКНОВЕНИЯ
        // ---------------------------------------------------------

        // список препятствий (должен совпадать с тем, что рисуется)
        private void BuildObstacles()
        {
            obstacles.Clear();
            float t = 0.15f; // половина толщины забора

            // ограждение: север, запад, восток и две части юга (между ними проем ворот)
            obstacles.Add(new Obstacle(-FenceHalfX, -FenceHalfZ - t, FenceHalfX, -FenceHalfZ + t));
            obstacles.Add(new Obstacle(-FenceHalfX - t, -FenceHalfZ, -FenceHalfX + t, FenceHalfZ));
            obstacles.Add(new Obstacle(FenceHalfX - t, -FenceHalfZ, FenceHalfX + t, FenceHalfZ));
            obstacles.Add(new Obstacle(-FenceHalfX, FenceHalfZ - t, GateX0, FenceHalfZ + t));
            obstacles.Add(new Obstacle(GateX1, FenceHalfZ - t, FenceHalfX, FenceHalfZ + t));

            // казарма: стены с дверными проемами
            barracks.AddObstacles(obstacles);

            // кирпичное здание: стены с дверными проемами и стойки навеса
            brick.AddObstacles(obstacles);

            // вышки, будка и мачта
            obstacles.Add(new Obstacle(-23.2f, -17.2f, -20.8f, -14.8f));
            obstacles.Add(new Obstacle(20.8f, 14.8f, 23.2f, 17.2f));
            obstacles.Add(new Obstacle(19.2f, -14.8f, 20.8f, -13.2f));
            obstacles.Add(new Obstacle(-2.4f, 5.6f, -1.6f, 6.4f));
        }

        // импортированные модели: файлы моделей лежат в папке Models/zone, текстуры - в Textures/zone/models
        private void BuildModels()
        {
            if (models.Count > 0)
                return;

            // ландшафт: на него накладывается трава сцены, начало координат модели совпадает с центром территории;
            // территория (забор, здания, дорога) лежит на ровном месте, дыры игрового ландшафта заделаны
            terrain.Solid = false;
            terrain.Model.ForcedTexture = GameTextures.ZoneGrassName;
            terrain.Model.ForcedR = 0.45f;
            terrain.Model.ForcedG = 0.50f;
            terrain.Model.ForcedB = 0.34f;

            // параметры: файл, папка текстур, X, Y (уровень земли), Z, поворот (градусы), масштаб
            // УАЗ и БТР стоят рядом на бетонной площадке слева от прохода от ворот (одинаковый поворот, зазор около 1,7 м)
            ModelInstance uaz = new ModelInstance("Models/zone/uaz.obj", "zone/models", 3.5f, 0f, 11f, 25f, 1f);
            uaz.Centered = true;
            models.Add(uaz);

            ModelInstance btr = new ModelInstance("Models/zone/btr.obj", "zone/models", 7.4f, 0f, 9.2f, 25f, 1f);
            btr.Centered = true;
            models.Add(btr);

            // канистра и три коробки на траве рядом с БТР (коробки создаются внутри ExplosionDemo при загрузке моделей)
            blast = new ExplosionDemo(14.0f, 8.6f, -20f);
            blast.GroundHeight = GroundAt;
            blast.Collides = DebrisCollides;

            // костер стоит на месте убранного штабеля ящиков перед входом в казарму; модель из игры крупная, поэтому масштаб 0,5
            ModelInstance fire = new ModelInstance("Models/zone/campfire.obj", "zone/models", -16.1f, 0f, -9.2f, 0f, 0.5f);
            fire.Centered = true;
            models.Add(fire);

            // огонь в бочке костра: нижний край пламени внутри бочки, центр совпадает с центром бочки
            campfireFire = new CampfireFire(-16.045f, 0.85f, -9.10f, 1.9f);
        }

        // высота земли под точкой плана: поверхность импортированного ландшафта или плоскость y = 0
        private float GroundAt(float x, float z)
        {
            float h;
            if (terrain.GetGroundHeight(x, z, out h))
                return h;
            return 0f;
        }

        // обломки отскакивают от забора, зданий и техники ниже высоты забора (выше они пролетают)
        private bool DebrisCollides(float x, float y, float z)
        {
            return y < 2.5f && Blocked(x, z);
        }

        // клавиши действий: E - взрыв канистры, R - восстановление канистры и коробок
        private void OnActionKey(object sender, KeyEventArgs e)
        {
            if (!isOpen || blast == null)
                return;
            if (e.KeyCode == Keys.E)
                blast.Trigger(time, fps.X, fps.Z);
            else if (e.KeyCode == Keys.R)
                blast.Restore();
        }

        private void StopSounds()
        {
            if (blast != null)
                blast.StopSound();
            if (campfireFire != null)
                campfireFire.StopSound();
        }

        // оси камеры в мировых координатах берутся из матрицы вида (вызывать сразу после fps.ApplyView())
        private void CaptureCameraAxes()
        {
            Gl.glGetFloatv(Gl.GL_MODELVIEW_MATRIX, viewMatrix);
            camRight[0] = viewMatrix[0];
            camRight[1] = viewMatrix[4];
            camRight[2] = viewMatrix[8];
            camUp[0] = viewMatrix[1];
            camUp[1] = viewMatrix[5];
            camUp[2] = viewMatrix[9];
        }

        // камера идет по рельефу ландшафта: высота глаз отсчитывается от поверхности земли под наблюдателем
        private void UpdateEyeHeight()
        {
            float h;
            if (terrain.GetGroundHeight(fps.X, fps.Z, out h))
                fps.Y = h + EyeHeight;
            else
                fps.Y = EyeHeight;
        }

        private bool Blocked(float x, float z)
        {
            // канистра и целые коробки (разрушенные не мешают)
            if (blast != null && blast.Blocks(x, z, PlayerRadius))
                return true;

            for (int i = 0; i < models.Count; i++)
            {
                if (models[i].Blocks(x, z, PlayerRadius))
                    return true;
            }

            for (int i = 0; i < obstacles.Count; i++)
            {
                Obstacle o = obstacles[i];
                if (x > o.X0 - PlayerRadius && x < o.X1 + PlayerRadius &&
                    z > o.Z0 - PlayerRadius && z < o.Z1 + PlayerRadius)
                    return true;
            }
            return false;
        }

        // после перемещения камеры возвращаем ее назад по той оси, по которой произошло столкновение
        // (так игрок скользит вдоль стены, а не застревает в ней)
        private void ResolveCollisions(float oldX, float oldZ)
        {
            float newX = fps.X;
            float newZ = fps.Z;

            fps.X = newX;
            fps.Z = oldZ;
            if (Blocked(fps.X, fps.Z))
                fps.X = oldX;

            fps.Z = newZ;
            if (Blocked(fps.X, fps.Z))
                fps.Z = oldZ;
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        public void Render()
        {
            if (!isOpen)
                return;

            float oldX = fps.X;
            float oldZ = fps.Z;
            fps.Update();
            ResolveCollisions(oldX, oldZ);
            UpdateEyeHeight();

            time = (float)clock.Elapsed.TotalSeconds;

            Gl.glClear(Gl.GL_COLOR_BUFFER_BIT | Gl.GL_DEPTH_BUFFER_BIT);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glLoadIdentity();
            fps.ApplyView();
            CaptureCameraAxes();

            // расчет разлета обломков и звука костра
            if (blast != null)
                blast.Update(time);
            if (campfireFire != null)
                campfireFire.Update(fps.X, fps.Z, ImportedModels.Visible && !paused);

            DrawSky();

            // низкое солнце: направленный источник света, закрепленный в мире
            float[] lightPosition = { -0.55f, 0.45f, -0.45f, 0.0f };
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_POSITION, lightPosition);

            DrawGround();
            DrawFence();
            DrawGate();
            barracks.Draw();
            brick.Draw();
            DrawShed();
            DrawWatchTower(-22f, -16f, 0f);
            DrawWatchTower(22f, 16f, 180f);
            DrawMast();
            DrawBarrier();
            DrawImportedModels();
            DrawBlendedEffects();

            Gl.glFlush();
            AnT.Invalidate();
        }

        // ---------------------------------------------------------
        // НЕБО
        // ---------------------------------------------------------

        // кубическая карта: куб с центром в точке наблюдения, рисуется без глубины, света и тумана,
        // поэтому всегда находится позади остальных объектов
        private void DrawSky()
        {
            if (!TextureManager.Enabled)
                return;

            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glDisable(Gl.GL_DEPTH_TEST);
            Gl.glDisable(Gl.GL_FOG);

            Gl.glPushMatrix();
            Gl.glTranslatef(fps.X, fps.Y, fps.Z);
            Gl.glColor3f(1f, 1f, 1f);

            // грани: +X, -X, +Y, -Y, +Z, -Z (нижняя грань не видна и не рисуется)
            for (int face = 0; face < 6; face++)
            {
                if (face == 3)
                    continue;
                Textured.Begin(GameTextures.ZoneSky(face));
                Gl.glBegin(Gl.GL_QUADS);
                SkyVertex(face, -1f, -1f);
                SkyVertex(face, 1f, -1f);
                SkyVertex(face, 1f, 1f);
                SkyVertex(face, -1f, 1f);
                Gl.glEnd();
            }
            Textured.End();
            Gl.glPopMatrix();

            Gl.glEnable(Gl.GL_FOG);
            Gl.glEnable(Gl.GL_DEPTH_TEST);
            Gl.glEnable(Gl.GL_LIGHTING);
        }

        // вершина грани куба: a и b - координаты на грани (-1 или 1);
        // текстурные координаты вычисляются по правилам кубической карты, поэтому швы между гранями совпадают
        private static void SkyVertex(int face, float a, float b)
        {
            float x, y, z, s, t;
            switch (face)
            {
                case 0: x = 1f; y = b; z = a; s = (-z + 1f) / 2f; t = (-y + 1f) / 2f; break;
                case 1: x = -1f; y = b; z = a; s = (z + 1f) / 2f; t = (-y + 1f) / 2f; break;
                case 2: x = a; y = 1f; z = b; s = (x + 1f) / 2f; t = (z + 1f) / 2f; break;
                case 3: x = a; y = -1f; z = b; s = (x + 1f) / 2f; t = (-z + 1f) / 2f; break;
                case 4: x = a; y = b; z = 1f; s = (x + 1f) / 2f; t = (-y + 1f) / 2f; break;
                default: x = a; y = b; z = -1f; s = (-x + 1f) / 2f; t = (-y + 1f) / 2f; break;
            }
            // строки текстуры в памяти идут снизу вверх, поэтому вертикальная координата переворачивается
            Gl.glTexCoord2f(s, 1f - t);
            Gl.glVertex3f(x * SkyRadius, y * SkyRadius, z * SkyRadius);
        }

        // ---------------------------------------------------------
        // ЗЕМЛЯ, ПЛОЩАДКА, ДОРОГА
        // ---------------------------------------------------------

        private void DrawGround()
        {
            // импортированный ландшафт с холмами (территория внутри него идеально ровная, y = 0)
            // или, если он скрыт в меню Настройки, плоская земля из одного прямоугольника
            bool hills = terrain.IsActive;
            if (hills)
            {
                terrain.Draw();
            }
            else
            {
                Textured.Begin(GameTextures.ZoneGrass);
                Textured.Color(0.45f, 0.50f, 0.34f, false);
                Textured.FloorQuad(-150f, -150f, 150f, 150f, 0f, 0.25f);
            }

            // дорога доходит до края ровной территории ландшафта (на плоской земле тянется дальше)
            float roadHalf = hills ? 27f : 150f;

            // бетонная площадка внутри ограждения и полоса бетона у ворот
            // (небольшое смещение глубины не дает ей мерцать на траве)
            Gl.glEnable(Gl.GL_POLYGON_OFFSET_FILL);
            Gl.glPolygonOffset(-2f, -2f);
            Textured.Begin(GameTextures.ZoneConcrete);
            Textured.Color(0.50f, 0.50f, 0.52f, false);
            Textured.FloorQuad(-8f, 1f, 13f, 16f, 0.02f, 0.2f);
            Textured.FloorQuad(GateX0, 16f, GateX1, 18.3f, 0.02f, 0.2f);

            // дорога вдоль южной стороны (темнее площадки)
            Textured.Color(0.30f, 0.30f, 0.33f, false);
            Textured.FloorQuad(-roadHalf, 18.3f, roadHalf, 30f, 0.02f, 0.2f);
            Textured.End();
            Gl.glDisable(Gl.GL_POLYGON_OFFSET_FILL);
        }

        // ---------------------------------------------------------
        // ОГРАЖДЕНИЕ И ВОРОТА
        // ---------------------------------------------------------

        private void DrawFence()
        {
            // север и юг (с проемом ворот), запад и восток
            FenceRun(-FenceHalfX, -FenceHalfZ, FenceHalfX, -FenceHalfZ);
            FenceRun(-FenceHalfX, FenceHalfZ, GateX0, FenceHalfZ);
            FenceRun(GateX1, FenceHalfZ, FenceHalfX, FenceHalfZ);
            FenceRun(-FenceHalfX, -FenceHalfZ, -FenceHalfX, FenceHalfZ);
            FenceRun(FenceHalfX, -FenceHalfZ, FenceHalfX, FenceHalfZ);
        }

        // прямой участок забора: бетонные столбы примерно через 3 м, между ними деревянные панели
        private void FenceRun(float x0, float z0, float x1, float z1)
        {
            float dx = x1 - x0;
            float dz = z1 - z0;
            float length = (float)Math.Sqrt(dx * dx + dz * dz);
            int count = (int)Math.Round(length / 3f);
            if (count < 1)
                count = 1;
            float step = length / count;
            float ux = dx / length;
            float uz = dz / length;
            // поворот вокруг оси Y, при котором локальная ось X идет вдоль участка
            float angle = (float)(Math.Atan2(-uz, ux) * 180.0 / Math.PI);

            // панели
            Textured.Begin(GameTextures.ZoneFence);
            Textured.Color(0.55f, 0.52f, 0.40f, false);
            for (int k = 0; k < count; k++)
            {
                float cx = x0 + ux * (k + 0.5f) * step;
                float cz = z0 + uz * (k + 0.5f) * step;
                Gl.glPushMatrix();
                Gl.glTranslatef(cx, FenceHeight / 2f - 0.1f, cz);
                Gl.glRotatef(angle, 0f, 1f, 0f);
                Textured.Box(step - 0.2f, FenceHeight - 0.2f, 0.12f, 0.5f);
                Gl.glPopMatrix();
            }

            // столбы
            Textured.Begin(GameTextures.ZonePost);
            Textured.Color(0.60f, 0.60f, 0.58f, false);
            for (int k = 0; k <= count; k++)
            {
                float cx = x0 + ux * k * step;
                float cz = z0 + uz * k * step;
                Gl.glPushMatrix();
                Gl.glTranslatef(cx, (FenceHeight + 0.3f) / 2f, cz);
                Textured.Box(0.3f, FenceHeight + 0.3f, 0.3f, 0.6f);
                Gl.glPopMatrix();
            }
            Textured.End();
        }

        // открытая створка ворот у левого столба проема
        private void DrawGate()
        {
            Textured.Begin(GameTextures.ZoneGate);
            Textured.Color(0.60f, 0.62f, 0.58f, false);
            Gl.glPushMatrix();
            Gl.glTranslatef(GateX0 + 0.1f, 1.2f, FenceHalfZ);
            Gl.glRotatef(70f, 0f, 1f, 0f);
            Gl.glTranslatef(1.5f, 0f, 0f);
            Textured.Box(3f, 2.4f, 0.08f, 0.35f);
            Gl.glPopMatrix();
            Textured.End();
        }

        // ---------------------------------------------------------
        // ЗДАНИЯ
        // ---------------------------------------------------------

        // двускатная крыша: основание в плоскости y = 0, конек вдоль оси X на высоте rise.
        // w - длина вдоль X, d - ширина вдоль Z. Скаты рисуются текстурой крыши, торцы - текстурой стены
        public static void GableRoof(float w, float d, float rise, Texture roof, Texture end, float tile)
        {
            GableRoof(w, d, rise, roof, end, tile, -1f, 0f, 0f);
        }

        // то же, но торцы окрашиваются отдельным цветом (er, eg, eb); при er < 0 цвет не меняется
        public static void GableRoof(float w, float d, float rise, Texture roof, Texture end, float tile,
            float er, float eg, float eb)
        {
            GableRoof(w, d, rise, roof, end, tile, tile, er, eg, eb);
        }

        // то же, но торцы имеют собственный масштаб текстуры endTile (например, кирпичные фронтоны)
        public static void GableRoof(float w, float d, float rise, Texture roof, Texture end, float tile,
            float endTile, float er, float eg, float eb)
        {
            float x = w / 2f;
            float z = d / 2f;
            float slope = (float)Math.Sqrt(z * z + rise * rise);
            float u = w * tile;
            float v = slope * tile;

            Textured.Begin(roof);
            Gl.glBegin(Gl.GL_QUADS);
            // южный скат (z > 0)
            Gl.glNormal3f(0f, z / slope, rise / slope);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(-x, 0f, z);
            Gl.glTexCoord2f(u, 0f); Gl.glVertex3f(x, 0f, z);
            Gl.glTexCoord2f(u, v); Gl.glVertex3f(x, rise, 0f);
            Gl.glTexCoord2f(0f, v); Gl.glVertex3f(-x, rise, 0f);
            // северный скат (z < 0)
            Gl.glNormal3f(0f, z / slope, -rise / slope);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x, 0f, -z);
            Gl.glTexCoord2f(u, 0f); Gl.glVertex3f(-x, 0f, -z);
            Gl.glTexCoord2f(u, v); Gl.glVertex3f(-x, rise, 0f);
            Gl.glTexCoord2f(0f, v); Gl.glVertex3f(x, rise, 0f);
            Gl.glEnd();

            // торцевые треугольники
            float ud = d * endTile;
            Textured.Begin(end);
            if (er >= 0f)
                Textured.Color(er, eg, eb, true);
            Gl.glBegin(Gl.GL_TRIANGLES);
            Gl.glNormal3f(1f, 0f, 0f);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x, 0f, z);
            Gl.glTexCoord2f(ud, 0f); Gl.glVertex3f(x, 0f, -z);
            Gl.glTexCoord2f(ud / 2f, rise * endTile); Gl.glVertex3f(x, rise, 0f);
            Gl.glNormal3f(-1f, 0f, 0f);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(-x, 0f, -z);
            Gl.glTexCoord2f(ud, 0f); Gl.glVertex3f(-x, 0f, z);
            Gl.glTexCoord2f(ud / 2f, rise * endTile); Gl.glVertex3f(-x, rise, 0f);
            Gl.glEnd();
        }

        // ---------------------------------------------------------
        // МЕЛКИЕ ОБЪЕКТЫ
        // ---------------------------------------------------------

        // дощатая будка в северо-восточном углу
        private void DrawShed()
        {
            Textured.Begin(GameTextures.ZoneWood);
            Textured.Color(0.45f, 0.58f, 0.55f, true);
            BoxAt(20f, 1.2f, -14f, 1.6f, 2.4f, 1.6f, 0.5f);

            Textured.Color(0.60f, 0.45f, 0.35f, true);
            Gl.glPushMatrix();
            Gl.glTranslatef(20f, 2.4f, -14f);
            GableRoof(1.9f, 1.9f, 0.5f, GameTextures.ZoneWood, GameTextures.ZoneWood, 0.5f);
            Gl.glPopMatrix();
            Textured.End();
        }

        // сторожевая вышка: четыре опоры, кабина и двускатная жестяная крыша; turn - поворот вокруг вертикальной оси
        private void DrawWatchTower(float x, float z, float turn)
        {
            Gl.glPushMatrix();
            Gl.glTranslatef(x, 0f, z);
            Gl.glRotatef(turn, 0f, 1f, 0f);

            // опоры
            Textured.Begin(GameTextures.ZoneWood);
            Textured.Color(0.50f, 0.52f, 0.40f, true);
            for (int i = 0; i < 4; i++)
            {
                float lx = (i % 2 == 0) ? -0.95f : 0.95f;
                float lz = (i < 2) ? -0.95f : 0.95f;
                BoxAt(lx, 2f, lz, 0.2f, 4f, 0.2f, 0.5f);
            }
            // раскосы
            BoxAt(0f, 1.2f, -0.95f, 2.1f, 0.1f, 0.1f, 0.5f);
            BoxAt(0f, 1.2f, 0.95f, 2.1f, 0.1f, 0.1f, 0.5f);

            // кабина
            Textured.Color(0.62f, 0.68f, 0.42f, true);
            BoxAt(0f, 4.9f, 0f, 2.4f, 1.8f, 2.4f, 0.45f);

            // крыша
            Textured.Color(0.60f, 0.62f, 0.42f, true);
            Gl.glPushMatrix();
            Gl.glTranslatef(0f, 5.8f, 0f);
            GableRoof(3.2f, 3.2f, 0.7f, GameTextures.ZoneRoofMetal, GameTextures.ZoneWood, 0.4f);
            Gl.glPopMatrix();
            Textured.End();

            Gl.glPopMatrix();
        }

        // ---------------------------------------------------------
        // МАЧТА С ПРОЖЕКТОРАМИ (циклическая анимация: вращение)
        // ---------------------------------------------------------

        private void DrawMast()
        {
            Gl.glPushMatrix();
            Gl.glTranslatef(-2f, 0f, 6f);

            // столб
            Textured.Begin(GameTextures.ZoneMetal);
            Textured.Color(0.55f, 0.50f, 0.45f, false);
            Gl.glPushMatrix();
            Gl.glRotatef(-90f, 1f, 0f, 0f);
            Glu.gluCylinder(quadric, 0.28, 0.2, 9.0, 16, 1);
            Gl.glPopMatrix();

            // вращающаяся голова: перекладина и четыре прожектора
            Gl.glTranslatef(0f, 9.2f, 0f);
            Gl.glRotatef(time * 35f, 0f, 1f, 0f);
            BoxAt(0f, 0f, 0f, 0.3f, 0.3f, 2.4f, 1f);
            Textured.End();

            for (int i = 0; i < 4; i++)
            {
                float lz = (i % 2 == 0) ? -0.6f : 0.6f;
                float ly = (i < 2) ? 0.4f : -0.4f;
                Gl.glColor3f(0.85f, 0.80f, 0.60f);
                BoxAt(0.35f, ly, lz, 0.5f, 0.45f, 0.6f, 1f);
            }
            Gl.glPopMatrix();
        }

        // ---------------------------------------------------------
        // ШЛАГБАУМ (циклическая анимация: подъем и опускание)
        // ---------------------------------------------------------

        private void DrawBarrier()
        {
            // угол подъема стрелы от 0 до 80 градусов, период около 14 секунд
            float angle = 40f * (1f - (float)Math.Cos(time * 0.45f));

            Textured.End();

            // стойка
            Gl.glColor3f(0.80f, 0.80f, 0.78f);
            BoxAt(-9.7f, 0.55f, 20f, 0.3f, 1.1f, 0.3f, 1f);

            // стрела: восемь красных и белых секций
            Gl.glPushMatrix();
            Gl.glTranslatef(-9.7f, 1.1f, 20f);
            Gl.glRotatef(angle, 0f, 0f, 1f);
            for (int i = 0; i < 8; i++)
            {
                if (i % 2 == 0)
                    Gl.glColor3f(0.78f, 0.15f, 0.12f);
                else
                    Gl.glColor3f(0.92f, 0.92f, 0.90f);
                BoxAt(0.4f + 0.8f * i, 0f, 0f, 0.8f, 0.14f, 0.14f, 1f);
            }
            Gl.glPopMatrix();
        }

        // ---------------------------------------------------------
        // ИМПОРТИРОВАННЫЕ МОДЕЛИ
        // ---------------------------------------------------------

        // рисуются, если не отключены в меню Настройки (ImportedModels.Visible)
        private void DrawImportedModels()
        {
            if (!ImportedModels.Visible)
                return;

            Textured.End();
            Gl.glColor3f(1f, 1f, 1f);
            for (int i = 0; i < models.Count; i++)
                models[i].Draw();

            // канистра и коробки (целые или обломки)
            if (blast != null)
                blast.Draw();
        }

        // прозрачные эффекты рисуются после всех непрозрачных объектов: огонь костра, спрайт взрыва, искры
        private void DrawBlendedEffects()
        {
            if (!ImportedModels.Visible)
                return;
            if (campfireFire != null)
                campfireFire.Draw(time, camRight);
            if (blast != null)
                blast.DrawEffects(time, camRight, camUp);
        }

        // ---------------------------------------------------------
        // ВСПОМОГАТЕЛЬНЫЕ ФУНКЦИИ
        // ---------------------------------------------------------

        // параллелепипед с центром в точке (cx, cy, cz); текстура повторяется tile раз на метр
        private void BoxAt(float cx, float cy, float cz, float sx, float sy, float sz, float tile)
        {
            Gl.glPushMatrix();
            Gl.glTranslatef(cx, cy, cz);
            Textured.Box(sx, sy, sz, tile);
            Gl.glPopMatrix();
        }

        // вертикальный прямоугольник с центром в точке (cx, cy, cz), повернутый вокруг оси Y на turn градусов;
        // при turn = 0 он обращен в сторону +Z, при 90 - в сторону +X. Текстура растягивается на весь прямоугольник
        private void PlaceQuad(float cx, float cy, float cz, float w, float h, float turn)
        {
            Gl.glPushMatrix();
            Gl.glTranslatef(cx, cy, cz);
            Gl.glRotatef(turn, 0f, 1f, 0f);
            float x = w / 2f;
            float y = h / 2f;
            Gl.glNormal3f(0f, 0f, 1f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(-x, -y, 0f);
            Gl.glTexCoord2f(1f, 0f); Gl.glVertex3f(x, -y, 0f);
            Gl.glTexCoord2f(1f, 1f); Gl.glVertex3f(x, y, 0f);
            Gl.glTexCoord2f(0f, 1f); Gl.glVertex3f(-x, y, 0f);
            Gl.glEnd();
            Gl.glPopMatrix();
        }
    }
}
