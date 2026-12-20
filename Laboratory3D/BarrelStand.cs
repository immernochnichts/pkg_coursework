using System;
using Tao.OpenGl;
using Tao.FreeGlut;
using StalkerOutOfPrimitives.Gfx;

namespace Laboratory3D
{
    /// <summary>
    /// Стенд 1: деформация бочки. Шар, управляемый пользователем, падает с заданной высоты на бочку.
    /// Бочка неподвижна (препятствие с бесконечной массой). Шар тяжелый: при ударе он не отскакивает,
    /// а полностью гасит вертикальную скорость (вся энергия уходит на деформацию бочки), после чего катится
    /// по смятой крышке, скатывается с края бочки, падает на поверхность стенда и катится дальше, пока не остановится.
    /// Степень деформации бочки t (от 0 до 1) определяется энергией удара: чем выше падает шар и чем больше
    /// его масса (масса пропорциональна объему), тем сильнее сминается бочка. Повторные удары накапливают деформацию.
    /// </summary>
    public class BarrelStand
    {
        // состояния шара
        private enum BallState
        {
            Holding,    // шар удерживается на заданной высоте
            Falling,    // шар в воздухе (падение на бочку, падение с ее края)
            OnLid,      // шар катится по крышке бочки
            OnFloor,    // шар катится по поверхности стенда
            Stopped     // шар остановился на поверхности стенда
        }

        // параметры шара (диаметр 0,9 немного меньше диаметра бочки 1,4)
        private const float BallRadius = 0.45f;
        private const float BallDensity = 7.8f;          // плотность (сталь), масса = плотность * объем

        // физические параметры (единицы сцены)
        private const float Gravity = 9.81f;
        private const float RollDirection = -1f;         // направление скатывания по оси X (от штанги с метками)
        private const float LidKick = 0.35f;             // горизонтальная скорость, которую шар получает при ударе о смятую крышку
        private const float LidRollAcceleration = 1.8f;  // ускорение шара вдоль наклонной смятой крышки
        private const float FloorDeceleration = 2.0f;    // торможение шара при качении по стенду
        private const float StopSpeed = 0.03f;           // скорость, ниже которой шар считается остановившимся
        private const float StandHalfLength = 2.5f;      // предел положения центра шара по оси X (поверхность стенда шириной 6 минус радиус шара)

        // высота падения (расстояние от крышки бочки до нижней точки шара) и смещение шара по оси X
        private const float MinDropHeight = 0.2f;
        private const float MaxDropHeight = 3.5f;
        private const float MaxAim = 0.35f;

        // деформация: эквивалентная высота падения (v^2 / 2g) шара эталонной массы, с которой бочка начинает мяться
        // и при которой сминается полностью
        private const float DeformStartHeight = 0.5f;
        private const float DeformFullHeight = 3.0f;

        // скорость сходимости текущей деформации к целевой (1/с)
        private const float DeformSpeed = 12f;

        // положение штанги с метками высоты относительно центра стенда по оси X
        private const float RulerX = 1.9f;

        private BarrelMesh intact;
        private BarrelMesh crushed;
        private BarrelMesh barrel;

        // текущая и целевая степень деформации бочки
        private float t = 0f;
        private float targetT = 0f;
        private float meshT = -1f;

        // состояние шара
        private BallState state = BallState.Holding;
        private float dropHeight = 2.0f;
        private float aimX = 0f;
        private float ballX = 0f;       // смещение центра шара от центра стенда по оси X
        private float ballY = 0f;       // высота центра шара над поверхностью стенда
        private float ballVx = 0f;      // горизонтальная скорость
        private float ballVy = 0f;      // вертикальная скорость
        private float spin = 0f;        // угол поворота шара вокруг оси Z (радианы), чтобы было видно качение
        private float omega = 0f;       // угловая скорость шара (рад/с)

        // скорость последнего удара
        private float lastImpactSpeed = 0f;

        // масса шара (пропорциональна объему) и масса эталонного шара
        private static float BallMass
        {
            get { return BallDensity * (4f / 3f) * (float)Math.PI * BallRadius * BallRadius * BallRadius; }
        }

        // масса шара, при которой высота падения соответствует эквивалентной высоте без поправки
        private const float ReferenceMass = BallDensity * (4f / 3f) * 3.14159265f * BallRadius * BallRadius * BallRadius;

        /// <summary>Степень деформации бочки (от 0 до 1).</summary>
        public float T
        {
            get { return t; }
        }

        /// <summary>Высота падения шара (от крышки бочки до нижней точки шара).</summary>
        public float DropHeight
        {
            get { return dropHeight; }
        }

        /// <summary>Скорость последнего удара.</summary>
        public float LastImpactSpeed
        {
            get { return lastImpactSpeed; }
        }

        /// <summary>Название состояния шара (для экрана).</summary>
        public string BallStateName
        {
            get
            {
                if (state == BallState.Holding)
                    return "ready";
                if (state == BallState.Falling)
                    return "falling";
                if (state == BallState.Stopped)
                    return "stopped";
                return "rolling";
            }
        }

        // ---------------------------------------------------------
        // СОЗДАНИЕ
        // ---------------------------------------------------------

        /// <summary>
        /// Создает сетки бочки (требуется для сетки только вычисление, без обращения к OpenGL).
        /// </summary>
        public void Create()
        {
            intact = BarrelMesh.Create(false);
            crushed = BarrelMesh.Create(true);
            barrel = BarrelMesh.Create(false);
            Reset();
        }

        public void Destroy()
        {
        }

        /// <summary>
        /// Возвращает бочку в исходное состояние, а шар - на заданную высоту.
        /// </summary>
        public void Reset()
        {
            t = 0f;
            targetT = 0f;
            meshT = -1f;
            state = BallState.Holding;
            ballVx = 0f;
            ballVy = 0f;
            omega = 0f;
            lastImpactSpeed = 0f;
        }

        // ---------------------------------------------------------
        // УПРАВЛЕНИЕ
        // ---------------------------------------------------------

        /// <summary>
        /// Изменение высоты падения (клавиши вверх и вниз).
        /// </summary>
        public void AdjustHeight(float delta)
        {
            dropHeight += delta;
            if (dropHeight < MinDropHeight)
                dropHeight = MinDropHeight;
            if (dropHeight > MaxDropHeight)
                dropHeight = MaxDropHeight;
        }

        /// <summary>
        /// Смещение шара по оси X (клавиши влево и вправо); шар всегда остается над крышкой бочки.
        /// </summary>
        public void AdjustAim(float delta)
        {
            if (state != BallState.Holding)
                return;
            aimX += delta;
            if (aimX < -MaxAim)
                aimX = -MaxAim;
            if (aimX > MaxAim)
                aimX = MaxAim;
        }

        /// <summary>
        /// Пробел: если шар удерживается, он отпускается; иначе шар возвращается на заданную высоту
        /// (бочка при этом остается деформированной).
        /// </summary>
        public void Action()
        {
            if (state == BallState.Holding)
            {
                state = BallState.Falling;
                ballX = aimX;
                ballY = BarrelMesh.LidHeight(t) + dropHeight + BallRadius;
                ballVx = 0f;
                ballVy = 0f;
                omega = 0f;
            }
            else
            {
                state = BallState.Holding;
                ballVx = 0f;
                ballVy = 0f;
                omega = 0f;
            }
        }

        // ---------------------------------------------------------
        // ФИЗИКА
        // ---------------------------------------------------------

        private static float Clamp01(float x)
        {
            if (x < 0f)
                return 0f;
            if (x > 1f)
                return 1f;
            return x;
        }

        /// <summary>
        /// Обновление физики и деформации бочки.
        /// </summary>
        public void Update(float dt)
        {
            // текущая деформация плавно приближается к целевой
            if (Math.Abs(targetT - t) > 1e-4f)
                t += (targetT - t) * (1f - (float)Math.Exp(-DeformSpeed * dt));
            else
                t = targetT;

            // форма бочки пересчитывается только при изменении деформации
            if (Math.Abs(t - meshT) > 1e-4f)
            {
                barrel.Morph(intact, crushed, t);
                meshT = t;
            }

            float lid = BarrelMesh.LidHeight(t);

            if (state == BallState.Holding)
            {
                // шар удерживается на заданной высоте над крышкой
                ballX = aimX;
                ballY = lid + dropHeight + BallRadius;
                return;
            }

            // несколько шагов за кадр для устойчивости расчета
            const int steps = 4;
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
                StepBall(h);
        }

        // один шаг движения шара длительностью h
        private void StepBall(float h)
        {
            // вращение шара (качение без проскальзывания задает угловую скорость)
            spin += omega * h;

            if (state == BallState.Stopped)
            {
                // остановившийся шар лежит на стенде
                ballY = BallRadius;
                return;
            }

            float lid = BarrelMesh.LidHeight(t);

            if (state == BallState.OnLid)
            {
                // шар катится по смятой крышке в сторону скатывания и следует за ней вниз при деформации
                ballVx += RollDirection * LidRollAcceleration * h;
                ballX += ballVx * h;
                ballY = lid + BallRadius;
                omega = ballVx / BallRadius;

                // центр шара прошел край бочки: шар падает
                if (RollDirection * ballX >= BarrelMesh.Radius)
                {
                    state = BallState.Falling;
                    ballVy = 0f;
                }
                return;
            }

            if (state == BallState.OnFloor)
            {
                // качение по стенду с торможением
                float speed = Math.Abs(ballVx);
                speed -= FloorDeceleration * h;
                if (speed <= StopSpeed)
                {
                    ballVx = 0f;
                    omega = 0f;
                    state = BallState.Stopped;
                    return;
                }
                ballVx = speed * Math.Sign(ballVx);
                ballX += ballVx * h;
                omega = ballVx / BallRadius;

                // шар не должен выкатываться за край поверхности стенда
                if (Math.Abs(ballX) > StandHalfLength)
                {
                    ballX = StandHalfLength * Math.Sign(ballX);
                    ballVx = 0f;
                    omega = 0f;
                    state = BallState.Stopped;
                }
                ballY = BallRadius;
                return;
            }

            // состояние Falling: свободное движение под действием тяжести
            float prevBottom = ballY - BallRadius;
            ballVy -= Gravity * h;
            ballY += ballVy * h;
            ballX += ballVx * h;

            // координата вдоль направления скатывания (положительна за краем бочки)
            float u = RollDirection * ballX;
            float edge = BarrelMesh.Radius;

            if (u < edge)
            {
                // шар над крышкой: удар о крышку (шар приходит сверху)
                if (ballVy < 0f && ballY - BallRadius <= lid && prevBottom >= lid - 1e-3f)
                {
                    HandleImpact(-ballVy);

                    // шар тяжелый: вертикальная скорость гасится полностью, шар остается на крышке
                    // и начинает скатываться по смятой крышке
                    ballVy = 0f;
                    ballVx = RollDirection * LidKick;
                    omega = ballVx / BallRadius;
                    ballY = BarrelMesh.LidHeight(t) + BallRadius;
                    state = BallState.OnLid;
                    return;
                }
            }
            else
            {
                // шар за краем бочки: столкновение с боковой стенкой или с кромкой крышки
                float vu = RollDirection * ballVx;
                if (ballY < lid)
                {
                    if (u < edge + BallRadius)
                    {
                        u = edge + BallRadius;
                        if (vu < 0f)
                            vu = 0f;
                    }
                }
                else
                {
                    float du = u - edge;
                    float dy = ballY - lid;
                    float dist = (float)Math.Sqrt(du * du + dy * dy);
                    if (dist < BallRadius && dist > 1e-5f)
                    {
                        float nu = du / dist;
                        float ny = dy / dist;
                        u = edge + nu * BallRadius;
                        ballY = lid + ny * BallRadius;
                        float vn = vu * nu + ballVy * ny;
                        if (vn < 0f)
                        {
                            // абсолютно неупругое касание: гасится только составляющая скорости вдоль нормали
                            vu -= vn * nu;
                            ballVy -= vn * ny;
                        }
                    }
                }
                ballX = RollDirection * u;
                ballVx = RollDirection * vu;
            }

            // касание поверхности стенда: без отскока, шар продолжает катиться
            if (ballY <= BallRadius)
            {
                //if (ballVy < -0.5f)
                //    SoundEngine.FloorImpact(-ballVy);
                ballY = BallRadius;
                ballVy = 0f;
                omega = ballVx / BallRadius;
                state = BallState.OnFloor;
            }
        }

        // удар шара о крышку бочки со скоростью v: вычисляется только деформация бочки
        private void HandleImpact(float v)
        {
            lastImpactSpeed = v;

            // эквивалентная высота падения (v^2 / 2g), с учетом массы шара относительно эталонной
            float equivalentHeight = v * v / (2f * Gravity) * (BallMass / ReferenceMass);

            // прирост деформации от удара
            float dT = Clamp01((equivalentHeight - DeformStartHeight) / (DeformFullHeight - DeformStartHeight));
            targetT = Math.Min(1f, targetT + dT);

            // звук удара о полую металлическую бочку
            SoundEngine.BarrelImpact(v, targetT);
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Рисует бочку, шар, направляющую линию и штангу с метками высоты.
        /// standX - координата центра стенда по оси X, standTop - высота его поверхности.
        /// </summary>
        public void Draw(float standX, float standTop)
        {
            // бочка
            Gl.glPushMatrix();
            Gl.glTranslatef(standX, standTop, 0f);
            Textured.Begin(GameTextures.Barrel);
            barrel.Draw();
            Textured.End();
            Gl.glPopMatrix();

            DrawRuler(standX + RulerX, standTop);

            // направляющая линия от шара к крышке (пока шар удерживается)
            if (state == BallState.Holding)
            {
                Gl.glDisable(Gl.GL_LIGHTING);
                Gl.glLineWidth(1f);
                Gl.glColor3f(0.95f, 0.80f, 0.20f);
                Gl.glBegin(Gl.GL_LINES);
                Gl.glVertex3f(standX + ballX, standTop + BarrelMesh.LidHeight(t), 0f);
                Gl.glVertex3f(standX + ballX, standTop + ballY - BallRadius, 0f);
                Gl.glEnd();
                Gl.glEnable(Gl.GL_LIGHTING);
            }

            // шар
            DrawBall(standX + ballX, standTop + ballY);
        }

        // шар: серый стальной, с бликом (сфера GLUT); два темных пояса показывают вращение при качении
        private void DrawBall(float x, float y)
        {
            float[] specular = { 0.9f, 0.9f, 0.9f, 1.0f };
            float[] noSpecular = { 0.0f, 0.0f, 0.0f, 1.0f };
            Gl.glMaterialfv(Gl.GL_FRONT_AND_BACK, Gl.GL_SPECULAR, specular);
            Gl.glMaterialf(Gl.GL_FRONT_AND_BACK, Gl.GL_SHININESS, 60f);

            Gl.glPushMatrix();
            Gl.glTranslatef(x, y, 0f);

            // при движении в сторону +X шар вращается по часовой стрелке (если смотреть вдоль оси Z)
            Gl.glRotatef(-spin * 180f / (float)Math.PI, 0f, 0f, 1f);

            Gl.glColor3f(0.55f, 0.56f, 0.58f);
            Textured.Begin(GameTextures.Ball);
            Textured.Sphere(BallRadius, 32, 32);
            Textured.End();

            // пояс в плоскости XZ
            Gl.glColor3f(0.22f, 0.23f, 0.25f);
            Gl.glPushMatrix();
            Gl.glRotatef(90f, 1f, 0f, 0f);
            Glut.glutSolidTorus(0.025, BallRadius * 0.995, 8, 40);
            Gl.glPopMatrix();

            // пояс в плоскости YZ
            Gl.glPushMatrix();
            Gl.glRotatef(90f, 0f, 1f, 0f);
            Glut.glutSolidTorus(0.025, BallRadius * 0.995, 8, 40);
            Gl.glPopMatrix();

            Gl.glPopMatrix();

            Gl.glMaterialfv(Gl.GL_FRONT_AND_BACK, Gl.GL_SPECULAR, noSpecular);
        }

        // штанга с метками высоты: каждая метка - одна единица над исходным положением крышки
        private void DrawRuler(float x, float standTop)
        {
            float baseY = standTop + BarrelMesh.LidHeight(0f);
            float top = MaxDropHeight + 0.5f;

            // стойка
            Gl.glPushMatrix();
            Gl.glTranslatef(x, baseY + top / 2f, 0f);
            Gl.glColor3f(0.45f, 0.47f, 0.50f);
            DrawBox(0.05f, top, 0.05f);
            Gl.glPopMatrix();

            // метки
            for (int k = 0; k <= 3; k++)
            {
                Gl.glPushMatrix();
                Gl.glTranslatef(x - 0.12f, baseY + k, 0f);
                Gl.glColor3f(0.95f, 0.80f, 0.20f);
                DrawBox(0.30f, 0.04f, 0.05f);
                Gl.glPopMatrix();
            }
        }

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
    }
}
