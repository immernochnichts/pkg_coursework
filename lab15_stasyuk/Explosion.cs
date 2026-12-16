using System;
using Tao.OpenGl;

namespace lab15_stasyuk
{
    /// <summary>
    /// Система частиц "взрыв": множество мелких вращающихся искр. В момент взрыва все частицы помещаются
    /// в эпицентр, каждой задается случайное направление и случайное ускорение в пределах заданной мощности.
    /// Далее частицы летят под действием гравитации, отскакивают от земли и гаснут к концу жизни.
    /// Частица рисуется дисплейным списком (маленький треугольник), поворачивается и окрашивается по времени жизни.
    /// За основу взят класс Explosion из методических указаний.
    /// </summary>
    public class Explosion
    {
        // позиция взрыва
        private float[] position = new float[3];
        // мощность: наибольшая начальная скорость частицы (м/с)
        private float _power;
        // максимальное количество частиц
        private const int MAX_PARTICLES = 1000;
        // текущее количество частиц
        private int _particles_now;
        // взрыв активирован
        private bool isStart = false;
        // массив частиц
        private Particle[] particleArray;
        // дисплейный список для рисования частицы
        private bool isDisplayList = false;
        private int displayListNom = 0;
        private Random rnd = new Random();

        // время, за которое ускорение взрыва затухает до нуля (с): чем оно короче, тем резче толчок
        private const float PushTime = 0.1f;

        /// <summary>Высота земли под точкой (x, z); если не задана, земля считается плоскостью y = 0.</summary>
        public Func<float, float, float> GroundHeight;

        /// <summary>Масштаб размера частиц (1 - обычный размер).</summary>
        public float SizeScale = 1f;

        /// <summary>Масштаб времени жизни частиц (1 - обычное время).</summary>
        public float LifeScale = 1f;

        // свои цвета частиц: от "горячего" в начале жизни к "холодному" в конце (по умолчанию - оранжевые искры)
        private bool customColors = false;
        private float[] hotColor = { 1f, 0.9f, 0.35f };
        private float[] coldColor = { 1f, 0.35f, 0.05f };

        // направленный взрыв: частицы летят внутри конуса вокруг оси (axis) с половинным углом раскрытия
        private bool directed = false;
        private float[] axis = { 0f, 1f, 0f };
        private float cosHalfAngle = 1f;

        public Explosion(float x, float y, float z, float power, int particleCount)
        {
            position[0] = x;
            position[1] = y;
            position[2] = z;

            _power = power;
            if (particleCount > MAX_PARTICLES)
                particleCount = MAX_PARTICLES;
            _particles_now = particleCount;
            particleArray = new Particle[particleCount];
        }

        /// <summary>Взрыв идет: частицы созданы и хотя бы одна еще живет.</summary>
        public bool IsActive
        {
            get { return isStart; }
        }

        public void SetNewPosition(float x, float y, float z)
        {
            position[0] = x;
            position[1] = y;
            position[2] = z;
        }

        public void SetNewPower(float newPower)
        {
            _power = newPower;
        }

        /// <summary>
        /// Направленный взрыв: все частицы летят внутри конуса с осью (x, y, z) и половинным углом раскрытия
        /// halfAngleDegrees (например, вверх из горлышка колбы).
        /// </summary>
        public void SetDirection(float x, float y, float z, float halfAngleDegrees)
        {
            float len = (float)Math.Sqrt(x * x + y * y + z * z);
            if (len < 0.0001f)
                return;
            axis[0] = x / len;
            axis[1] = y / len;
            axis[2] = z / len;
            cosHalfAngle = (float)Math.Cos(halfAngleDegrees * Math.PI / 180.0);
            directed = true;
        }

        /// <summary>Задает цвета частиц: в начале жизни (hot) и в конце жизни (cold); между ними цвет меняется плавно.</summary>
        public void SetColors(float hotR, float hotG, float hotB, float coldR, float coldG, float coldB)
        {
            hotColor[0] = hotR;
            hotColor[1] = hotG;
            hotColor[2] = hotB;
            coldColor[0] = coldR;
            coldColor[1] = coldG;
            coldColor[2] = coldB;
            customColors = true;
        }

        /// <summary>Возврат к взрыву во все стороны.</summary>
        public void ClearDirection()
        {
            directed = false;
        }

        // дисплейный список рисования частицы: небольшой треугольник
        private void CreateDisplayList()
        {
            displayListNom = Gl.glGenLists(1);
            Gl.glNewList(displayListNom, Gl.GL_COMPILE);
            Gl.glBegin(Gl.GL_TRIANGLES);
            Gl.glVertex3f(-0.5f, -0.3f, 0f);
            Gl.glVertex3f(0.5f, -0.3f, 0f);
            Gl.glVertex3f(0f, 0.6f, 0f);
            Gl.glEnd();
            Gl.glEndList();
            isDisplayList = true;
        }

        // случайный единичный вектор в верхней полусфере (искры летят вверх и в стороны)
        private void RandomDirection(out float dx, out float dy, out float dz)
        {
            float len2;
            do
            {
                dx = (float)(rnd.NextDouble() * 2.0 - 1.0);
                dy = (float)(rnd.NextDouble() * 2.0 - 1.0);
                dz = (float)(rnd.NextDouble() * 2.0 - 1.0);
                len2 = dx * dx + dy * dy + dz * dz;
            } while (len2 > 1f || len2 < 0.01f);

            float len = (float)Math.Sqrt(len2);
            dx /= len;
            dz /= len;
            dy = 0.25f + 0.75f * Math.Abs(dy / len);
        }

        // случайный единичный вектор внутри конуса вокруг оси взрыва: косинус угла отклонения распределен равномерно,
        // поэтому частицы заполняют конус равномерно по направлениям
        private void ConeDirection(out float dx, out float dy, out float dz)
        {
            float c = cosHalfAngle + (1f - cosHalfAngle) * (float)rnd.NextDouble();
            float s = (float)Math.Sqrt(1f - c * c);
            float phi = (float)(rnd.NextDouble() * 2.0 * Math.PI);

            // два вектора, перпендикулярных оси
            float tx = Math.Abs(axis[1]) < 0.99f ? 0f : 1f;
            float ty = Math.Abs(axis[1]) < 0.99f ? 1f : 0f;
            float ux = axis[1] * 0f - axis[2] * ty;
            float uy = axis[2] * tx - axis[0] * 0f;
            float uz = axis[0] * ty - axis[1] * tx;
            float ul = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz);
            ux /= ul;
            uy /= ul;
            uz /= ul;
            float wx = axis[1] * uz - axis[2] * uy;
            float wy = axis[2] * ux - axis[0] * uz;
            float wz = axis[0] * uy - axis[1] * ux;

            float cp = (float)Math.Cos(phi) * s;
            float sp = (float)Math.Sin(phi) * s;
            dx = axis[0] * c + ux * cp + wx * sp;
            dy = axis[1] * c + uy * cp + wy * sp;
            dz = axis[2] * c + uz * cp + wz * sp;
        }

        /// <summary>Взрыв: создает частицы в эпицентре и задает им случайные направление, ускорение и вращение.</summary>
        public void Boooom(float timeStart)
        {
            if (!isDisplayList)
                CreateDisplayList();

            for (int ax = 0; ax < _particles_now; ax++)
            {
                // размер частицы (м) и время жизни (с) случайны
                float size = (0.06f + (float)rnd.NextDouble() * 0.10f) * SizeScale;
                float life = (1.2f + (float)rnd.NextDouble() * 1.8f) * LifeScale;
                Particle p = new Particle(position[0], position[1], position[2], size, life, timeStart);

                float dx, dy, dz;
                if (directed)
                    ConeDirection(out dx, out dy, out dz);
                else
                    RandomDirection(out dx, out dy, out dz);

                // начальная скорость - от 25 до 100% мощности; ускорение подбирается так,
                // чтобы за время PushTime частица набрала эту скорость
                float v = _power * (0.25f + 0.75f * (float)rnd.NextDouble());
                float a = 2f * v / PushTime;
                p.SetPower(dx * a, dy * a, dz * a);
                p.SetAttenuation(a / PushTime);

                // вращение: случайная угловая скорость вокруг каждой оси
                p.SetSpin(RandomSpin(), RandomSpin(), RandomSpin());
                particleArray[ax] = p;
            }

            isStart = true;
        }

        private float RandomSpin()
        {
            float s = 300f + (float)rnd.NextDouble() * 900f;
            return rnd.Next(2) == 0 ? s : -s;
        }

        /// <summary>Остановка взрыва: частицы пропадают.</summary>
        public void Stop()
        {
            isStart = false;
        }

        /// <summary>
        /// Расчет текущего состояния взрыва и рисование частиц. Вызывается в каждом кадре
        /// после рисования непрозрачных объектов.
        /// </summary>
        public void Calculate(float time)
        {
            if (!isStart)
                return;

            // частицы светятся сами: без освещения, цвета складываются, глубина не записывается
            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glDisable(Gl.GL_TEXTURE_2D);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE);
            Gl.glDepthMask(Gl.GL_FALSE);

            bool anyAlive = false;
            for (int ax = 0; ax < _particles_now; ax++)
            {
                Particle p = particleArray[ax];
                if (!p.IsLife())
                    continue;
                anyAlive = true;

                p.UpdatePosition(time);

                // отражение от земли: инвертируем скорость по оси Y, энергия падает на 40%
                float ground = GroundHeight != null ? GroundHeight(p.GetPositionX(), p.GetPositionZ()) : 0f;
                if (p.GetPositionY() < ground)
                {
                    p.SetPositionY(ground);
                    if (p.GetSpeed(1) < 0f)
                    {
                        p.InvertSpeed(1, 0.6f);
                        p.DampHorizontal(0.8f);
                    }
                }

                // цвет: от желто-белого к темно-красному, прозрачность падает к концу жизни
                float f = p.LifeFraction;
                if (customColors)
                {
                    Gl.glColor4f(coldColor[0] + (hotColor[0] - coldColor[0]) * f,
                        coldColor[1] + (hotColor[1] - coldColor[1]) * f,
                        coldColor[2] + (hotColor[2] - coldColor[2]) * f, f);
                }
                else
                {
                    Gl.glColor4f(1f, 0.35f + 0.55f * f, 0.05f + 0.30f * f * f, f);
                }

                Gl.glPushMatrix();
                Gl.glTranslatef(p.GetPositionX(), p.GetPositionY(), p.GetPositionZ());
                Gl.glRotatef(p.GetAngle(0), 1f, 0f, 0f);
                Gl.glRotatef(p.GetAngle(1), 0f, 1f, 0f);
                Gl.glRotatef(p.GetAngle(2), 0f, 0f, 1f);
                float size = p.GetSize();
                Gl.glScalef(size, size, size);
                Gl.glCallList(displayListNom);
                Gl.glPopMatrix();
            }

            Gl.glDepthMask(Gl.GL_TRUE);
            Gl.glDisable(Gl.GL_BLEND);
            Gl.glEnable(Gl.GL_LIGHTING);

            if (!anyAlive)
                isStart = false;
        }
    }
}
