using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Tao.OpenGl;
using Tao.FreeGlut;
using Tao.Platform.Windows;
using StalkerOutOfPrimitives;
using StalkerOutOfPrimitives.Gfx;

namespace Laboratory3D
{
    /// <summary>
    /// 3D сцена "Лаборатория": зал с четырьмя стендами, расположенными в одну линию.
    /// Камера орбитальная (класс OrbitCamera), клавиши 1 - 4 переключают камеру между стендами,
    /// клавиша P переключает проекцию (ортографическая / перспективная).
    /// </summary>
    public class LaboratoryScene
    {
        // количество стендов, расстояние между ними и параметры основания стенда
        private const int StandCount = 4;
        private const float StandSpacing = 8f;
        private const float StandWidth = 6.4f;
        private const float StandDepth = 5.6f;
        private const float StandBaseHeight = 0.5f;

        // высота рабочей поверхности стенда
        private const float StandTop = 0.56f;

        private SimpleOpenGlControl AnT;
        private Form ownerForm;
        private OrbitCamera camera;
        private BarrelStand barrelStand;
        private FlaskStand flaskStand;
        private CollisionStand ballsStand;      // стенд 2: два шара
        private CollisionStand wallStand;       // стенд 3: шар и стена

        private bool isOpen = false;
        private bool inputEnabled = true;

        // оси камеры в мировых координатах (для спрайта взрыва)
        private float[] viewMatrix = new float[16];
        private float[] camRight = { 1f, 0f, 0f };
        private float[] camUp = { 0f, 1f, 0f };

        // номер текущего стенда (от 0 до 3)
        private int currentStand = 0;

        public LaboratoryScene(SimpleOpenGlControl openGlControl, Form form)
        {
            AnT = openGlControl;
            ownerForm = form;
            camera = new OrbitCamera(AnT);
            barrelStand = new BarrelStand();
            flaskStand = new FlaskStand();
            ballsStand = new CollisionStand(false);
            wallStand = new CollisionStand(true);
        }

        /// <summary>Сцена открыта и отображается.</summary>
        public bool IsOpen
        {
            get { return isOpen; }
        }

        /// <summary>
        /// Разрешено ли управление (отключается, пока открыто игровое меню).
        /// </summary>
        public bool InputEnabled
        {
            get { return inputEnabled; }
            set
            {
                inputEnabled = value;
                camera.Active = value && isOpen;
            }
        }

        // высота точки, на которую направлена камера, для стенда с номером index
        private static float StandTargetY(int index)
        {
            if (index == 1 || index == 2)
                return StandTop;
            return index == 0 ? 2.4f : 1.2f;
        }

        // координата центра стенда с номером index по оси X (стенды расположены симметрично относительно начала координат)
        private static float StandX(int index)
        {
            return (index - (StandCount - 1) / 2f) * StandSpacing;
        }

        // ---------------------------------------------------------
        // ОТКРЫТИЕ И ЗАКРЫТИЕ СЦЕНЫ
        // ---------------------------------------------------------

        public void Open()
        {
            if (isOpen)
                return;

            // цвет фона зала
            Gl.glClearColor(0.12f, 0.14f, 0.16f, 1.0f);

            Gl.glEnable(Gl.GL_DEPTH_TEST);
            Gl.glShadeModel(Gl.GL_SMOOTH);

            // освещение
            Gl.glEnable(Gl.GL_LIGHTING);
            Gl.glEnable(Gl.GL_LIGHT0);
            Gl.glEnable(Gl.GL_COLOR_MATERIAL);
            Gl.glColorMaterial(Gl.GL_FRONT_AND_BACK, Gl.GL_AMBIENT_AND_DIFFUSE);
            Gl.glEnable(Gl.GL_NORMALIZE);
            float[] ambient = { 0.35f, 0.35f, 0.35f, 1.0f };
            float[] diffuse = { 0.85f, 0.85f, 0.80f, 1.0f };
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_AMBIENT, ambient);
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_DIFFUSE, diffuse);

            // содержимое стендов
            barrelStand.Create();
            flaskStand.Create();
            ballsStand.Create();
            wallStand.Create();

            // камера на первом стенде
            currentStand = 0;
            camera.Azimuth = 0f;
            camera.Elevation = 20f;
            camera.Distance = 11f;
            camera.Orthographic = true;
            camera.MoveTo(StandX(currentStand), StandTargetY(currentStand), 0f, true);
            camera.Attach();

            ownerForm.KeyDown += new KeyEventHandler(OwnerForm_KeyDown);

            isOpen = true;
            camera.Active = inputEnabled;
        }

        public void Close()
        {
            if (!isOpen)
                return;

            ownerForm.KeyDown -= new KeyEventHandler(OwnerForm_KeyDown);
            camera.Detach();
            SoundEngine.Stop();
            barrelStand.Destroy();
            flaskStand.Destroy();

            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glDisable(Gl.GL_LIGHT0);
            Gl.glDisable(Gl.GL_LIGHT1);
            Gl.glDisable(Gl.GL_DEPTH_TEST);

            isOpen = false;
        }

        // ---------------------------------------------------------
        // УПРАВЛЕНИЕ С КЛАВИАТУРЫ
        // ---------------------------------------------------------

        private void SelectStand(int index)
        {
            currentStand = index;

            // на стендах со столкновениями шары движутся по плоскости, поэтому камера смотрит почти сверху
            if (index == 1 || index == 2)
            {
                camera.Azimuth = 0f;
                camera.Elevation = 80f;
            }
            else
            {
                camera.Elevation = 20f;
            }
            camera.MoveTo(StandX(index), StandTargetY(index), 0f, false);
        }

        // стенд со столкновениями, который отображается сейчас (null, если открыт другой стенд)
        private CollisionStand CurrentCollisionStand()
        {
            if (currentStand == 1)
                return ballsStand;
            if (currentStand == 2)
                return wallStand;
            return null;
        }

        /// <summary>
        /// Клавиша Tab: выбор активного шара на стендах со столкновениями. Windows Forms использует Tab
        /// для переключения фокуса и не передает ее в KeyDown, поэтому форма вызывает этот метод сама.
        /// Возвращает true, если клавиша обработана.
        /// </summary>
        public bool HandleTab()
        {
            if (!isOpen || !inputEnabled)
                return false;
            CollisionStand cs = CurrentCollisionStand();
            if (cs == null)
                return false;
            cs.SelectNext();
            return true;
        }

        private void OwnerForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (!isOpen || !inputEnabled)
                return;

            bool handled = true;
            CollisionStand cs = CurrentCollisionStand();
            switch (e.KeyCode)
            {
                // клавиши 1 - 4: переключение между стендами
                case Keys.D1:
                case Keys.NumPad1:
                    SelectStand(0);
                    break;
                case Keys.D2:
                case Keys.NumPad2:
                    SelectStand(1);
                    break;
                case Keys.D3:
                case Keys.NumPad3:
                    SelectStand(2);
                    break;
                case Keys.D4:
                case Keys.NumPad4:
                    SelectStand(3);
                    break;
                // P: проекция
                case Keys.P:
                    camera.Orthographic = !camera.Orthographic;
                    break;
                // T: режим фильтрации текстур; Y: включение и отключение текстур; F5: перезагрузка файлов текстур
                case Keys.T:
                    TextureManager.NextFilter();
                    break;
                case Keys.Y:
                    TextureManager.Enabled = !TextureManager.Enabled;
                    break;
                case Keys.F5:
                    TextureManager.Reload();
                    break;
                // R: возврат шара (стенд 1) и сброс стендов со столкновениями
                case Keys.R:
                    if (currentStand == 0)
                        barrelStand.Reset();
                    else if (cs != null)
                        cs.Reset();
                    else
                        handled = false;
                    break;
                // C: полная анимация правой колбы - подъем, наклон над левой колбой и возврат (стенд 4)
                case Keys.C:
                    if (currentStand == 3)
                        flaskStand.StartAnimation();
                    else
                        handled = false;
                    break;
                // M: режим отрисовки тела вращения (точки, линии, полигоны); на стендах со столкновениями - увеличение массы
                case Keys.M:
                    if (cs != null)
                        cs.ChangeMass(0.1f);
                    else
                        flaskStand.NextMode();
                    break;
                // стенды 2 и 3: A, D - поворот вектора скорости, Z, X - модуль скорости, N - уменьшение массы
                case Keys.A:
                    if (cs != null)
                        cs.RotateVelocity(2f);
                    else
                        handled = false;
                    break;
                case Keys.D:
                    if (cs != null)
                        cs.RotateVelocity(-2f);
                    else
                        handled = false;
                    break;
                case Keys.Z:
                    if (cs != null)
                        cs.ChangeSpeed(-0.1f);
                    else
                        handled = false;
                    break;
                case Keys.X:
                    if (cs != null)
                        cs.ChangeSpeed(0.1f);
                    else
                        handled = false;
                    break;
                case Keys.N:
                    if (cs != null)
                        cs.ChangeMass(-0.1f);
                    else
                        handled = false;
                    break;
                // стенд 1: пробел - отпустить шар / вернуть шар на заданную высоту
                case Keys.Space:
                    if (currentStand == 0)
                        barrelStand.Action();
                    else if (cs != null)
                        cs.Launch();
                    else
                        handled = false;
                    break;
                // стенд 1: W и S - высота падения (стрелки вверх и вниз дублируют эти клавиши)
                case Keys.W:
                case Keys.Up:
                    if (currentStand == 0)
                        barrelStand.AdjustHeight(0.05f);
                    else
                        handled = false;
                    break;
                case Keys.S:
                case Keys.Down:
                    if (currentStand == 0)
                        barrelStand.AdjustHeight(-0.05f);
                    else
                        handled = false;
                    break;
                default:
                    handled = false;
                    break;
            }
            if (handled)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Рисование кадра (вызывается по таймеру главного окна).
        /// </summary>
        public void Render()
        {
            if (!isOpen)
                return;

            float dt = camera.Update();

            // звуки слышны только от того стенда, который сейчас на экране
            SoundEngine.Muted = currentStand != 0;
            barrelStand.Update(dt);
            SoundEngine.Muted = currentStand != 1;
            ballsStand.Update(dt);
            SoundEngine.Muted = currentStand != 2;
            wallStand.Update(dt);
            SoundEngine.Muted = false;
            flaskStand.Update(dt, StandX(3), StandTop, currentStand == 3);

            Gl.glClear(Gl.GL_COLOR_BUFFER_BIT | Gl.GL_DEPTH_BUFFER_BIT);

            camera.ApplyProjection(AnT.Width, AnT.Height);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glLoadIdentity();
            camera.ApplyView();
            CaptureCameraAxes();

            // направленный источник света, закрепленный в мире
            float[] lightPosition = { 0.3f, 1.0f, 0.6f, 0.0f };
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_POSITION, lightPosition);
            // зеленая подсветка окружения вспышкой химической реакции (стенд 4)
            flaskStand.ApplyLight();

            DrawHall();
            for (int i = 0; i < StandCount; i++)
                DrawStandBase(i);

            // содержимое стендов
            barrelStand.Draw(StandX(0), StandTop);
            ballsStand.Draw(StandX(1), StandTop);
            wallStand.Draw(StandX(2), StandTop);

            // прозрачные объекты рисуются в последнюю очередь
            flaskStand.Draw(StandX(3), StandTop);
            // взрыв над левой колбой: спрайт и искры рисуются после прозрачных объектов
            flaskStand.DrawEffects(camRight, camUp);

            DrawHud();

            Gl.glFlush();
            AnT.Invalidate();
        }

        // оси камеры в мировых координатах берутся из матрицы вида (вызывать сразу после camera.ApplyView()):
        // спрайт взрыва поворачивается к наблюдателю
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

        // зал: пол из плиток и задняя стена
        private void DrawHall()
        {
            const float tile = 2f;
            const int tilesX = 24;
            const int tilesZ = 10;
            float x0 = -tilesX * tile / 2f;
            float z0 = -tilesZ * tile / 2f;

            // одна плитка пола занимает одно повторение текстуры; цвета плиток чередуются (оттенок умножается на текстуру)
            Textured.Begin(GameTextures.Floor);
            Gl.glNormal3f(0f, 1f, 0f);
            Gl.glBegin(Gl.GL_QUADS);
            for (int i = 0; i < tilesX; i++)
            {
                for (int j = 0; j < tilesZ; j++)
                {
                    bool light = (i + j) % 2 == 0;
                    if (TextureManager.Enabled)
                    {
                        if (light)
                            Gl.glColor3f(1.0f, 1.0f, 1.0f);
                        else
                            Gl.glColor3f(0.82f, 0.84f, 0.83f);
                    }
                    else if (light)
                        Gl.glColor3f(0.30f, 0.32f, 0.31f);
                    else
                        Gl.glColor3f(0.25f, 0.27f, 0.26f);
                    float x = x0 + i * tile;
                    float z = z0 + j * tile;
                    Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x, 0f, z);
                    Gl.glTexCoord2f(0f, 1f); Gl.glVertex3f(x, 0f, z + tile);
                    Gl.glTexCoord2f(1f, 1f); Gl.glVertex3f(x + tile, 0f, z + tile);
                    Gl.glTexCoord2f(1f, 0f); Gl.glVertex3f(x + tile, 0f, z);
                }
            }
            Gl.glEnd();
            Textured.End();

            // задняя стена: 1 повторение текстуры на 3 единицы длины
            Textured.Begin(GameTextures.Wall);
            Textured.Color(0.36f, 0.40f, 0.39f, false);
            Textured.WallQuad(x0, 0f, -x0, 9f, z0, 1f / 9f);
            Textured.End();
        }

        // основание стенда и метки с номером (количество желтых кубиков равно номеру стенда)
        private void DrawStandBase(int index)
        {
            float x = StandX(index);

            Gl.glPushMatrix();
            Gl.glTranslatef(x, StandBaseHeight / 2f, 0f);
            Textured.Begin(GameTextures.StandBase);
            Textured.Color(0.38f, 0.40f, 0.43f, false);
            Textured.Box(StandWidth, StandBaseHeight, StandDepth, 0.5f);
            Textured.End();
            Gl.glPopMatrix();

            // рабочая поверхность
            Gl.glPushMatrix();
            Gl.glTranslatef(x, StandBaseHeight + 0.03f, 0f);
            Textured.Begin(GameTextures.StandTop);
            Textured.Color(0.55f, 0.57f, 0.58f, false);
            Textured.Box(StandWidth - 0.4f, 0.06f, StandDepth - 0.4f, 0.5f);
            Textured.End();
            Gl.glPopMatrix();

            // метки
            int count = index + 1;
            for (int i = 0; i < count; i++)
            {
                float mx = x + (i - (count - 1) / 2f) * 0.4f;
                Gl.glPushMatrix();
                // метки закреплены на передней грани основания, чтобы не мешать объектам на поверхности стенда
                Gl.glTranslatef(mx, StandBaseHeight / 2f, StandDepth / 2f + 0.05f);
                if (index == currentStand)
                    Gl.glColor3f(1.0f, 0.85f, 0.25f);
                else
                    Gl.glColor3f(0.55f, 0.47f, 0.18f);
                DrawBox(0.22f, 0.2f, 0.22f);
                Gl.glPopMatrix();
            }
        }

        // параллелепипед с центром в начале координат
        private static void DrawBox(float sx, float sy, float sz)
        {
            float x = sx / 2f;
            float y = sy / 2f;
            float z = sz / 2f;

            Gl.glBegin(Gl.GL_QUADS);
            Gl.glNormal3f(0f, 0f, 1f);
            Gl.glVertex3f(-x, -y, z);
            Gl.glVertex3f(x, -y, z);
            Gl.glVertex3f(x, y, z);
            Gl.glVertex3f(-x, y, z);
            Gl.glNormal3f(0f, 0f, -1f);
            Gl.glVertex3f(x, -y, -z);
            Gl.glVertex3f(-x, -y, -z);
            Gl.glVertex3f(-x, y, -z);
            Gl.glVertex3f(x, y, -z);
            Gl.glNormal3f(1f, 0f, 0f);
            Gl.glVertex3f(x, -y, z);
            Gl.glVertex3f(x, -y, -z);
            Gl.glVertex3f(x, y, -z);
            Gl.glVertex3f(x, y, z);
            Gl.glNormal3f(-1f, 0f, 0f);
            Gl.glVertex3f(-x, -y, -z);
            Gl.glVertex3f(-x, -y, z);
            Gl.glVertex3f(-x, y, z);
            Gl.glVertex3f(-x, y, -z);
            Gl.glNormal3f(0f, 1f, 0f);
            Gl.glVertex3f(-x, y, z);
            Gl.glVertex3f(x, y, z);
            Gl.glVertex3f(x, y, -z);
            Gl.glVertex3f(-x, y, -z);
            Gl.glNormal3f(0f, -1f, 0f);
            Gl.glVertex3f(-x, -y, -z);
            Gl.glVertex3f(x, -y, -z);
            Gl.glVertex3f(x, -y, z);
            Gl.glVertex3f(-x, -y, z);
            Gl.glEnd();
        }

        // ---------------------------------------------------------
        // ТЕКСТ НА ЭКРАНЕ (временная отладочная строка)
        // ---------------------------------------------------------

        // растровые шрифты GLUT поддерживают только латинские символы, поэтому строка на английском
        private void DrawHud()
        {
            // две строки: состояние и подсказка по клавишам
            string text;
            string hint;
            string[] extra = null;
            CollisionStand cs = CurrentCollisionStand();
            if (cs != null)
            {
                text = string.Format(CultureInfo.InvariantCulture, "Stand {0}/{1}   {2}   {3}",
                    currentStand + 1, StandCount, cs.StatusLine, camera.Orthographic ? "ortho" : "perspective");
                hint = "[1-4] stand [P] proj [Tab] ball [A/D] angle [Z/X] speed [N/M] mass [Space] launch [R] reset";
                extra = cs.InfoLines();
            }
            else if (currentStand == 3)
            {
                text = string.Format(CultureInfo.InvariantCulture,
                    "Stand {0}/{1}   mode: {2}   lift {3:F2}   tilt {4:F1}   {5}",
                    currentStand + 1, StandCount, flaskStand.ModeName, flaskStand.RightLift, flaskStand.RightTilt,
                    camera.Orthographic ? "ortho" : "perspective");
                hint = "[1-4] stand  [P] projection  [M] mode  [C] tilt, pour and return (explosion)";
            }
            else
            {
                text = string.Format(CultureInfo.InvariantCulture,
                    "Stand {0}/{1}   drop height {2:F2}   deformation {3:F2}   last impact v = {4:F1}   ball: {5}   {6}",
                    currentStand + 1, StandCount, barrelStand.DropHeight, barrelStand.T, barrelStand.LastImpactSpeed,
                    barrelStand.BallStateName, camera.Orthographic ? "ortho" : "perspective");
                hint = "[1-4] stand  [P] projection  [W/S] height  [Space] drop / pick up  [R] reset";
            }

            // двумерная проекция в пикселях
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();
            Gl.glOrtho(0, AnT.Width, 0, AnT.Height, -1, 1);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPushMatrix();
            Gl.glLoadIdentity();

            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glDisable(Gl.GL_DEPTH_TEST);
            Gl.glColor3f(1f, 1f, 1f);
            Gl.glRasterPos2f(10f, AnT.Height - 20f);
            foreach (char c in text)
                Glut.glutBitmapCharacter(Glut.GLUT_BITMAP_8_BY_13, c);
            Gl.glRasterPos2f(10f, 10f);
            string tex = TextureManager.StatusLine + "   [T] filter [Y] on/off [F5] reload";
            if (TextureManager.LastError != null)
                tex += "   ! " + TextureManager.LastError;
            foreach (char c in tex)
                Glut.glutBitmapCharacter(Glut.GLUT_BITMAP_8_BY_13, c);
            Gl.glRasterPos2f(10f, AnT.Height - 38f);
            foreach (char c in hint)
                Glut.glutBitmapCharacter(Glut.GLUT_BITMAP_8_BY_13, c);
            if (extra != null)
            {
                for (int i = 0; i < extra.Length; i++)
                {
                    Gl.glRasterPos2f(10f, AnT.Height - 56f - 18f * i);
                    foreach (char c in extra[i])
                        Glut.glutBitmapCharacter(Glut.GLUT_BITMAP_8_BY_13, c);
                }
            }
            Gl.glEnable(Gl.GL_DEPTH_TEST);
            Gl.glEnable(Gl.GL_LIGHTING);

            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glPopMatrix();
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glPopMatrix();
        }
    }
}
