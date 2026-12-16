using System;
using Tao.OpenGl;
using lab15_stasyuk;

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
    /// строго по функции варианта на всем отрезке [a, b]. В колбах налита жидкость (она жестко связана с колбой
    /// и при наклоне не переливается). По клавише запускается полная анимация: правая колба поднимается, наклоняется над левой
    /// и возвращается на место; на полпути обратно над левой колбой происходит небольшой химический взрыв
    /// (система частиц, спрайт и звук из лабораторной работы 15).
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
        // АНИМАЦИЯ ПРАВОЙ КОЛБЫ
        // ---------------------------------------------------------

        // конечное положение: высота подъема и угол наклона (положительный угол - наклон в сторону левой колбы)
        public const float MaxLift = 2.0f;
        public const float MaxTilt = 65f;

        // время полного подъема и полного наклона (секунды)
        private const float LiftTime = 1.2f;
        private const float TiltTime = 1.6f;

        // степень подъема и наклона от 0 (исходное положение) до 1 (конечное положение)
        private float liftProgress = 0f;
        private float tiltProgress = 0f;

        // направление анимации: 0 - стоит, 1 - подъем и наклон, -1 - возврат в исходное положение
        private int autoDirection = 0;

        // взрыв при возврате уже произошел
        private bool explosionFired = false;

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

        /// <summary>Анимация идет.</summary>
        public bool IsAnimating
        {
            get { return autoDirection != 0; }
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
        /// Запуск полной анимации: подъем правой колбы, наклон над левой, затем возврат (сначала выпрямление, затем
        /// опускание). Пока анимация идет, повторное нажатие игнорируется.
        /// </summary>
        public void StartAnimation()
        {
            if (autoDirection != 0)
                return;
            autoDirection = 1;
            explosionFired = false;
        }

        /// <summary>
        /// Обновление анимации и эффектов. standX - координата центра стенда, standTop - высота его поверхности,
        /// audible - стенд на экране (звук слышен только на нем).
        /// </summary>
        public void Update(float dt, float standX, float standTop, bool audible)
        {
            clock += dt;
            this.standX = standX;
            this.standTop = standTop;

            if (autoDirection > 0)
            {
                // сначала подъем, затем наклон
                if (liftProgress < 1f)
                    liftProgress = Clamp01(liftProgress + dt / LiftTime);
                else if (tiltProgress < 1f)
                    tiltProgress = Clamp01(tiltProgress + dt / TiltTime);

                // колба полностью наклонена над левой - начинается возврат
                if (liftProgress >= 1f && tiltProgress >= 1f)
                {
                    autoDirection = -1;
                    explosionFired = false;
                }
            }
            else if (autoDirection < 0)
            {
                // сначала возврат наклона, затем опускание
                if (tiltProgress > 0f)
                    tiltProgress = Clamp01(tiltProgress - dt / TiltTime);
                else if (liftProgress > 0f)
                    liftProgress = Clamp01(liftProgress - dt / LiftTime);

                // на полпути к исходному положению (среднее значение подъема и наклона равно 0,5) - взрыв над левой колбой
                if (!explosionFired && (liftProgress + tiltProgress) / 2f <= 0.5f)
                {
                    explosionFired = true;
                    Explode(audible);
                }

                if (tiltProgress <= 0f && liftProgress <= 0f)
                    autoDirection = 0;
            }
        }

        // ---------------------------------------------------------
        // ХИМИЧЕСКАЯ РЕАКЦИЯ НАД ЛЕВОЙ КОЛБОЙ
        // ---------------------------------------------------------

        // эпицентр: немного выше горлышка левой колбы
        private const float ExplosionHeight = (float)NeckTop + 0.2f;

        // время анимации (с), общее для всех эффектов; положение стенда запоминается при обновлении
        private float clock = 0f;
        private float standX = 0f;
        private float standTop = 0.56f;

        private Explosion sparks;           // брызги реакции: мелкие светящиеся зеленые частицы, летящие вверх из горлышка
        private ChemicalBurst burst;        // вспышка и облако зеленого дыма
        private WaveSound explosionSound;
        private bool soundTried = false;
        private bool explosionActive = false;

        // громкость звука реакции (0..1): запись громкая, поэтому берется небольшая доля
        private const float ExplosionVolume = 0.3f;

        // брызги вылетают вверх из горлышка внутри конуса с половинным углом 40 градусов
        private void CreateEffects()
        {
            sparks = new Explosion(0f, 0f, 0f, 2.6f, 60);
            sparks.SizeScale = 0.35f;
            sparks.LifeScale = 0.6f;
            sparks.SetColors(0.85f, 1.0f, 0.55f, 0.10f, 0.55f, 0.10f);
            sparks.SetDirection(0f, 1f, 0f, 40f);
            sparks.GroundHeight = delegate(float x, float z) { return standTop; };

            burst = new ChemicalBurst();
        }

        private void Explode(bool audible)
        {
            float x = standX + LeftFlaskX;
            float y = standTop + ExplosionHeight;

            sparks.SetNewPosition(x, y, 0f);
            sparks.Boooom(clock);
            burst.Start(x, y, 0f, clock);
            explosionActive = true;

            if (audible)
            {
                if (!soundTried)
                {
                    soundTried = true;
                    explosionSound = WaveSound.FromResource("sounds.buzz_hit.wav");
                }
                if (explosionSound != null)
                    explosionSound.Play(ExplosionVolume);
            }
        }

        // сила вспышки реакции от 1 до 0
        private float ReactionFlash
        {
            get { return explosionActive ? burst.FlashIntensity(clock) : 0f; }
        }

        /// <summary>
        /// Подсветка окружения вспышкой: на короткое время включается зеленый точечный источник света над левой колбой.
        /// Вызывается после установки матрицы вида и основного света, до рисования объектов.
        /// </summary>
        public void ApplyLight()
        {
            float k = ReactionFlash;
            if (k <= 0.001f)
            {
                Gl.glDisable(Gl.GL_LIGHT1);
                return;
            }

            // источник немного выдвинут к наблюдателю, чтобы освещать лицевые стороны колб
            float[] position = { standX + LeftFlaskX, standTop + ExplosionHeight + 0.3f, 0.8f, 1.0f };
            float[] diffuse = { 0.55f * k, 1.0f * k, 0.60f * k, 1.0f };
            Gl.glLightfv(Gl.GL_LIGHT1, Gl.GL_POSITION, position);
            Gl.glLightfv(Gl.GL_LIGHT1, Gl.GL_DIFFUSE, diffuse);
            Gl.glLightf(Gl.GL_LIGHT1, Gl.GL_CONSTANT_ATTENUATION, 1.0f);
            Gl.glLightf(Gl.GL_LIGHT1, Gl.GL_LINEAR_ATTENUATION, 0.45f);
            Gl.glLightf(Gl.GL_LIGHT1, Gl.GL_QUADRATIC_ATTENUATION, 0.12f);
            Gl.glEnable(Gl.GL_LIGHT1);
        }

        /// <summary>
        /// Рисует вспышку, дым и брызги (после прозрачных объектов). right и up - оси камеры в мировых координатах:
        /// вспышка и клубы дыма всегда повернуты к наблюдателю.
        /// </summary>
        public void DrawEffects(float[] right, float[] up)
        {
            if (!explosionActive)
                return;

            SpriteAnimation.BeginBlend();
            burst.Draw(clock, right, up);
            SpriteAnimation.EndBlend();

            sparks.Calculate(clock);
            if (!burst.IsActive && !sparks.IsActive)
                explosionActive = false;
        }

        private BodyView flask;
        private BodyView variantBody;
        private BodyView liquid;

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
            liquid = new BodyView(CreateLiquidBody());
            CreateEffects();
        }

        public void Destroy()
        {
            if (flask != null)
                flask.Destroy();
            if (variantBody != null)
                variantBody.Destroy();
            if (liquid != null)
                liquid.Destroy();
            if (explosionSound != null)
            {
                explosionSound.Dispose();
                explosionSound = null;
            }
            soundTried = false;
            explosionActive = false;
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

        // жидкость: уровень - 14 из 24 отрезков кривой корпуса (немного выше середины), зазор до стекла и поднятие над дном
        private const int LiquidSteps = 14;
        private const double LiquidInset = 0.05;
        private const double LiquidBottom = 0.04;

        /// <summary>
        /// Образующая жидкости: повторяет корпус колбы с небольшим зазором до стекла и обрывается на уровне жидкости;
        /// поверхность жидкости - плоский диск. Жидкость жестко связана с колбой и при наклоне не переливается.
        /// </summary>
        private static RevolutionBody CreateLiquidBody()
        {
            RevolutionBody body = new RevolutionBody();

            double step = (VariantFunction.B - VariantFunction.A) / VariantFunction.N;
            double xNeck = VariantFunction.A + 22 * step;
            double kr = BaseRadius / VariantFunction.F(VariantFunction.B);
            double kh = BodyHeight / (VariantFunction.B - xNeck);

            // дно жидкости: центр и край (край задан дважды, чтобы между дном и стенкой было четкое ребро)
            body.AddPoint(0, LiquidBottom);
            body.AddPoint(BaseRadius - LiquidInset, LiquidBottom);
            body.AddPoint(BaseRadius - LiquidInset, LiquidBottom);

            // стенка: те же точки кривой, что у корпуса колбы
            double rTop = 0;
            for (int m = 1; m <= LiquidSteps; m++)
            {
                double x = VariantFunction.B - (VariantFunction.B - xNeck) * m / CurveSteps;
                rTop = kr * VariantFunction.F(x) - LiquidInset;
                body.AddPoint(rTop, kh * (VariantFunction.B - x));
            }

            // поверхность жидкости: горизонтальный диск
            double yTop = BodyHeight * LiquidSteps / CurveSteps;
            body.AddPoint(rTop, yTop);
            body.AddPoint(0, yTop);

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
            // жидкость в колбах (в режиме поверхности): рисуется до стекла, чтобы просвечивать сквозь него
            if (RenderMode == 2)
            {
                // во время вспышки жидкость в левой колбе ненадолго светлеет
                float flash = ReactionFlash;
                DrawLiquid(standX + LeftFlaskX, standTop, 0f, 0f,
                    0.30f + 0.60f * flash, 0.85f + 0.15f * flash, 0.40f + 0.20f * flash);
                DrawLiquid(standX + RightFlaskX, standTop, RightLift, RightTilt, 0.30f, 0.55f, 1.00f);
            }

            // две колбы
            DrawBody(flask, standX + LeftFlaskX, standTop, 0f, 0f, 1f, 0.65f, 0.85f, 0.92f);
            // правая колба: подъем и наклон
            DrawBody(flask, standX + RightFlaskX, standTop, RightLift, RightTilt, 1f, 0.65f, 0.85f, 0.92f);

            // тело по варианту: нижний узел (x = a) находится ниже начала координат, поэтому тело приподнимается
            float lift = (float)(-VariantFunction.A * VariantBodyScale);
            DrawBody(variantBody, standX + VariantBodyX, standTop + lift, 0f, 0f, VariantBodyScale, 0.95f, 0.75f, 0.35f);
        }

        // жидкость в колбе: те же перенос, подъем и наклон, что и у колбы
        private void DrawLiquid(float x, float y, float lift, float tilt, float r, float g, float b)
        {
            float[] specular = { 0.6f, 0.6f, 0.6f, 1.0f };
            float[] noSpecular = { 0.0f, 0.0f, 0.0f, 1.0f };

            Gl.glPushMatrix();
            Gl.glTranslatef(x, y, 0f);
            if (lift != 0f)
                Gl.glTranslatef(0f, lift, 0f);
            if (tilt != 0f)
                Gl.glRotatef(tilt, 0f, 0f, 1f);
            Gl.glRotatef(-90f, 1f, 0f, 0f);

            Gl.glMaterialfv(Gl.GL_FRONT_AND_BACK, Gl.GL_SPECULAR, specular);
            Gl.glMaterialf(Gl.GL_FRONT_AND_BACK, Gl.GL_SHININESS, 40f);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glEnable(Gl.GL_CULL_FACE);
            Gl.glCullFace(Gl.GL_BACK);
            Gl.glColor4f(r, g, b, 0.85f);
            Gl.glCallList(liquid.ListSurface);
            Gl.glDisable(Gl.GL_CULL_FACE);
            Gl.glDisable(Gl.GL_BLEND);
            Gl.glMaterialfv(Gl.GL_FRONT_AND_BACK, Gl.GL_SPECULAR, noSpecular);

            Gl.glPopMatrix();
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
