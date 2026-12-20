using System;
using System.Collections.Generic;
using System.Globalization;
using Tao.OpenGl;
using Tao.FreeGlut;
using StalkerOutOfPrimitives.Gfx;

namespace Laboratory3D
{
    /// <summary>
    /// Стенды 2 и 3: упругие столкновения на горизонтальной поверхности стенда.
    /// Стенд 2: два шара разной массы (голубой и темно-красный) сталкиваются друг с другом.
    /// Стенд 3: один шар сталкивается с неподвижной стеной бесконечной массы и отражается от нее.
    /// Пользователь задает вектор скорости (направление и модуль) и массу активного шара, после чего
    /// запускает движение. Масса шара пропорциональна его объему (плотность у шаров одинаковая).
    /// Столкновения абсолютно упругие, шар мгновенно останавливается, когда касается границы поверхности стенда.
    /// Движение происходит в плоскости XZ, направление отсчитывается против часовой стрелки при взгляде сверху.
    /// </summary>
    public class CollisionStand
    {
        private enum Phase
        {
            Setup,      // пользователь задает параметры шаров
            Running,    // шары движутся
            Finished    // все шары остановились
        }

        // шар
        private class Ball
        {
            public string Name;
            public float[] Color;
            public float StartX;
            public float StartZ;

            // параметры, задаваемые пользователем
            public float Mass;
            public float Speed;     // модуль скорости
            public float Angle;     // направление скорости в градусах (против часовой стрелки при взгляде сверху)

            // текущее состояние
            public float X;
            public float Z;
            public float Vx;
            public float Vz;

            // след шара (точки на поверхности стенда)
            public List<float[]> Trail = new List<float[]>();

            // радиус шара: масса = плотность * объем
            public float Radius
            {
                get { return (float)Math.Pow(3.0 * Mass / (4.0 * Math.PI * Density), 1.0 / 3.0); }
            }

            public float CurrentSpeed
            {
                get { return (float)Math.Sqrt(Vx * Vx + Vz * Vz); }
            }
        }

        // плотность шаров (одинакова у всех)
        private const float Density = 7.8f;

        // половины размеров рабочей поверхности стенда по осям X и Z
        private const float HalfX = 3.0f;
        private const float HalfZ = 2.6f;

        // пределы и значения по умолчанию
        private const float MinMass = 0.5f;
        private const float MaxMass = 8.0f;
        private const float MaxSpeed = 8.0f;

        // стена (стенд 3): положение центра, направление длинной стороны (градусы в плоскости XZ), размеры
        private const float WallX = 1.2f;
        private const float WallZ = 0f;
        private const float WallAngle = 70f;
        private const float WallLength = 4.0f;
        private const float WallThickness = 0.3f;
        private const float WallHeight = 0.9f;

        // стрелка скорости: длина = ArrowBase + ArrowScale * модуль скорости
        private const float ArrowBase = 0.35f;
        private const float ArrowScale = 0.7f;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private bool hasWall;
        private Ball[] balls;
        private int active = 0;
        private Phase phase = Phase.Setup;

        // сведения о последнем столкновении (для вывода на экран)
        private string beforeText = null;
        private string afterText = null;

        public CollisionStand(bool withWall)
        {
            hasWall = withWall;
        }

        // ---------------------------------------------------------
        // СОЗДАНИЕ
        // ---------------------------------------------------------

        public void Create()
        {
            float[] blue = { 0.25f, 0.55f, 0.95f };
            float[] red = { 0.60f, 0.08f, 0.10f };

            Ball a = new Ball();
            a.Name = "blue";
            a.Color = blue;
            a.StartX = -1.8f;
            a.StartZ = 0f;
            a.Mass = 2.0f;
            a.Speed = 0f;
            a.Angle = 0f;

            if (hasWall)
            {
                balls = new Ball[] { a };
            }
            else
            {
                Ball b = new Ball();
                b.Name = "red";
                b.Color = red;
                b.StartX = 1.2f;
                b.StartZ = 0f;
                b.Mass = 4.0f;
                b.Speed = 0f;
                b.Angle = 180f;
                balls = new Ball[] { a, b };
            }

            active = 0;
            Reset();
        }

        /// <summary>
        /// Перезапуск: шары возвращаются на начальные места, заданные пользователем параметры сохраняются.
        /// </summary>
        public void Reset()
        {
            foreach (Ball b in balls)
            {
                b.X = b.StartX;
                b.Z = b.StartZ;
                b.Vx = 0f;
                b.Vz = 0f;
                b.Trail.Clear();
            }
            beforeText = null;
            afterText = null;
            phase = Phase.Setup;
        }

        // ---------------------------------------------------------
        // УПРАВЛЕНИЕ
        // ---------------------------------------------------------

        /// <summary>Выбор следующего шара активным (клавиша Tab).</summary>
        public void SelectNext()
        {
            active = (active + 1) % balls.Length;
        }

        /// <summary>Поворот вектора скорости активного шара на delta градусов (против часовой стрелки при delta > 0).</summary>
        public void RotateVelocity(float delta)
        {
            if (phase != Phase.Setup)
                return;
            Ball b = balls[active];
            b.Angle += delta;
            while (b.Angle < 0f)
                b.Angle += 360f;
            while (b.Angle >= 360f)
                b.Angle -= 360f;
        }

        /// <summary>Изменение модуля скорости активного шара.</summary>
        public void ChangeSpeed(float delta)
        {
            if (phase != Phase.Setup)
                return;
            Ball b = balls[active];
            b.Speed += delta;
            if (b.Speed < 0f)
                b.Speed = 0f;
            if (b.Speed > MaxSpeed)
                b.Speed = MaxSpeed;
        }

        /// <summary>Изменение массы активного шара (вместе с ней изменяется объем и радиус).</summary>
        public void ChangeMass(float delta)
        {
            if (phase != Phase.Setup)
                return;
            Ball b = balls[active];
            b.Mass += delta;
            if (b.Mass < MinMass)
                b.Mass = MinMass;
            if (b.Mass > MaxMass)
                b.Mass = MaxMass;
        }

        /// <summary>Запуск шаров с заданными векторами скорости (пробел).</summary>
        public void Launch()
        {
            if (phase != Phase.Setup)
                return;
            foreach (Ball b in balls)
            {
                double rad = b.Angle * Math.PI / 180.0;
                b.Vx = b.Speed * (float)Math.Cos(rad);
                b.Vz = -b.Speed * (float)Math.Sin(rad);     // при взгляде сверху ось Z направлена вниз экрана
                b.Trail.Clear();
                b.Trail.Add(new float[] { b.X, b.Z });
            }
            beforeText = null;
            afterText = null;
            phase = Phase.Running;
        }

        // ---------------------------------------------------------
        // ФИЗИКА
        // ---------------------------------------------------------

        public void Update(float dt)
        {
            if (phase != Phase.Running)
                return;

            // число шагов подбирается так, чтобы шар за шаг смещался не больше чем на 0,02
            float vmax = 0f;
            foreach (Ball b in balls)
                vmax = Math.Max(vmax, b.CurrentSpeed);
            int steps = (int)Math.Ceiling(vmax * dt / 0.02f);
            if (steps < 1)
                steps = 1;
            if (steps > 200)
                steps = 200;

            float h = dt / steps;
            for (int i = 0; i < steps; i++)
                Step(h);

            // след шара
            bool moving = false;
            foreach (Ball b in balls)
            {
                if (b.CurrentSpeed > 1e-4f)
                    moving = true;
                float[] last = b.Trail[b.Trail.Count - 1];
                float dx = b.X - last[0];
                float dz = b.Z - last[1];
                if (dx * dx + dz * dz > 0.0009f && b.Trail.Count < 3000)
                    b.Trail.Add(new float[] { b.X, b.Z });
            }

            if (!moving)
            {
                foreach (Ball b in balls)
                {
                    float[] last = b.Trail[b.Trail.Count - 1];
                    if (last[0] != b.X || last[1] != b.Z)
                        b.Trail.Add(new float[] { b.X, b.Z });
                }
                phase = Phase.Finished;
            }
        }

        private void Step(float h)
        {
            foreach (Ball b in balls)
            {
                b.X += b.Vx * h;
                b.Z += b.Vz * h;
            }

            if (hasWall)
            {
                foreach (Ball b in balls)
                    CollideWall(b);
            }

            if (balls.Length == 2)
                CollideBalls(balls[0], balls[1]);

            foreach (Ball b in balls)
                StopAtBounds(b);
        }

        // шар мгновенно останавливается, коснувшись границы поверхности стенда
        private static void StopAtBounds(Ball b)
        {
            float r = b.Radius;
            bool hit = false;
            if (b.X < -HalfX + r)
            {
                b.X = -HalfX + r;
                hit = true;
            }
            if (b.X > HalfX - r)
            {
                b.X = HalfX - r;
                hit = true;
            }
            if (b.Z < -HalfZ + r)
            {
                b.Z = -HalfZ + r;
                hit = true;
            }
            if (b.Z > HalfZ - r)
            {
                b.Z = HalfZ - r;
                hit = true;
            }
            if (hit)
            {
                float speed = b.CurrentSpeed;
                //if (speed > 0.05f)
                //    SoundEngine.EdgeStop(speed, b.Mass);
                b.Vx = 0f;
                b.Vz = 0f;
            }
        }

        // абсолютно упругое столкновение двух шаров (сохраняются импульс и кинетическая энергия)
        private void CollideBalls(Ball a, Ball b)
        {
            float dx = b.X - a.X;
            float dz = b.Z - a.Z;
            float dist = (float)Math.Sqrt(dx * dx + dz * dz);
            float sum = a.Radius + b.Radius;
            if (dist >= sum || dist < 1e-6f)
                return;

            // нормаль линии центров (от a к b)
            float nx = dx / dist;
            float nz = dz / dist;

            // шары раздвигаются обратно пропорционально массам
            float ia = 1f / a.Mass;
            float ib = 1f / b.Mass;
            float overlap = sum - dist;
            a.X -= nx * overlap * ia / (ia + ib);
            a.Z -= nz * overlap * ia / (ia + ib);
            b.X += nx * overlap * ib / (ia + ib);
            b.Z += nz * overlap * ib / (ia + ib);

            // скорость сближения вдоль нормали
            float vrel = (a.Vx - b.Vx) * nx + (a.Vz - b.Vz) * nz;
            if (vrel <= 0f)
                return;

            beforeText = DescribePair(a, b);
            SoundEngine.BallClack(vrel, a.Mass, b.Mass);

            // импульс удара
            float j = 2f * vrel / (ia + ib);
            a.Vx -= j * ia * nx;
            a.Vz -= j * ia * nz;
            b.Vx += j * ib * nx;
            b.Vz += j * ib * nz;

            afterText = DescribePair(a, b);
        }

        // состояние пары шаров: скорости, импульсы, суммарный импульс и энергия
        private static string DescribePair(Ball a, Ball b)
        {
            float pax = a.Mass * a.Vx;
            float paz = a.Mass * a.Vz;
            float pbx = b.Mass * b.Vx;
            float pbz = b.Mass * b.Vz;
            float total = (float)Math.Sqrt((pax + pbx) * (pax + pbx) + (paz + pbz) * (paz + pbz));
            float energy = 0.5f * a.Mass * (a.Vx * a.Vx + a.Vz * a.Vz) + 0.5f * b.Mass * (b.Vx * b.Vx + b.Vz * b.Vz);
            return string.Format(Inv, "{0} v={1:F2} p={2:F2} | {3} v={4:F2} p={5:F2} | total p={6:F2} E={7:F2}",
                a.Name, a.CurrentSpeed, a.Mass * a.CurrentSpeed,
                b.Name, b.CurrentSpeed, b.Mass * b.CurrentSpeed,
                total, energy);
        }

        // направление движения в градусах (против часовой стрелки при взгляде сверху)
        private static float Heading(Ball b)
        {
            double deg = Math.Atan2(-b.Vz, b.Vx) * 180.0 / Math.PI;
            if (deg < 0.0)
                deg += 360.0;
            return (float)deg;
        }

        // отражение шара от неподвижной стены (масса стены бесконечна): угол падения равен углу отражения
        private void CollideWall(Ball b)
        {
            double phi = WallAngle * Math.PI / 180.0;
            float ax = (float)Math.Cos(phi);
            float az = (float)Math.Sin(phi);
            float bx = -az;
            float bz = ax;

            // координаты центра шара в системе стены (вдоль длины и поперек)
            float px = b.X - WallX;
            float pz = b.Z - WallZ;
            float lu = px * ax + pz * az;
            float lv = px * bx + pz * bz;

            float halfL = WallLength / 2f;
            float halfT = WallThickness / 2f;
            float r = b.Radius;

            float cu = Math.Max(-halfL, Math.Min(halfL, lu));
            float cv = Math.Max(-halfT, Math.Min(halfT, lv));
            float du = lu - cu;
            float dv = lv - cv;
            float dist = (float)Math.Sqrt(du * du + dv * dv);
            if (dist >= r)
                return;

            float nu;
            float nv;
            if (dist > 1e-6f)
            {
                nu = du / dist;
                nv = dv / dist;
                lu = cu + nu * r;
                lv = cv + nv * r;
            }
            else
            {
                // центр шара оказался внутри стены: выталкиваем по ближайшей грани
                float penU = halfL - Math.Abs(lu);
                float penV = halfT - Math.Abs(lv);
                if (penV < penU)
                {
                    nu = 0f;
                    nv = lv >= 0f ? 1f : -1f;
                    lv = nv * (halfT + r);
                }
                else
                {
                    nv = 0f;
                    nu = lu >= 0f ? 1f : -1f;
                    lu = nu * (halfL + r);
                }
            }

            b.X = WallX + lu * ax + lv * bx;
            b.Z = WallZ + lu * az + lv * bz;

            // нормаль поверхности в мировых координатах
            float nx = nu * ax + nv * bx;
            float nz = nu * az + nv * bz;

            float vn = b.Vx * nx + b.Vz * nz;
            if (vn >= 0f)
                return;

            SoundEngine.WallHit(-vn, b.Mass);
            beforeText = string.Format(Inv, "v={0:F2} direction={1:F0} deg", b.CurrentSpeed, Heading(b));
            b.Vx -= 2f * vn * nx;
            b.Vz -= 2f * vn * nz;
            afterText = string.Format(Inv, "v={0:F2} direction={1:F0} deg", b.CurrentSpeed, Heading(b));
        }

        // ---------------------------------------------------------
        // ИНФОРМАЦИЯ ДЛЯ ЭКРАНА
        // ---------------------------------------------------------

        /// <summary>Строка состояния стенда.</summary>
        public string StatusLine
        {
            get
            {
                string state = phase == Phase.Setup ? "setup" : (phase == Phase.Running ? "running" : "finished");
                return string.Format(Inv, "{0}   state: {1}   active ball: {2}",
                    hasWall ? "ball and wall" : "two balls", state, balls[active].Name);
            }
        }

        /// <summary>Дополнительные строки: параметры шаров и данные о последнем столкновении.</summary>
        public string[] InfoLines()
        {
            List<string> lines = new List<string>();
            for (int i = 0; i < balls.Length; i++)
            {
                Ball b = balls[i];
                string mark = (phase == Phase.Setup && i == active) ? ">" : " ";
                float speed = phase == Phase.Setup ? b.Speed : b.CurrentSpeed;
                float angle = phase == Phase.Setup ? b.Angle : Heading(b);
                lines.Add(string.Format(Inv, "{0} {1,-5} m={2:F1}  R={3:F2}  v={4:F2}  direction={5:F0} deg  p={6:F2}",
                    mark, b.Name, b.Mass, b.Radius, speed, angle, b.Mass * speed));
            }
            if (beforeText == null)
            {
                lines.Add(hasWall ? "reflection: none yet" : "collision: none yet");
            }
            else
            {
                lines.Add((hasWall ? "before reflection: " : "before collision: ") + beforeText);
                lines.Add((hasWall ? "after reflection:  " : "after collision:  ") + afterText);
            }
            return lines.ToArray();
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Рисует стену, следы, шары, стрелки скоростей и обводку активного шара.
        /// standX - координата центра стенда по оси X, standTop - высота его рабочей поверхности.
        /// </summary>
        public void Draw(float standX, float standTop)
        {
            if (hasWall)
                DrawWall(standX, standTop);

            DrawTrails(standX, standTop);

            float[] specular = { 0.9f, 0.9f, 0.9f, 1.0f };
            float[] noSpecular = { 0.0f, 0.0f, 0.0f, 1.0f };
            Gl.glMaterialfv(Gl.GL_FRONT_AND_BACK, Gl.GL_SPECULAR, specular);
            Gl.glMaterialf(Gl.GL_FRONT_AND_BACK, Gl.GL_SHININESS, 60f);
            foreach (Ball b in balls)
            {
                Gl.glPushMatrix();
                Gl.glTranslatef(standX + b.X, standTop + b.Radius, b.Z);
                Gl.glColor3f(b.Color[0], b.Color[1], b.Color[2]);
                Textured.Begin(GameTextures.Ball);
                Textured.Sphere(b.Radius, 32, 32);
                Textured.End();
                Gl.glPopMatrix();
            }
            Gl.glMaterialfv(Gl.GL_FRONT_AND_BACK, Gl.GL_SPECULAR, noSpecular);

            DrawOverlay(standX, standTop);
        }

        // следы движения шаров
        private void DrawTrails(float standX, float standTop)
        {
            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glLineWidth(2f);
            foreach (Ball b in balls)
            {
                if (b.Trail.Count < 2)
                    continue;
                Gl.glColor3f(b.Color[0], b.Color[1], b.Color[2]);
                Gl.glBegin(Gl.GL_LINE_STRIP);
                foreach (float[] p in b.Trail)
                    Gl.glVertex3f(standX + p[0], standTop + 0.015f, p[1]);
                Gl.glEnd();
            }
            Gl.glEnable(Gl.GL_LIGHTING);
        }

        // стрелки векторов скорости и обводка активного шара
        private void DrawOverlay(float standX, float standTop)
        {
            Gl.glDisable(Gl.GL_LIGHTING);

            for (int i = 0; i < balls.Length; i++)
            {
                Ball b = balls[i];
                float r = b.Radius;

                // обводка активного шара на поверхности стенда
                if (phase == Phase.Setup && i == active)
                {
                    Gl.glLineWidth(2f);
                    Gl.glColor3f(1.0f, 0.85f, 0.25f);
                    Gl.glBegin(Gl.GL_LINE_LOOP);
                    for (int k = 0; k < 48; k++)
                    {
                        double a = 2.0 * Math.PI * k / 48.0;
                        Gl.glVertex3f(standX + b.X + (float)Math.Cos(a) * (r + 0.1f), standTop + 0.02f,
                            b.Z + (float)Math.Sin(a) * (r + 0.1f));
                    }
                    Gl.glEnd();
                }

                // стрелка скорости: до запуска показывает заданный вектор, после запуска текущий
                float dx;
                float dz;
                float speed;
                if (phase == Phase.Setup)
                {
                    double rad = b.Angle * Math.PI / 180.0;
                    dx = (float)Math.Cos(rad);
                    dz = -(float)Math.Sin(rad);
                    speed = b.Speed;
                }
                else
                {
                    speed = b.CurrentSpeed;
                    if (speed < 0.01f)
                        continue;
                    dx = b.Vx / speed;
                    dz = b.Vz / speed;
                }

                Gl.glColor3f(b.Color[0], b.Color[1], b.Color[2]);
                DrawArrow(standX + b.X, standTop + 2f * r + 0.05f, b.Z, dx, dz, ArrowBase + ArrowScale * speed);
            }

            Gl.glEnable(Gl.GL_LIGHTING);
        }

        // стрелка в горизонтальной плоскости: от точки (cx, cy, cz) в направлении (dx, dz)
        private static void DrawArrow(float cx, float cy, float cz, float dx, float dz, float length)
        {
            const float headLength = 0.28f;
            const float headHalfWidth = 0.14f;

            float tipX = cx + dx * length;
            float tipZ = cz + dz * length;
            float baseX = tipX - dx * headLength;
            float baseZ = tipZ - dz * headLength;
            float px = -dz;
            float pz = dx;

            Gl.glLineWidth(3f);
            Gl.glBegin(Gl.GL_LINES);
            Gl.glVertex3f(cx, cy, cz);
            Gl.glVertex3f(baseX, cy, baseZ);
            Gl.glEnd();

            Gl.glBegin(Gl.GL_TRIANGLES);
            Gl.glVertex3f(tipX, cy, tipZ);
            Gl.glVertex3f(baseX + px * headHalfWidth, cy, baseZ + pz * headHalfWidth);
            Gl.glVertex3f(baseX - px * headHalfWidth, cy, baseZ - pz * headHalfWidth);
            Gl.glEnd();
        }

        // стена: параллелепипед, повернутый вокруг вертикальной оси
        private void DrawWall(float standX, float standTop)
        {
            Gl.glPushMatrix();
            Gl.glTranslatef(standX + WallX, standTop + WallHeight / 2f, WallZ);
            Gl.glRotatef(-WallAngle, 0f, 1f, 0f);
            Textured.Begin(GameTextures.WallBlock);
            Textured.Color(0.42f, 0.42f, 0.40f, false);
            Textured.Box(WallLength, WallHeight, WallThickness, 1f);
            Textured.End();
            Gl.glPopMatrix();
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
