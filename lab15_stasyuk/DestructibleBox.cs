using System;
using Tao.OpenGl;
using lab14_stasyuk;

namespace lab15_stasyuk
{
    /// <summary>
    /// Кусок разрушаемой коробки: модель, габариты в системе коробки и частица (положение центра, скорость, вращение).
    /// Каждый кусок - частица системы частиц, которая визуализируется полноценной трехмерной моделью.
    /// </summary>
    public class BoxPiece
    {
        public anModelLoader Model;
        // центр габаритов куска и половины размеров (в системе координат коробки)
        public float CX, CY, CZ;
        public float HX, HY, HZ;
        // положение центра в мире, скорость, углы поворота
        public Particle P;
        // кусок лежит на земле и больше не движется
        public bool Resting;
        public bool Settled;
        public float PrevTime;
        // устойчивое положение, в которое кусок ложится после остановки (углы вокруг X и Z)
        public bool HasTarget;
        public float TargetX, TargetZ;
    }

    /// <summary>
    /// Разрушаемая деревянная коробка из семи кусков-моделей. Пока коробка цела, куски стоят на своих местах.
    /// При взрыве каждый кусок превращается в частицу: получает ускорение от центра взрыва, случайное вращение,
    /// летит под действием гравитации, отскакивает от земли и препятствий и ложится на землю.
    /// </summary>
    public class DestructibleBox
    {
        // время, за которое ускорение взрыва затухает до нуля (с)
        private const float PushTime = 0.1f;

        // начальная скорость куска (м/с): от SpeedMin до SpeedMin + SpeedRange; ближе к эпицентру - быстрее
        private const float SpeedMin = 9f;
        private const float SpeedRange = 9f;

        public readonly float X, Z, BaseY, Yaw;
        private BoxPiece[] pieces;
        private bool exploded = false;
        private Random rnd = new Random();

        // габариты целой коробки в ее системе координат (по плану)
        private float minX = float.MaxValue, maxX = float.MinValue;
        private float minZ = float.MaxValue, maxZ = float.MinValue;

        /// <summary>Высота целой коробки (м).</summary>
        public readonly float Height;

        public DestructibleBox(anModelLoader[] models, float x, float baseY, float z, float yawDegrees)
        {
            X = x;
            BaseY = baseY;
            Z = z;
            Yaw = yawDegrees;

            float top = float.MinValue;
            float bottom = float.MaxValue;
            pieces = new BoxPiece[models.Length];
            for (int i = 0; i < models.Length; i++)
            {
                BoxPiece p = new BoxPiece();
                anModelLoader m = models[i];
                p.Model = m;
                p.CX = (m.MinX + m.MaxX) * 0.5f;
                p.CY = (m.MinY + m.MaxY) * 0.5f;
                p.CZ = (m.MinZ + m.MaxZ) * 0.5f;
                p.HX = (m.MaxX - m.MinX) * 0.5f;
                p.HY = (m.MaxY - m.MinY) * 0.5f;
                p.HZ = (m.MaxZ - m.MinZ) * 0.5f;
                pieces[i] = p;

                minX = Math.Min(minX, m.MinX);
                maxX = Math.Max(maxX, m.MaxX);
                minZ = Math.Min(minZ, m.MinZ);
                maxZ = Math.Max(maxZ, m.MaxZ);
                top = Math.Max(top, m.MaxY);
                bottom = Math.Min(bottom, m.MinY);
            }
            Height = top - bottom;
            Reset();
        }

        public bool Exploded
        {
            get { return exploded; }
        }

        /// <summary>Собирает коробку обратно: куски возвращаются на свои места.</summary>
        public void Reset()
        {
            exploded = false;
            double a = Yaw * Math.PI / 180.0;
            float c = (float)Math.Cos(a);
            float s = (float)Math.Sin(a);
            for (int i = 0; i < pieces.Length; i++)
            {
                BoxPiece p = pieces[i];
                // поворот центра куска вокруг вертикальной оси и перенос на место коробки
                float wx = X + p.CX * c + p.CZ * s;
                float wz = Z - p.CX * s + p.CZ * c;
                float wy = BaseY + p.CY;
                p.P = new Particle(wx, wy, wz, 1f, 1e9f, 0f);
                p.P.SetAngle(1, Yaw);
                p.Resting = false;
                p.Settled = false;
                p.HasTarget = false;
            }
        }

        // ---------------------------------------------------------
        // ВЗРЫВ
        // ---------------------------------------------------------

        /// <summary>
        /// Взрыв с эпицентром в точке (ox, oy, oz): каждый кусок получает ускорение от эпицентра с небольшим
        /// случайным разбросом и подбросом вверх, а также случайное вращение вокруг всех осей.
        /// Чем ближе кусок к эпицентру, тем сильнее толчок.
        /// </summary>
        public void Explode(float ox, float oy, float oz, float time)
        {
            exploded = true;
            for (int i = 0; i < pieces.Length; i++)
            {
                BoxPiece p = pieces[i];
                float px = p.P.GetPositionX();
                float py = p.P.GetPositionY();
                float pz = p.P.GetPositionZ();

                float dx = px - ox;
                float dy = py - oy;
                float dz = pz - oz;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (dist < 0.05f)
                {
                    dx = Rand(-1f, 1f);
                    dz = Rand(-1f, 1f);
                    dist = 1f;
                }

                // направление: от эпицентра, со случайным разбросом и подбросом вверх
                dx = dx / dist + Rand(-0.35f, 0.35f);
                dy = dy / dist + Rand(-0.35f, 0.35f) + 0.55f;
                dz = dz / dist + Rand(-0.35f, 0.35f);
                float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                dx /= len;
                dy /= len;
                dz /= len;

                // начальная скорость 9-18 м/с, ослабляется с расстоянием до эпицентра
                float v = (SpeedMin + SpeedRange * (float)rnd.NextDouble()) * 1.4f / (1f + 0.2f * dist);
                float acc = 2f * v / PushTime;

                // новая частица с теми же положением и углами, но с ускорением и вращением
                Particle np = new Particle(px, py, pz, 1f, 1e9f, time);
                np.SetAngle(0, p.P.GetAngle(0));
                np.SetAngle(1, p.P.GetAngle(1));
                np.SetAngle(2, p.P.GetAngle(2));
                np.SetPower(dx * acc, dy * acc, dz * acc);
                np.SetAttenuation(acc / PushTime);
                np.SetSpin(RandomSpin(), RandomSpin(), RandomSpin());

                p.P = np;
                p.Resting = false;
                p.Settled = false;
                p.HasTarget = false;
                p.PrevTime = time;
            }
        }

        private float Rand(float a, float b)
        {
            return a + (b - a) * (float)rnd.NextDouble();
        }

        private float RandomSpin()
        {
            float s = 240f + (float)rnd.NextDouble() * 660f;
            return rnd.Next(2) == 0 ? s : -s;
        }

        // ---------------------------------------------------------
        // ФИЗИКА
        // ---------------------------------------------------------

        /// <summary>
        /// Расчет полета кусков. ground - высота земли под точкой, collides - попадает ли точка (x, y, z)
        /// в препятствие сцены (забор, здания, техника).
        /// </summary>
        public void Update(float time, Func<float, float, float> ground, Func<float, float, float, bool> collides)
        {
            if (!exploded)
                return;

            for (int i = 0; i < pieces.Length; i++)
            {
                BoxPiece p = pieces[i];
                if (p.Settled)
                    continue;

                float dt = time - p.PrevTime;
                if (dt < 0f)
                    dt = 0f;
                if (dt > 0.1f)
                    dt = 0.1f;
                p.PrevTime = time;

                if (p.Resting)
                {
                    Settle(p, dt, ground);
                    continue;
                }

                float oldX = p.P.GetPositionX();
                float oldZ = p.P.GetPositionZ();
                p.P.UpdatePosition(time);

                // удар о препятствие: возвращаем кусок и отражаем горизонтальную скорость
                if (collides != null && collides(p.P.GetPositionX(), p.P.GetPositionY(), p.P.GetPositionZ()))
                {
                    p.P.SetPositionXZ(oldX, oldZ);
                    p.P.ReflectHorizontal(0.4f);
                    p.P.DampSpin(0.7f);
                }

                // земля: нижний угол повернутого параллелепипеда не может быть ниже поверхности
                float g = ground != null ? ground(p.P.GetPositionX(), p.P.GetPositionZ()) : 0f;
                float low = LowestOffset(p);
                if (p.P.GetPositionY() + low < g)
                {
                    p.P.SetPositionY(g - low);
                    if (p.P.GetSpeed(1) < -1.5f)
                    {
                        // сильный удар: отскок с потерей энергии
                        p.P.InvertSpeed(1, 0.4f);
                        p.P.DampHorizontal(0.75f);
                        p.P.DampSpin(0.6f);
                    }
                    else
                    {
                        // скольжение и кувыркание по земле: трение гасит скорость и вращение
                        p.P.ZeroVerticalSpeed();
                        float f = Math.Max(0f, 1f - 6f * dt);
                        p.P.DampHorizontal(f);
                        p.P.DampSpin(f);

                        float vx = p.P.GetSpeed(0);
                        float vz = p.P.GetSpeed(2);
                        if (vx * vx + vz * vz < 0.06f)
                        {
                            p.P.Stop();
                            p.Resting = true;
                        }
                    }
                }
            }
        }

        // кусок остановился: он опрокидывается в ближайшее устойчивое положение - на самую большую грань
        // (углы по X и Z кратны 90 градусам, центр тяжести ниже всего), а не остается стоять на ребре
        private void Settle(BoxPiece p, float dt, Func<float, float, float> ground)
        {
            if (!p.HasTarget)
                ChooseRestOrientation(p);

            float k = Math.Min(1f, 5f * dt);
            float ax = p.P.GetAngle(0);
            float az = p.P.GetAngle(2);
            float dx = p.TargetX - ax;
            float dz = p.TargetZ - az;
            bool done = Math.Abs(dx) <= 0.3f && Math.Abs(dz) <= 0.3f;
            if (done)
            {
                p.P.SetAngle(0, p.TargetX);
                p.P.SetAngle(2, p.TargetZ);
            }
            else
            {
                p.P.SetAngle(0, ax + dx * k);
                p.P.SetAngle(2, az + dz * k);
            }

            float g = ground != null ? ground(p.P.GetPositionX(), p.P.GetPositionZ()) : 0f;
            p.P.SetPositionY(g - LowestOffset(p));
            if (done)
                p.Settled = true;
        }

        // перебирает все положения с углами, кратными 90 градусам, и выбирает то, в котором центр куска ниже всего
        // (кусок лежит на самой большой грани); из равноценных берется ближайшее к текущему повороту
        private void ChooseRestOrientation(BoxPiece p)
        {
            float curX = p.P.GetAngle(0);
            float curZ = p.P.GetAngle(2);
            float bestHeight = float.MaxValue;
            float bestDist = float.MaxValue;
            float bestX = 0f;
            float bestZ = 0f;

            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    float height = -LowestOffset(p, i * 90f, j * 90f);
                    // тот же угол, но с кратным 360 градусам сдвигом, ближайший к текущему
                    float tx = NearestEquivalent(i * 90f, curX);
                    float tz = NearestEquivalent(j * 90f, curZ);
                    float dist = Math.Abs(tx - curX) + Math.Abs(tz - curZ);

                    bool lower = height < bestHeight - 0.001f;
                    bool sameButCloser = Math.Abs(height - bestHeight) <= 0.001f && dist < bestDist;
                    if (lower || sameButCloser)
                    {
                        bestHeight = height;
                        bestDist = dist;
                        bestX = tx;
                        bestZ = tz;
                    }
                }
            }

            p.TargetX = bestX;
            p.TargetZ = bestZ;
            p.HasTarget = true;
        }

        private static float NearestEquivalent(float angle, float reference)
        {
            return angle + 360f * (float)Math.Round((reference - angle) / 360.0);
        }

        private float LowestOffset(BoxPiece p)
        {
            return LowestOffset(p, p.P.GetAngle(0), p.P.GetAngle(2));
        }

        // смещение самого нижнего угла куска от его центра по вертикали (отрицательное число) при поворотах
        // вокруг X и Z на заданные углы. Порядок поворотов: Z, X, Y; поворот вокруг Y высоту не меняет
        private float LowestOffset(BoxPiece p, float rxDegrees, float rzDegrees)
        {
            double rx = rxDegrees * Math.PI / 180.0;
            double rz = rzDegrees * Math.PI / 180.0;
            float sinZ = (float)Math.Sin(rz), cosZ = (float)Math.Cos(rz);
            float sinX = (float)Math.Sin(rx), cosX = (float)Math.Cos(rx);

            float lowest = float.MaxValue;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        float y = (sx * p.HX * sinZ + sy * p.HY * cosZ) * cosX - sz * p.HZ * sinX;
                        if (y < lowest)
                            lowest = y;
                    }
                }
            }
            return lowest;
        }

        // ---------------------------------------------------------
        // ОТРИСОВКА И СТОЛКНОВЕНИЯ
        // ---------------------------------------------------------

        /// <summary>Рисует все куски (целая коробка или обломки).</summary>
        public void Draw()
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                BoxPiece p = pieces[i];
                if (!p.Model.IsLoaded)
                    continue;

                Gl.glPushMatrix();
                Gl.glTranslatef(p.P.GetPositionX(), p.P.GetPositionY(), p.P.GetPositionZ());
                Gl.glRotatef(p.P.GetAngle(1), 0f, 1f, 0f);
                Gl.glRotatef(p.P.GetAngle(0), 1f, 0f, 0f);
                Gl.glRotatef(p.P.GetAngle(2), 0f, 0f, 1f);
                Gl.glTranslatef(-p.CX, -p.CY, -p.CZ);
                p.Model.DrawModel();
                Gl.glPopMatrix();
            }
        }

        /// <summary>
        /// Мешает ли целая коробка пройти игроку (круг радиуса radius в точке (px, pz)).
        /// Разрушенная коробка не мешает.
        /// </summary>
        public bool Blocks(float px, float pz, float radius)
        {
            if (exploded)
                return false;

            double a = Yaw * Math.PI / 180.0;
            float c = (float)Math.Cos(a);
            float s = (float)Math.Sin(a);
            float dx = px - X;
            float dz = pz - Z;
            float lx = c * dx - s * dz;
            float lz = s * dx + c * dz;
            return lx > minX - radius && lx < maxX + radius && lz > minZ - radius && lz < maxZ + radius;
        }
    }
}
