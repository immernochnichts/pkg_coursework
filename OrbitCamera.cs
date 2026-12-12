using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Tao.OpenGl;

namespace StalkerOutOfPrimitives
{
    /// <summary>
    /// Орбитальная камера: наблюдатель движется по сфере вокруг точки, на которую направлен взгляд.
    /// Положение определяется тремя числами: азимутом (угол вокруг вертикальной оси),
    /// возвышением (угол над горизонтом) и расстоянием до точки.
    /// Управление: перемещение мыши с зажатой левой клавишей вращает камеру вокруг точки,
    /// колесо мыши изменяет расстояние. Точку, на которую направлен взгляд, можно плавно
    /// переместить (MoveTo), например при переключении между стендами.
    /// Поддерживаются перспективная и ортографическая проекции.
    /// </summary>
    public class OrbitCamera
    {
        // ---------------------------------------------------------
        // ПАРАМЕТРЫ КАМЕРЫ
        // ---------------------------------------------------------

        // точка, на которую направлен взгляд (текущая, она плавно приближается к заданной)
        public float TargetX = 0f;
        public float TargetY = 1f;
        public float TargetZ = 0f;

        // азимут в градусах: 0 - камера находится на стороне +Z и смотрит в сторону -Z
        public float Azimuth = 0f;

        // возвышение в градусах: 0 - камера на уровне точки, 90 - камера над точкой
        public float Elevation = 20f;

        // расстояние от камеры до точки
        public float Distance = 10f;

        // ограничения
        public float MinDistance = 3f;
        public float MaxDistance = 40f;
        public float MinElevation = 3f;
        public float MaxElevation = 89f;

        // чувствительность мыши (градусов на пиксель)
        public float MouseSensitivity = 0.4f;

        // скорость сглаживания перемещения точки взгляда (чем больше, тем быстрее)
        public float SmoothSpeed = 6f;

        // вертикальный угол обзора перспективной проекции (градусов)
        public float FieldOfView = 45f;

        // true - ортографическая проекция, false - перспективная
        public bool Orthographic = true;

        // ---------------------------------------------------------

        private Control view;

        // заданная точка взгляда
        private float desiredX = 0f;
        private float desiredY = 1f;
        private float desiredZ = 0f;

        // состояние перетаскивания мышью
        private bool dragging = false;
        private int lastMouseX = 0;
        private int lastMouseY = 0;

        private bool attached = false;
        private bool active = false;

        private Stopwatch stopwatch = new Stopwatch();
        private long lastTicks = 0;

        public OrbitCamera(Control viewControl)
        {
            view = viewControl;
        }

        /// <summary>
        /// Управление мышью включено (отключается, например, на время показа меню).
        /// </summary>
        public bool Active
        {
            get { return active; }
            set
            {
                active = value;
                if (!active)
                    dragging = false;
            }
        }

        // ---------------------------------------------------------
        // ПОДКЛЮЧЕНИЕ К ОБЛАСТИ ВЫВОДА
        // ---------------------------------------------------------

        public void Attach()
        {
            if (attached)
                return;
            view.MouseDown += new MouseEventHandler(View_MouseDown);
            view.MouseMove += new MouseEventHandler(View_MouseMove);
            view.MouseUp += new MouseEventHandler(View_MouseUp);
            view.MouseWheel += new MouseEventHandler(View_MouseWheel);
            attached = true;
            dragging = false;
            stopwatch.Reset();
            stopwatch.Start();
            lastTicks = 0;
            active = true;
        }

        public void Detach()
        {
            if (!attached)
                return;
            view.MouseDown -= new MouseEventHandler(View_MouseDown);
            view.MouseMove -= new MouseEventHandler(View_MouseMove);
            view.MouseUp -= new MouseEventHandler(View_MouseUp);
            view.MouseWheel -= new MouseEventHandler(View_MouseWheel);
            stopwatch.Stop();
            attached = false;
            active = false;
            dragging = false;
        }

        // ---------------------------------------------------------
        // ОБРАБОТКА МЫШИ
        // ---------------------------------------------------------

        private void View_MouseDown(object sender, MouseEventArgs e)
        {
            if (!active || e.Button != MouseButtons.Left)
                return;
            dragging = true;
            lastMouseX = e.X;
            lastMouseY = e.Y;
        }

        private void View_MouseMove(object sender, MouseEventArgs e)
        {
            if (!active || !dragging)
                return;

            int dx = e.X - lastMouseX;
            int dy = e.Y - lastMouseY;
            lastMouseX = e.X;
            lastMouseY = e.Y;

            // сцена "следует" за курсором
            Azimuth -= dx * MouseSensitivity;
            Elevation += dy * MouseSensitivity;
            if (Elevation > MaxElevation)
                Elevation = MaxElevation;
            if (Elevation < MinElevation)
                Elevation = MinElevation;
            if (Azimuth > 180f)
                Azimuth -= 360f;
            if (Azimuth < -180f)
                Azimuth += 360f;
        }

        private void View_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                dragging = false;
        }

        // колесо мыши: приближение и удаление
        private void View_MouseWheel(object sender, MouseEventArgs e)
        {
            if (!active)
                return;
            Distance *= (float)Math.Pow(0.9, e.Delta / 120.0);
            if (Distance < MinDistance)
                Distance = MinDistance;
            if (Distance > MaxDistance)
                Distance = MaxDistance;
        }

        // ---------------------------------------------------------
        // ПЕРЕМЕЩЕНИЕ ТОЧКИ ВЗГЛЯДА
        // ---------------------------------------------------------

        /// <summary>
        /// Задает новую точку, на которую будет направлен взгляд. При instant = false
        /// точка приближается к заданной плавно, иначе перемещается мгновенно.
        /// </summary>
        public void MoveTo(float x, float y, float z, bool instant)
        {
            desiredX = x;
            desiredY = y;
            desiredZ = z;
            if (instant)
            {
                TargetX = x;
                TargetY = y;
                TargetZ = z;
            }
        }

        /// <summary>
        /// Обновление камеры. Вызывается один раз за кадр. Возвращает время,
        /// прошедшее с предыдущего кадра (в секундах).
        /// </summary>
        public float Update()
        {
            long now = stopwatch.ElapsedTicks;
            float dt = (float)(now - lastTicks) / (float)Stopwatch.Frequency;
            lastTicks = now;
            if (dt > 0.1f)
                dt = 0.1f;

            // плавное приближение точки взгляда к заданной (экспоненциальное сглаживание)
            float k = 1f - (float)Math.Exp(-SmoothSpeed * dt);
            TargetX += (desiredX - TargetX) * k;
            TargetY += (desiredY - TargetY) * k;
            TargetZ += (desiredZ - TargetZ) * k;
            return dt;
        }

        // ---------------------------------------------------------
        // ПРИМЕНЕНИЕ КАМЕРЫ
        // ---------------------------------------------------------

        /// <summary>
        /// Устанавливает порт вывода и проекцию. Размер видимой области в ортографической
        /// проекции соответствует расстоянию до точки, поэтому колесо мыши
        /// приближает сцену в обеих проекциях.
        /// </summary>
        public void ApplyProjection(int width, int height)
        {
            if (width <= 0 || height <= 0)
                return;

            double aspect = (double)width / (double)height;
            Gl.glViewport(0, 0, width, height);
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glLoadIdentity();
            if (Orthographic)
            {
                double halfHeight = Distance * Math.Tan(FieldOfView * Math.PI / 360.0);
                double halfWidth = halfHeight * aspect;
                Gl.glOrtho(-halfWidth, halfWidth, -halfHeight, halfHeight, -50.0, 300.0);
            }
            else
            {
                Glu.gluPerspective(FieldOfView, aspect, 0.1, 300.0);
            }
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        /// <summary>
        /// Устанавливает матрицу вида. Вызывается после Gl.glLoadIdentity() в режиме GL_MODELVIEW.
        /// </summary>
        public void ApplyView()
        {
            double az = Azimuth * Math.PI / 180.0;
            double el = Elevation * Math.PI / 180.0;
            double cosEl = Math.Cos(el);

            double eyeX = TargetX + Distance * Math.Sin(az) * cosEl;
            double eyeY = TargetY + Distance * Math.Sin(el);
            double eyeZ = TargetZ + Distance * Math.Cos(az) * cosEl;

            Glu.gluLookAt(eyeX, eyeY, eyeZ, TargetX, TargetY, TargetZ, 0.0, 1.0, 0.0);
        }
    }
}
