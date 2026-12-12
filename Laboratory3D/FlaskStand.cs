using System;
using Tao.OpenGl;

namespace Laboratory3D
{
    /// <summary>
    /// Функция варианта 20: Y = 0.1 * ln(x + 1) * (x - 3)^2 на отрезке [a, b], n = 30.
    /// </summary>
    public static class VariantFunction
    {
        public const double A = -0.5;
        public const double B = 8.0;
        public const int N = 30;

        public static double F(double x)
        {
            return 0.1 * Math.Log(x + 1) * ((x - 3) * (x - 3));
        }
    }

    /// <summary>
    /// Стенд 4: тела вращения. Две колбы (образующая комбинированная: плоское дно, кривая функции варианта,
    /// прямое горлышко и выступ по краю горлышка) и отдельно стоящее тело вращения, построенное
    /// строго по функции варианта на всем отрезке [a, b]. Тела пока неподвижны.
    /// </summary>
    public class FlaskStand
    {
        // размеры колбы
        private const double BaseRadius = 0.85;     // радиус основания
        private const double BodyHeight = 1.1;      // высота корпуса (участок кривой)
        private const double NeckTop = 1.8;         // высота верхнего края горлышка
        private const int CurveSteps = 24;          // количество отрезков кривой
        private const int NeckSteps = 5;            // количество отрезков горлышка

        // положение объектов относительно центра стенда по оси X
        private const float LeftFlaskX = -2.05f;
        private const float RightFlaskX = -0.15f;
        private const float VariantBodyX = 2.1f;

        // масштаб тела по варианту (исходная высота равна b - a = 8.5, наибольший радиус - около 5.5)
        private const float VariantBodyScale = 0.18f;

        // режимы отрисовки: 0 - точки, 1 - линии, 2 - полигоны (стекло)
        public int RenderMode = 2;

        // ---------------------------------------------------------
        // ПОДЪЕМ И НАКЛОН ПРАВОЙ КОЛБЫ
        // ---------------------------------------------------------

        // конечное положение: высота подъема и угол наклона (положительный угол - наклон в сторону левой колбы)
        public const float MaxLift = 2.0f;
        public const float MaxTilt = 65f;

        // время полного подъема и полного наклона при автоматическом движении (секунды)
        private const float LiftTime = 1.2f;
        private const float TiltTime = 1.6f;

        // степень подъема и наклона от 0 (исходное положение) до 1 (конечное положение)
        private float liftProgress = 0f;
        private float tiltProgress = 0f;

        // автоматическое движение: 0 - нет, 1 - подъем и наклон, -1 - возврат в исходное положение
        private int autoDirection = 0;

        /// <summary>Текущая высота подъема правой колбы.</summary>
        public float RightLift
        {
            get { return MaxLift * SmootherStep(liftProgress); }
        }

        /// <summary>Текущий угол наклона правой колбы (градусы).</summary>
        public float RightTilt
        {
            get { return MaxTilt * SmootherStep(tiltProgress); }
        }

        // плавное изменение от 0 до 1 с замедлением в начале и в конце
        private static float SmootherStep(float x)
        {
            if (x < 0f)
                x = 0f;
            if (x > 1f)
                x = 1f;
            return x * x * x * (x * (x * 6f - 15f) + 10f);
        }

        private static float Clamp01(float x)
        {
            if (x < 0f)
                return 0f;
            if (x > 1f)
                return 1f;
            return x;
        }

        /// <summary>
        /// Подъем (delta > 0) или опускание (delta < 0) правой колбы вручную.
        /// </summary>
        public void LiftBy(float delta)
        {
            autoDirection = 0;
            liftProgress = Clamp01(liftProgress + delta);
        }

        /// <summary>
        /// Наклон (delta > 0, в сторону левой колбы) или возврат (delta < 0) правой колбы вручную.
        /// </summary>
        public void TiltBy(float delta)
        {
            autoDirection = 0;
            tiltProgress = Clamp01(tiltProgress + delta);
        }

        /// <summary>
        /// Комбинированное преобразование: подъем с последующим наклоном; повторное нажатие
        /// возвращает колбу в исходное положение (сначала выпрямление, затем опускание).
        /// Нажатие во время движения меняет направление движения на противоположное.
        /// </summary>
        public void ToggleCombined()
        {
            if (autoDirection != 0)
            {
                autoDirection = -autoDirection;
                return;
            }
            // если колба ближе к исходному положению - поднимаем, иначе - возвращаем
            float progress = (liftProgress + tiltProgress) / 2f;
            autoDirection = progress < 0.5f ? 1 : -1;
        }

        /// <summary>
        /// Обновление автоматического движения правой колбы.
        /// </summary>
        public void Update(float dt)
        {
            if (autoDirection > 0)
            {
                // сначала подъем, затем наклон
                if (liftProgress < 1f)
                    liftProgress = Clamp01(liftProgress + dt / LiftTime);
                else if (tiltProgress < 1f)
                    tiltProgress = Clamp01(tiltProgress + dt / TiltTime);
                else
                    autoDirection = 0;
            }
            else if (autoDirection < 0)
            {
                // сначала возврат наклона, затем опускание
                if (tiltProgress > 0f)
                    tiltProgress = Clamp01(tiltProgress - dt / TiltTime);
                else if (liftProgress > 0f)
                    liftProgress = Clamp01(liftProgress - dt / LiftTime);
                else
                    autoDirection = 0;
            }
        }

        private BodyView flask;
        private BodyView variantBody;

        public string ModeName
        {
            get
            {
                if (RenderMode == 0)
                    return "points";
                if (RenderMode == 1)
                    return "lines";
                return "surface";
            }
        }

        // ---------------------------------------------------------
        // СОЗДАНИЕ
        // ---------------------------------------------------------

        /// <summary>
        /// Строит образующие и тела вращения, создает дисплейные списки (требуется активный контекст OpenGL).
        /// </summary>
        public void Create()
        {
            flask = new BodyView(CreateFlaskBody());
            variantBody = new BodyView(CreateVariantBody());
        }

        public void Destroy()
        {
            if (flask != null)
                flask.Destroy();
            if (variantBody != null)
                variantBody.Destroy();
        }

        // переключение режима отрисовки
        public void NextMode()
        {
            RenderMode = (RenderMode + 1) % 3;
        }

        // ---------------------------------------------------------
        // ОБРАЗУЮЩИЕ
        // ---------------------------------------------------------

        /// <summary>
        /// Образующая колбы (от дна к горлышку): дно, кривая функции варианта, горлышко, выступ.
        /// Корпус строится по участку кривой от узла i = 22 до правого конца отрезка (x = b),
        /// на котором функция монотонно возрастает: радиус корпуса уменьшается от основания к горлышку.
        /// </summary>
        private static RevolutionBody CreateFlaskBody()
        {
            RevolutionBody body = new RevolutionBody();

            // узел 22 разбиения отрезка [a, b] на n частей: xNeck = a + 22 * h
            double step = (VariantFunction.B - VariantFunction.A) / VariantFunction.N;
            double xNeck = VariantFunction.A + 22 * step;

            // масштабы: радиус основания и высота корпуса
            double kr = BaseRadius / VariantFunction.F(VariantFunction.B);
            double kh = BodyHeight / (VariantFunction.B - xNeck);

            // плоское дно: центр и край (край задан дважды, чтобы между дном и корпусом было четкое ребро)
            body.AddPoint(0, 0);
            body.AddPoint(BaseRadius, 0);

            // корпус: кривая Y = f(x) от x = b (основание) до x = xNeck (горлышко)
            for (int m = 0; m <= CurveSteps; m++)
            {
                double x = VariantFunction.B - (VariantFunction.B - xNeck) * m / CurveSteps;
                body.AddPoint(kr * VariantFunction.F(x), kh * (VariantFunction.B - x));
            }

            // горлышко: прямой участок
            double rNeck = kr * VariantFunction.F(xNeck);
            for (int k = 1; k <= NeckSteps; k++)
            {
                body.AddPoint(rNeck, BodyHeight + (NeckTop - BodyHeight) * k / NeckSteps);
            }

            // выступ по краю горлышка
            body.AddPoint(rNeck + 0.05, NeckTop + 0.03);
            body.AddPoint(rNeck + 0.05, NeckTop + 0.09);
            body.AddPoint(rNeck, NeckTop + 0.12);

            body.Build();
            return body;
        }

        /// <summary>
        /// Тело вращения строго по варианту: образующая задается функцией Y = f(x) на всем отрезке [a, b]
        /// в n + 1 узлах Xi = a + i * h, h = (b - a) / n, Yi = f(Xi). Расстояние до оси равно Yi
        /// (на участке x &lt; 0 функция отрицательна, но поверхность вращения при этом определяется модулем Yi),
        /// положение вдоль оси равно Xi.
        /// </summary>
        private static RevolutionBody CreateVariantBody()
        {
            RevolutionBody body = new RevolutionBody();

            double h = (VariantFunction.B - VariantFunction.A) / VariantFunction.N;
            for (int i = 0; i <= VariantFunction.N; i++)
            {
                double x = VariantFunction.A + i * h;
                body.AddPoint(VariantFunction.F(x), x);
            }

            body.Build();
            return body;
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Рисует тела. standX - координата центра стенда по оси X, standTop - высота его поверхности.
        /// Должен вызываться после отрисовки непрозрачных объектов, так как поверхности прозрачные.
        /// </summary>
        public void Draw(float standX, float standTop)
        {
            // две колбы
            DrawBody(flask, standX + LeftFlaskX, standTop, 0f, 0f, 1f, 0.65f, 0.85f, 0.92f);
            // правая колба: подъем и наклон
            DrawBody(flask, standX + RightFlaskX, standTop, RightLift, RightTilt, 1f, 0.65f, 0.85f, 0.92f);

            // тело по варианту: нижний узел (x = a) находится ниже начала координат, поэтому тело приподнимается
            float lift = (float)(-VariantFunction.A * VariantBodyScale);
            DrawBody(variantBody, standX + VariantBodyX, standTop + lift, 0f, 0f, VariantBodyScale, 0.95f, 0.75f, 0.35f);
        }

        private void DrawBody(BodyView body, float x, float y, float lift, float tilt, float scale, float r, float g, float b)
        {
            Gl.glPushMatrix();
            // перенос в точку стоянки тела
            Gl.glTranslatef(x, y, 0f);
            // подъем тела
            if (lift != 0f)
                Gl.glTranslatef(0f, lift, 0f);
            // наклон тела вокруг оси Z (оси, направленной на наблюдателя)
            if (tilt != 0f)
                Gl.glRotatef(tilt, 0f, 0f, 1f);
            // ось вращения тела направлена вдоль оси Z, поэтому поворачиваем его так, чтобы она стала вертикальной
            Gl.glRotatef(-90f, 1f, 0f, 0f);
            if (scale != 1f)
                Gl.glScalef(scale, scale, scale);

            switch (RenderMode)
            {
                case 0:
                    // точки
                    Gl.glDisable(Gl.GL_LIGHTING);
                    Gl.glPointSize(4f);
                    Gl.glColor3f(1.0f, 0.70f, 0.25f);
                    Gl.glCallList(body.ListPoints);
                    Gl.glEnable(Gl.GL_LIGHTING);
                    break;

                case 1:
                    // линии
                    Gl.glDisable(Gl.GL_LIGHTING);
                    Gl.glLineWidth(1f);
                    Gl.glColor3f(0.45f, 0.70f, 0.95f);
                    Gl.glCallList(body.ListLines);
                    Gl.glEnable(Gl.GL_LIGHTING);
                    break;

                default:
                    DrawGlass(body, r, g, b);
                    break;
            }

            Gl.glPopMatrix();
        }

        // стеклянная поверхность: полупрозрачная, с бликом; сначала рисуются задние грани, затем передние
        private void DrawGlass(BodyView body, float r, float g, float b)
        {
            float[] specular = { 0.9f, 0.9f, 0.9f, 1.0f };
            float[] noSpecular = { 0.0f, 0.0f, 0.0f, 1.0f };
            Gl.glMaterialfv(Gl.GL_FRONT_AND_BACK, Gl.GL_SPECULAR, specular);
            Gl.glMaterialf(Gl.GL_FRONT_AND_BACK, Gl.GL_SHININESS, 70f);

            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glEnable(Gl.GL_CULL_FACE);
            Gl.glColor4f(r, g, b, 0.38f);

            // задние грани
            Gl.glCullFace(Gl.GL_FRONT);
            Gl.glCallList(body.ListSurface);
            // передние грани
            Gl.glCullFace(Gl.GL_BACK);
            Gl.glCallList(body.ListSurface);

            Gl.glDisable(Gl.GL_CULL_FACE);
            Gl.glDisable(Gl.GL_BLEND);
            Gl.glMaterialfv(Gl.GL_FRONT_AND_BACK, Gl.GL_SPECULAR, noSpecular);
        }

        // ---------------------------------------------------------
        // ТЕЛО ВРАЩЕНИЯ С ДИСПЛЕЙНЫМИ СПИСКАМИ
        // ---------------------------------------------------------

        /// <summary>
        /// Тело вращения и три дисплейных списка (точки, линии, полигоны).
        /// </summary>
        private class BodyView
        {
            public int ListPoints;
            public int ListLines;
            public int ListSurface;

            public BodyView(RevolutionBody body)
            {
                ListPoints = Gl.glGenLists(1);
                Gl.glNewList(ListPoints, Gl.GL_COMPILE);
                body.DrawPoints();
                Gl.glEndList();

                ListLines = Gl.glGenLists(1);
                Gl.glNewList(ListLines, Gl.GL_COMPILE);
                body.DrawLines();
                Gl.glEndList();

                ListSurface = Gl.glGenLists(1);
                Gl.glNewList(ListSurface, Gl.GL_COMPILE);
                body.DrawSurface();
                Gl.glEndList();
            }

            public void Destroy()
            {
                Gl.glDeleteLists(ListPoints, 1);
                Gl.glDeleteLists(ListLines, 1);
                Gl.glDeleteLists(ListSurface, 1);
            }
        }
    }
}
