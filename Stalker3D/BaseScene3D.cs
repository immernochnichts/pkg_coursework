using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Tao.OpenGl;
using Tao.Platform.Windows;
using StalkerOutOfPrimitives;
using StalkerOutOfPrimitives.Gfx;

namespace Stalker3D
{
    /// <summary>
    /// Базовая 3D сцена: пол, несколько простых геометрических объектов
    /// (параллелепипеды, сфера, цилиндр, конус, пирамида) и простое освещение
    /// (один направленный источник света и фоновое освещение).
    /// По сцене можно ходить с помощью FPS-управления (класс FpsController).
    /// Все объекты строятся из примитивов OpenGL и функций библиотеки GLU.
    /// </summary>
    public class BaseScene3D
    {
        private SimpleOpenGlControl AnT;
        private FpsController fps;

        // квадрик для построения сферы, цилиндра, конуса и дисков
        private Glu.GLUquadric quadric;

        private bool isOpen = false;

        public BaseScene3D(SimpleOpenGlControl openGlControl, FpsController controller)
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
            set { fps.Active = value && isOpen; }
        }

        // ---------------------------------------------------------
        // ОТКРЫТИЕ И ЗАКРЫТИЕ СЦЕНЫ
        // ---------------------------------------------------------

        /// <summary>
        /// Открывает сцену: настраивает состояние OpenGL (глубина, освещение, проекция),
        /// ставит камеру в начальное положение и включает управление.
        /// </summary>
        public void Open()
        {
            if (isOpen)
                return;

            // цвет неба
            Gl.glClearColor(0.55f, 0.62f, 0.68f, 1.0f);

            // тест глубины, чтобы ближние объекты закрывали дальние
            Gl.glEnable(Gl.GL_DEPTH_TEST);
            Gl.glShadeModel(Gl.GL_SMOOTH);

            // освещение: цвет объектов задается функцией glColor
            Gl.glEnable(Gl.GL_LIGHTING);
            Gl.glEnable(Gl.GL_LIGHT0);
            Gl.glEnable(Gl.GL_COLOR_MATERIAL);
            Gl.glColorMaterial(Gl.GL_FRONT_AND_BACK, Gl.GL_AMBIENT_AND_DIFFUSE);
            Gl.glEnable(Gl.GL_NORMALIZE);

            // параметры источника света
            float[] ambient = { 0.30f, 0.30f, 0.30f, 1.0f };
            float[] diffuse = { 0.90f, 0.88f, 0.80f, 1.0f };
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_AMBIENT, ambient);
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_DIFFUSE, diffuse);

            // объект для построения квадрик
            quadric = Glu.gluNewQuadric();
            Glu.gluQuadricNormals(quadric, Glu.GLU_SMOOTH);

            // камера в начальном положении
            fps.X = 0f;
            fps.Y = 1.7f;
            fps.Z = 12f;
            fps.Yaw = 0f;
            fps.Pitch = 0f;

            SetPerspective();
            AnT.Resize += new EventHandler(AnT_Resize);

            isOpen = true;

            // включаем FPS-управление
            fps.Attach();
        }

        /// <summary>
        /// Закрывает сцену и возвращает состояние OpenGL, необходимое 2D сцене.
        /// </summary>
        public void Close()
        {
            if (!isOpen)
                return;

            fps.Detach();
            AnT.Resize -= new EventHandler(AnT_Resize);

            Glu.gluDeleteQuadric(quadric);

            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glDisable(Gl.GL_LIGHT0);
            Gl.glDisable(Gl.GL_DEPTH_TEST);

            isOpen = false;
        }

        // ---------------------------------------------------------
        // ПРОЕКЦИЯ
        // ---------------------------------------------------------

        // установка перспективной проекции по размерам элемента AnT
        private void SetPerspective()
        {
            if (AnT.Width <= 0 || AnT.Height <= 0)
                return;

            Gl.glViewport(0, 0, AnT.Width, AnT.Height);
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glLoadIdentity();
            Glu.gluPerspective(60.0, (double)AnT.Width / (double)AnT.Height, 0.1, 200.0);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glLoadIdentity();
        }

        private void AnT_Resize(object sender, EventArgs e)
        {
            SetPerspective();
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

            // перемещаем камеру
            fps.Update();

            Gl.glClear(Gl.GL_COLOR_BUFFER_BIT | Gl.GL_DEPTH_BUFFER_BIT);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glLoadIdentity();

            // положение и направление камеры
            fps.ApplyView();

            // направленный источник света, закрепленный в мире (после установки камеры)
            float[] lightPosition = { 0.4f, 1.0f, 0.3f, 0.0f };
            Gl.glLightfv(Gl.GL_LIGHT0, Gl.GL_POSITION, lightPosition);

            DrawFloor();
            DrawObjects();

            Gl.glFlush();
            AnT.Invalidate();
        }

        // ---------------------------------------------------------
        // ПОЛ
        // ---------------------------------------------------------

        // пол: шахматное поле из квадратных плиток, нормаль направлена вверх
        private void DrawFloor()
        {
            const int tiles = 20;
            const float tileSize = 2.0f;
            float start = -tiles * tileSize / 2f;

            Textured.Begin(GameTextures.Ground);
            Gl.glNormal3f(0f, 1f, 0f);
            Gl.glBegin(Gl.GL_QUADS);
            for (int i = 0; i < tiles; i++)
            {
                for (int j = 0; j < tiles; j++)
                {
                    bool light = (i + j) % 2 == 0;
                    if (TextureManager.Enabled)
                        Gl.glColor3f(light ? 1.0f : 0.8f, light ? 1.0f : 0.8f, light ? 1.0f : 0.8f);
                    else if (light)
                        Gl.glColor3f(0.42f, 0.46f, 0.40f);
                    else
                        Gl.glColor3f(0.30f, 0.34f, 0.29f);

                    float x0 = start + i * tileSize;
                    float z0 = start + j * tileSize;
                    Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x0, 0f, z0);
                    Gl.glTexCoord2f(0f, 1f); Gl.glVertex3f(x0, 0f, z0 + tileSize);
                    Gl.glTexCoord2f(1f, 1f); Gl.glVertex3f(x0 + tileSize, 0f, z0 + tileSize);
                    Gl.glTexCoord2f(1f, 0f); Gl.glVertex3f(x0 + tileSize, 0f, z0);
                }
            }
            Gl.glEnd();
            Textured.End();
        }

        // ---------------------------------------------------------
        // ОБЪЕКТЫ
        // ---------------------------------------------------------

        private void DrawObjects()
        {
            // красный куб
            Gl.glPushMatrix();
            Gl.glTranslatef(-4f, 0.75f, -4f);
            Gl.glRotatef(25f, 0f, 1f, 0f);
            Gl.glColor3f(0.80f, 0.20f, 0.18f);
            DrawBox(1.5f, 1.5f, 1.5f);
            Gl.glPopMatrix();

            // синяя сфера
            Gl.glPushMatrix();
            Gl.glTranslatef(0f, 1f, -8f);
            Gl.glColor3f(0.20f, 0.35f, 0.85f);
            Glu.gluSphere(quadric, 1.0, 32, 24);
            Gl.glPopMatrix();

            // желтый цилиндр с крышкой (ось цилиндра направлена вверх)
            Gl.glPushMatrix();
            Gl.glTranslatef(5f, 0f, -5f);
            Gl.glRotatef(-90f, 1f, 0f, 0f);
            Gl.glColor3f(0.90f, 0.78f, 0.20f);
            Glu.gluCylinder(quadric, 0.7, 0.7, 2.2, 32, 1);
            Gl.glTranslatef(0f, 0f, 2.2f);
            Glu.gluDisk(quadric, 0.0, 0.7, 32, 1);
            Gl.glPopMatrix();

            // зеленый конус
            Gl.glPushMatrix();
            Gl.glTranslatef(-9f, 0f, -2f);
            Gl.glRotatef(-90f, 1f, 0f, 0f);
            Gl.glColor3f(0.20f, 0.65f, 0.30f);
            Glu.gluCylinder(quadric, 1.0, 0.0, 2.6, 32, 1);
            Gl.glPopMatrix();

            // оранжевая пирамида
            Gl.glPushMatrix();
            Gl.glTranslatef(9f, 0f, -11f);
            Gl.glColor3f(0.90f, 0.50f, 0.15f);
            DrawPyramid(2.4f, 2.8f);
            Gl.glPopMatrix();

            // длинная серая стена
            Gl.glPushMatrix();
            Gl.glTranslatef(0f, 1.5f, -17f);
            Gl.glColor3f(0.55f, 0.55f, 0.58f);
            DrawBox(14f, 3f, 0.6f);
            Gl.glPopMatrix();
        }

        // параллелепипед с центром в начале координат (для каждой грани задается нормаль)
        private void DrawBox(float sx, float sy, float sz)
        {
            float x = sx / 2f;
            float y = sy / 2f;
            float z = sz / 2f;

            Gl.glBegin(Gl.GL_QUADS);
            // передняя грань
            Gl.glNormal3f(0f, 0f, 1f);
            Gl.glVertex3f(-x, -y, z);
            Gl.glVertex3f(x, -y, z);
            Gl.glVertex3f(x, y, z);
            Gl.glVertex3f(-x, y, z);
            // задняя грань
            Gl.glNormal3f(0f, 0f, -1f);
            Gl.glVertex3f(x, -y, -z);
            Gl.glVertex3f(-x, -y, -z);
            Gl.glVertex3f(-x, y, -z);
            Gl.glVertex3f(x, y, -z);
            // правая грань
            Gl.glNormal3f(1f, 0f, 0f);
            Gl.glVertex3f(x, -y, z);
            Gl.glVertex3f(x, -y, -z);
            Gl.glVertex3f(x, y, -z);
            Gl.glVertex3f(x, y, z);
            // левая грань
            Gl.glNormal3f(-1f, 0f, 0f);
            Gl.glVertex3f(-x, -y, -z);
            Gl.glVertex3f(-x, -y, z);
            Gl.glVertex3f(-x, y, z);
            Gl.glVertex3f(-x, y, -z);
            // верхняя грань
            Gl.glNormal3f(0f, 1f, 0f);
            Gl.glVertex3f(-x, y, z);
            Gl.glVertex3f(x, y, z);
            Gl.glVertex3f(x, y, -z);
            Gl.glVertex3f(-x, y, -z);
            // нижняя грань
            Gl.glNormal3f(0f, -1f, 0f);
            Gl.glVertex3f(-x, -y, -z);
            Gl.glVertex3f(x, -y, -z);
            Gl.glVertex3f(x, -y, z);
            Gl.glVertex3f(-x, -y, z);
            Gl.glEnd();
        }

        // четырехугольная пирамида: основание лежит на плоскости y = 0, вершина над центром основания
        private void DrawPyramid(float baseSize, float height)
        {
            float h = baseSize / 2f;
            // четыре боковые грани (обход вершин против часовой стрелки при взгляде снаружи)
            DrawTriangle(-h, 0f, h, h, 0f, h, 0f, height, 0f);
            DrawTriangle(h, 0f, h, h, 0f, -h, 0f, height, 0f);
            DrawTriangle(h, 0f, -h, -h, 0f, -h, 0f, height, 0f);
            DrawTriangle(-h, 0f, -h, -h, 0f, h, 0f, height, 0f);

            // основание
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glNormal3f(0f, -1f, 0f);
            Gl.glVertex3f(-h, 0f, -h);
            Gl.glVertex3f(h, 0f, -h);
            Gl.glVertex3f(h, 0f, h);
            Gl.glVertex3f(-h, 0f, h);
            Gl.glEnd();
        }

        // треугольник, нормаль вычисляется как векторное произведение его сторон
        private void DrawTriangle(float x1, float y1, float z1, float x2, float y2, float z2, float x3, float y3, float z3)
        {
            float ux = x2 - x1, uy = y2 - y1, uz = z2 - z1;
            float vx = x3 - x1, vy = y3 - y1, vz = z3 - z1;
            float nx = uy * vz - uz * vy;
            float ny = uz * vx - ux * vz;
            float nz = ux * vy - uy * vx;

            Gl.glBegin(Gl.GL_TRIANGLES);
            Gl.glNormal3f(nx, ny, nz);
            Gl.glVertex3f(x1, y1, z1);
            Gl.glVertex3f(x2, y2, z2);
            Gl.glVertex3f(x3, y3, z3);
            Gl.glEnd();
        }
    }
}
