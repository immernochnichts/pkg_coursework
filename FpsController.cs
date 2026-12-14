using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Tao.OpenGl;

namespace StalkerOutOfPrimitives
{
    /// <summary>
    /// FPS-управление камерой от первого лица: ходьба клавишами W, A, S, D (Shift - бег)
    /// и обзор мышью. Во время работы курсор скрыт и удерживается в центре области вывода,
    /// а смещение мыши относительно центра преобразуется в повороты камеры.
    /// Класс не зависит от конкретной сцены: сцена вызывает Update() и ApplyView()
    /// в каждом кадре.
    /// </summary>
    public class FpsController
    {
        // ---------------------------------------------------------
        // ПАРАМЕТРЫ КАМЕРЫ
        // ---------------------------------------------------------

        // положение глаз наблюдателя
        public float X = 0f;
        public float Y = 1.7f;
        public float Z = 8f;

        // угол поворота вокруг вертикальной оси (в градусах): 0 - взгляд вдоль оси -Z, положительные значения - поворот вправо
        public float Yaw = 0f;

        // угол наклона взгляда (в градусах): положительные значения - взгляд вверх
        public float Pitch = 0f;

        // скорость ходьбы (единиц в секунду) и множитель скорости при беге
        public float MoveSpeed = 4.0f;
        public float RunMultiplier = 2.0f;

        // чувствительность мыши (градусов на пиксель)
        public float MouseSensitivity = 0.15f;

        // границы перемещения по осям X и Z (относительно начала координат)
        public float LimitX = 19f;
        public float LimitZ = 19f;

        // ---------------------------------------------------------

        private Form ownerForm;
        private Control view;

        // нажатые клавиши
        private HashSet<Keys> pressed = new HashSet<Keys>();

        /// <summary>
        /// Нажатие клавиши, не относящейся к ходьбе (один раз за нажатие, без автоповтора), пока управление включено.
        /// Сцена использует его для действий: взрыв, восстановление и т. п.
        /// </summary>
        public event KeyEventHandler ActionKey;

        // таймер для вычисления времени между кадрами
        private Stopwatch stopwatch = new Stopwatch();
        private long lastTicks = 0;

        // обработчики событий подключены
        private bool attached = false;

        // управление включено (курсор захвачен)
        private bool active = false;

        // курсор скрыт
        private bool cursorHidden = false;

        public FpsController(Form form, Control viewControl)
        {
            ownerForm = form;
            view = viewControl;
        }

        /// <summary>
        /// Управление включено: камера реагирует на клавиши и мышь, курсор скрыт.
        /// Выключение возвращает курсор на экран (например, на время показа меню).
        /// </summary>
        public bool Active
        {
            get { return active; }
            set
            {
                if (value == active)
                    return;
                active = value;
                if (active && ownerForm.ContainsFocus)
                    CaptureMouse();
                else
                    ReleaseMouse();
                pressed.Clear();
            }
        }

        // ---------------------------------------------------------
        // ПОДКЛЮЧЕНИЕ К ОКНУ
        // ---------------------------------------------------------

        /// <summary>
        /// Подключает обработчики клавиатуры и мыши и включает управление.
        /// </summary>
        public void Attach()
        {
            if (attached)
                return;
            ownerForm.KeyDown += new KeyEventHandler(Form_KeyDown);
            ownerForm.KeyUp += new KeyEventHandler(Form_KeyUp);
            ownerForm.Deactivate += new EventHandler(Form_Deactivate);
            ownerForm.Activated += new EventHandler(Form_Activated);
            view.MouseMove += new MouseEventHandler(View_MouseMove);
            attached = true;

            stopwatch.Reset();
            stopwatch.Start();
            lastTicks = 0;
            pressed.Clear();

            active = false;
            Active = true;
        }

        /// <summary>
        /// Выключает управление и отключает обработчики.
        /// </summary>
        public void Detach()
        {
            if (!attached)
                return;
            Active = false;
            ownerForm.KeyDown -= new KeyEventHandler(Form_KeyDown);
            ownerForm.KeyUp -= new KeyEventHandler(Form_KeyUp);
            ownerForm.Deactivate -= new EventHandler(Form_Deactivate);
            ownerForm.Activated -= new EventHandler(Form_Activated);
            view.MouseMove -= new MouseEventHandler(View_MouseMove);
            stopwatch.Stop();
            attached = false;
        }

        // ---------------------------------------------------------
        // ЗАХВАТ КУРСОРА
        // ---------------------------------------------------------

        // центр области вывода в экранных координатах
        private Point ViewCenter()
        {
            return view.PointToScreen(new Point(view.Width / 2, view.Height / 2));
        }

        private void CaptureMouse()
        {
            if (!cursorHidden)
            {
                Cursor.Hide();
                cursorHidden = true;
            }
            Cursor.Position = ViewCenter();
        }

        private void ReleaseMouse()
        {
            if (cursorHidden)
            {
                Cursor.Show();
                cursorHidden = false;
            }
        }

        // при переключении на другое окно курсор возвращается на экран
        private void Form_Deactivate(object sender, EventArgs e)
        {
            pressed.Clear();
            ReleaseMouse();
        }

        // при возвращении в окно курсор снова захватывается
        private void Form_Activated(object sender, EventArgs e)
        {
            if (active)
                CaptureMouse();
        }

        // ---------------------------------------------------------
        // ОБРАБОТКА ВВОДА
        // ---------------------------------------------------------

        private void Form_KeyDown(object sender, KeyEventArgs e)
        {
            if (!active)
                return;
            bool firstPress = pressed.Add(e.KeyCode);
            // клавиши движения обрабатываются полностью
            if (e.KeyCode == Keys.W || e.KeyCode == Keys.A || e.KeyCode == Keys.S || e.KeyCode == Keys.D)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (firstPress && ActionKey != null)
            {
                ActionKey(this, e);
            }
        }

        private void Form_KeyUp(object sender, KeyEventArgs e)
        {
            pressed.Remove(e.KeyCode);
        }

        // обзор мышью
        private void View_MouseMove(object sender, MouseEventArgs e)
        {
            if (!active || !cursorHidden)
                return;

            Point center = ViewCenter();
            Point cursor = Cursor.Position;
            int dx = cursor.X - center.X;
            int dy = cursor.Y - center.Y;
            // событие вызвано возвратом курсора в центр
            if (dx == 0 && dy == 0)
                return;

            Yaw += dx * MouseSensitivity;
            Pitch -= dy * MouseSensitivity;
            if (Pitch > 89f)
                Pitch = 89f;
            if (Pitch < -89f)
                Pitch = -89f;
            // угол поворота хранится в пределах от -180 до 180 градусов
            if (Yaw > 180f)
                Yaw -= 360f;
            if (Yaw < -180f)
                Yaw += 360f;

            // возвращаем курсор в центр
            Cursor.Position = center;
        }

        // ---------------------------------------------------------
        // ОБНОВЛЕНИЕ И ПРИМЕНЕНИЕ КАМЕРЫ
        // ---------------------------------------------------------

        /// <summary>
        /// Перемещает камеру с учетом нажатых клавиш и времени, прошедшего с предыдущего кадра.
        /// Вызывается один раз за кадр.
        /// </summary>
        public void Update()
        {
            long now = stopwatch.ElapsedTicks;
            float dt = (float)(now - lastTicks) / (float)Stopwatch.Frequency;
            lastTicks = now;
            // ограничиваем шаг, чтобы после паузы камера не совершала скачок
            if (dt > 0.1f)
                dt = 0.1f;

            if (!active)
                return;

            // направление движения: вперед/назад и вправо/влево
            float forward = 0f;
            float strafe = 0f;
            if (pressed.Contains(Keys.W))
                forward += 1f;
            if (pressed.Contains(Keys.S))
                forward -= 1f;
            if (pressed.Contains(Keys.D))
                strafe += 1f;
            if (pressed.Contains(Keys.A))
                strafe -= 1f;

            if (forward == 0f && strafe == 0f)
                return;

            // по диагонали скорость не должна увеличиваться
            float length = (float)Math.Sqrt(forward * forward + strafe * strafe);
            forward /= length;
            strafe /= length;

            float speed = MoveSpeed;
            if (pressed.Contains(Keys.ShiftKey))
                speed *= RunMultiplier;

            double yaw = Yaw * Math.PI / 180.0;
            // единичные векторы "вперед" и "вправо" в горизонтальной плоскости
            float forwardX = (float)Math.Sin(yaw);
            float forwardZ = (float)-Math.Cos(yaw);
            float rightX = (float)Math.Cos(yaw);
            float rightZ = (float)Math.Sin(yaw);

            X += (forwardX * forward + rightX * strafe) * speed * dt;
            Z += (forwardZ * forward + rightZ * strafe) * speed * dt;

            // не выходим за границы сцены
            if (X > LimitX)
                X = LimitX;
            if (X < -LimitX)
                X = -LimitX;
            if (Z > LimitZ)
                Z = LimitZ;
            if (Z < -LimitZ)
                Z = -LimitZ;
        }

        /// <summary>
        /// Устанавливает матрицу вида по текущему положению и углам камеры.
        /// Вызывается после Gl.glLoadIdentity() в режиме GL_MODELVIEW.
        /// </summary>
        public void ApplyView()
        {
            double yaw = Yaw * Math.PI / 180.0;
            double pitch = Pitch * Math.PI / 180.0;
            double cosPitch = Math.Cos(pitch);

            // точка, на которую направлен взгляд
            double lookX = X + Math.Sin(yaw) * cosPitch;
            double lookY = Y + Math.Sin(pitch);
            double lookZ = Z - Math.Cos(yaw) * cosPitch;

            Glu.gluLookAt(X, Y, Z, lookX, lookY, lookZ, 0.0, 1.0, 0.0);
        }
    }
}
