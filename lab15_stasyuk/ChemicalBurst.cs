using System;
using Tao.OpenGl;

namespace lab15_stasyuk
{
    /// <summary>
    /// Эффекты химической реакции: короткая яркая вспышка и облако зеленого дыма. Облако - система частиц:
    /// клубы дыма появляются один за другим у горлышка колбы, разлетаются в стороны и поднимаются с разной скоростью,
    /// замедляются сопротивлением воздуха, покачиваются, растут, вращаются в плоскости экрана и растворяются.
    /// Каждый клуб рисуется двумя мягкими пятнами (полупрозрачный круг, плавно гаснущий к краю), повернутыми к камере;
    /// второе пятно смещено и делает край клуба неровным. Текстуры не нужны.
    /// Класс также сообщает силу вспышки, по которой сцена на короткое время подсвечивает окружение зеленым светом.
    /// </summary>
    public class ChemicalBurst
    {
        private const int PuffCount = 40;       // количество клубов дыма
        private const float FlashTime = 0.30f;  // длительность вспышки (с)
        private const float LightTime = 0.70f;  // длительность подсветки окружения (с)

        // мягкое пятно: кольца от центра к краю и прозрачность на каждом кольце
        private const int Segments = 20;
        private static readonly float[] RingRadius = { 0f, 0.35f, 0.7f, 1f };
        private static readonly float[] RingAlpha = { 1f, 0.75f, 0.3f, 0f };
        private static readonly float[] CosTable = new float[Segments + 1];
        private static readonly float[] SinTable = new float[Segments + 1];

        // клуб дыма: частица с положением и скоростью плюс параметры вида
        private class Puff
        {
            public Particle P;
            public float Start;         // момент появления
            public float Life;          // время жизни
            public float Radius0;       // радиус при появлении
            public float Radius1;       // радиус к концу жизни
            public float Rotation;      // поворот в плоскости экрана (градусы)
            public float Spin;          // скорость вращения (градусов в секунду)
            public float Stretch;       // вытянутость пятна
            public float R, G, B;       // цвет
            public float MaxAlpha;      // наибольшая непрозрачность
            public float Brightness;    // яркость клуба
            public float WobbleAmp;     // размах бокового покачивания
            public float WobbleFreq;    // частота покачивания
            public float WobblePhase;
            public float SatAngle;      // направление смещения второго пятна
            public float PrevTime;
            public float Depth;         // расстояние вдоль взгляда (для сортировки)
        }

        private Puff[] puffs = new Puff[PuffCount];
        private Puff[] visible = new Puff[PuffCount];
        private Random rnd = new Random();
        private bool active = false;
        private float startTime = 0f;
        private float cx, cy, cz;

        static ChemicalBurst()
        {
            for (int i = 0; i <= Segments; i++)
            {
                double a = 2.0 * Math.PI * i / Segments;
                CosTable[i] = (float)Math.Cos(a);
                SinTable[i] = (float)Math.Sin(a);
            }
        }

        /// <summary>Эффект еще виден (идет вспышка или остались клубы дыма).</summary>
        public bool IsActive
        {
            get { return active; }
        }

        private float Rand(float a, float b)
        {
            return a + (b - a) * (float)rnd.NextDouble();
        }

        /// <summary>Начало реакции в точке (x, y, z) в момент времени time.</summary>
        public void Start(float x, float y, float z, float time)
        {
            cx = x;
            cy = y;
            cz = z;
            startTime = time;
            active = true;

            for (int i = 0; i < PuffCount; i++)
            {
                Puff p = new Puff();
                // клубы появляются один за другим в течение 0,9 с
                p.Start = time + 0.04f + 0.9f * i / PuffCount + Rand(0f, 0.05f);
                p.Life = Rand(2.2f, 3.6f);

                // начальное положение: у горлышка, в небольшом круге
                double around = rnd.NextDouble() * 2.0 * Math.PI;
                float spread = Rand(0f, 0.14f);
                p.P = new Particle(x + (float)Math.Cos(around) * spread, y + Rand(0f, 0.1f),
                    z + (float)Math.Sin(around) * spread, 1f, 1e9f, p.Start);

                // скорость: вверх, с отклонением от вертикали до 40 градусов; у разных клубов она сильно различается
                float v = Rand(0.6f, 2.0f);
                float tilt = Rand(0f, 40f) * (float)Math.PI / 180f;
                double az = rnd.NextDouble() * 2.0 * Math.PI;
                p.P.SetSpeed(v * (float)Math.Sin(tilt) * (float)Math.Cos(az), v * (float)Math.Cos(tilt),
                    v * (float)Math.Sin(tilt) * (float)Math.Sin(az));
                // вместо силы тяжести - небольшая подъемная сила теплого дыма
                p.P.SetGravity(0f, 0.15f, 0f);

                p.Radius0 = Rand(0.10f, 0.20f);
                p.Radius1 = Rand(0.45f, 0.85f);
                p.Rotation = Rand(0f, 360f);
                p.Spin = Rand(-70f, 70f);
                p.Stretch = Rand(0.75f, 1.30f);

                // цвет от зеленого до желто-зеленого
                float k = (float)rnd.NextDouble();
                p.R = 0.25f + 0.35f * k;
                p.G = 0.75f + 0.20f * k;
                p.B = 0.20f + 0.10f * k;
                p.MaxAlpha = Rand(0.22f, 0.42f);
                p.Brightness = Rand(0.70f, 1.05f);
                p.WobbleAmp = Rand(0.12f, 0.35f);
                p.WobbleFreq = Rand(1.5f, 3.2f);
                p.WobblePhase = Rand(0f, 6.28f);
                p.SatAngle = Rand(0f, 6.28f);
                p.PrevTime = p.Start;
                puffs[i] = p;
            }
        }

        /// <summary>
        /// Сила вспышки от 1 (в момент реакции) до 0 (через LightTime секунд); используется для подсветки окружения.
        /// </summary>
        public float FlashIntensity(float time)
        {
            if (!active)
                return 0f;
            float k = 1f - (time - startTime) / LightTime;
            return k <= 0f ? 0f : k * k;
        }

        /// <summary>
        /// Расчет и рисование эффекта в момент времени time. right и up - оси камеры в мировых координатах:
        /// пятна всегда повернуты к наблюдателю. Рисовать нужно между SpriteAnimation.BeginBlend и EndBlend.
        /// </summary>
        public void Draw(float time, float[] right, float[] up)
        {
            if (!active)
                return;

            // направление на наблюдателя: векторное произведение осей камеры
            float bx = right[1] * up[2] - right[2] * up[1];
            float by = right[2] * up[0] - right[0] * up[2];
            float bz = right[0] * up[1] - right[1] * up[0];

            // обновление клубов; видимые собираются в массив и сортируются от дальних к ближним
            int count = 0;
            bool anyAlive = false;
            for (int i = 0; i < PuffCount; i++)
            {
                Puff p = puffs[i];
                if (p == null)
                    continue;
                float age = time - p.Start;
                if (age >= p.Life)
                    continue;
                anyAlive = true;
                if (age < 0f)
                    continue;

                float dt = time - p.PrevTime;
                p.PrevTime = time;
                p.P.UpdatePosition(time);
                p.P.Drag(1.0f, dt);
                p.Rotation += p.Spin * Math.Min(Math.Max(dt, 0f), 0.1f);
                p.Depth = p.P.GetPositionX() * bx + p.P.GetPositionY() * by + p.P.GetPositionZ() * bz;

                // вставка с сохранением порядка по возрастанию расстояния к наблюдателю
                int j = count++;
                while (j > 0 && visible[j - 1].Depth > p.Depth)
                {
                    visible[j] = visible[j - 1];
                    j--;
                }
                visible[j] = p;
            }

            Gl.glDisable(Gl.GL_TEXTURE_2D);

            // дым: обычное смешивание
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            for (int i = 0; i < count; i++)
            {
                Puff p = visible[i];
                float age = time - p.Start;
                float t = age / p.Life;
                float fadeIn = Math.Min(1f, age / 0.25f);
                float fadeOut = Math.Min(1f, (p.Life - age) / (0.5f * p.Life));
                float alpha = p.MaxAlpha * fadeIn * fadeOut;
                float radius = p.Radius0 + (p.Radius1 - p.Radius0) * (float)Math.Sqrt(t);
                float shade = (1f - 0.35f * t) * p.Brightness;
                float cr = p.R * shade, cg = p.G * shade, cb = p.B * shade;

                // боковое покачивание вдоль оси "вправо" (нарастает за первую секунду)
                float wobble = p.WobbleAmp * (float)Math.Sin(p.WobbleFreq * age + p.WobblePhase) * Math.Min(1f, age);
                float px = p.P.GetPositionX() + right[0] * wobble;
                float py = p.P.GetPositionY() + right[1] * wobble;
                float pz = p.P.GetPositionZ() + right[2] * wobble;

                // основное пятно
                DrawSoftDisc(px, py, pz, radius * p.Stretch, radius / p.Stretch, p.Rotation,
                    cr, cg, cb, alpha, right, up);

                // второе, меньшее пятно со смещением: край клуба становится неровным
                float sx = 0.45f * radius * (float)Math.Cos(p.SatAngle);
                float sy = 0.45f * radius * (float)Math.Sin(p.SatAngle);
                DrawSoftDisc(px + right[0] * sx + up[0] * sy, py + right[1] * sx + up[1] * sy,
                    pz + right[2] * sx + up[2] * sy,
                    0.6f * radius, 0.6f * radius / p.Stretch, -p.Rotation, cr, cg, cb, alpha * 0.8f, right, up);
            }

            // вспышка: сложение цветов, яркое ядро и широкий зеленый ореол, быстро растут и гаснут
            float fa = time - startTime;
            if (fa < FlashTime)
            {
                float k = fa / FlashTime;
                float fade = (1f - k) * (1f - k);
                Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE);
                DrawSoftDisc(cx, cy + 0.1f, cz, 0.8f + 2.2f * k, 0.8f + 2.2f * k, 0f,
                    0.25f, 1.0f, 0.35f, 0.55f * fade, right, up);
                DrawSoftDisc(cx, cy + 0.1f, cz, 0.35f + 1.5f * k, 0.35f + 1.5f * k, 0f,
                    0.85f, 1.0f, 0.60f, 1.0f * fade, right, up);
            }

            if (!anyAlive && fa >= FlashTime)
                active = false;
        }

        // мягкое пятно: кольца, прозрачность которых плавно падает от центра к краю
        private static void DrawSoftDisc(float x, float y, float z, float radX, float radY, float rotationDegrees,
            float r, float g, float b, float alpha, float[] right, float[] up)
        {
            float rot = rotationDegrees * (float)Math.PI / 180f;
            float cr = (float)Math.Cos(rot);
            float sr = (float)Math.Sin(rot);

            // центральный веер
            Gl.glBegin(Gl.GL_TRIANGLE_FAN);
            Gl.glColor4f(r, g, b, alpha * RingAlpha[0]);
            Gl.glVertex3f(x, y, z);
            for (int i = 0; i <= Segments; i++)
                RingVertex(x, y, z, radX, radY, cr, sr, RingRadius[1], i, r, g, b, alpha * RingAlpha[1], right, up);
            Gl.glEnd();

            // кольца
            for (int ring = 1; ring < RingRadius.Length - 1; ring++)
            {
                Gl.glBegin(Gl.GL_QUAD_STRIP);
                for (int i = 0; i <= Segments; i++)
                {
                    RingVertex(x, y, z, radX, radY, cr, sr, RingRadius[ring], i, r, g, b, alpha * RingAlpha[ring], right, up);
                    RingVertex(x, y, z, radX, radY, cr, sr, RingRadius[ring + 1], i, r, g, b, alpha * RingAlpha[ring + 1], right, up);
                }
                Gl.glEnd();
            }
        }

        private static void RingVertex(float x, float y, float z, float radX, float radY, float cr, float sr,
            float ringRadius, int i, float r, float g, float b, float alpha, float[] right, float[] up)
        {
            float px = CosTable[i] * ringRadius * radX;
            float py = SinTable[i] * ringRadius * radY;
            float qx = px * cr - py * sr;
            float qy = px * sr + py * cr;
            Gl.glColor4f(r, g, b, alpha);
            Gl.glVertex3f(x + right[0] * qx + up[0] * qy, y + right[1] * qx + up[1] * qy, z + right[2] * qx + up[2] * qy);
        }
    }
}
