using System;

namespace lab15_stasyuk
{
    /// <summary>
    /// Частица: материальная точка с размером, временем жизни, ускорением, затуханием, скоростью и вращением.
    /// За основу взят класс из методических указаний. Что изменено:
    ///  - исправлены присвоения в конструкторе (координата z записывалась в position[1], сила обнулялась только по оси X);
    ///  - затухание ускорения применяется ко всему вектору, а не только к положительным компонентам
    ///    (иначе ускорение, направленное в отрицательную сторону, не затухало бы никогда);
    ///  - добавлено вращение: углы Эйлера и угловые скорости по трем осям.
    /// </summary>
    public class Particle
    {
        // позиция частицы
        private float[] position = new float[3];
        // размер
        private float size;
        // оставшееся и полное время жизни
        private float lifeTime;
        private float maxLifeTime;
        // вектор гравитации
        private float[] grav = new float[3];
        // ускорение частицы (например, от взрыва)
        private float[] power = new float[3];
        // коэффициент затухания силы (убыль модуля ускорения в секунду)
        private float attenuation;
        // набранная скорость
        private float[] speed = new float[3];
        // момент последнего обновления
        private float lastTime;
        // вращение: углы поворота вокруг осей X, Y, Z (градусы) и угловые скорости (градусы в секунду)
        private float[] angle = new float[3];
        private float[] spin = new float[3];

        public Particle(float x, float y, float z, float size, float lifeTime, float startTime)
        {
            this.size = size;
            this.lifeTime = lifeTime;
            maxLifeTime = lifeTime;

            position[0] = x;
            position[1] = y;
            position[2] = z;

            grav[0] = 0f;
            grav[1] = -9.8f;
            grav[2] = 0f;

            attenuation = 3.33f;
            lastTime = startTime;
        }

        // ---------------------------------------------------------
        // НАСТРОЙКА
        // ---------------------------------------------------------

        /// <summary>Ускорение, действующее на частицу (затухает со временем).</summary>
        public void SetPower(float x, float y, float z)
        {
            power[0] = x;
            power[1] = y;
            power[2] = z;
        }

        /// <summary>Вектор ускорения свободного падения; по умолчанию (0, -9.8, 0). Для дыма можно задать подъемную силу.</summary>
        public void SetGravity(float x, float y, float z)
        {
            grav[0] = x;
            grav[1] = y;
            grav[2] = z;
        }

        public void SetAttenuation(float newValue)
        {
            attenuation = newValue;
        }

        public void SetSpeed(float x, float y, float z)
        {
            speed[0] = x;
            speed[1] = y;
            speed[2] = z;
        }

        public void SetSpin(float x, float y, float z)
        {
            spin[0] = x;
            spin[1] = y;
            spin[2] = z;
        }

        public void SetAngle(int axis, float value)
        {
            angle[axis] = value;
        }

        public void SetPositionY(float y)
        {
            position[1] = y;
        }

        public void SetPositionXZ(float x, float z)
        {
            position[0] = x;
            position[2] = z;
        }

        // ---------------------------------------------------------
        // ИЗМЕНЕНИЕ СКОРОСТИ (удары, трение)
        // ---------------------------------------------------------

        /// <summary>Инвертирование скорости по оси с затуханием (отскок от земли).</summary>
        public void InvertSpeed(int axis, float attenuationFactor)
        {
            speed[axis] *= -1f * attenuationFactor;
        }

        /// <summary>Гашение горизонтальной скорости (трение, потеря энергии при ударе).</summary>
        public void DampHorizontal(float factor)
        {
            speed[0] *= factor;
            speed[2] *= factor;
        }

        /// <summary>Отражение горизонтальной скорости от препятствия.</summary>
        public void ReflectHorizontal(float factor)
        {
            speed[0] *= -factor;
            speed[2] *= -factor;
        }

        public void DampSpin(float factor)
        {
            spin[0] *= factor;
            spin[1] *= factor;
            spin[2] *= factor;
        }

        /// <summary>Сопротивление воздуха: скорость затухает по экспоненте с коэффициентом coefficient (1/с) за время dTime.</summary>
        public void Drag(float coefficient, float dTime)
        {
            if (dTime < 0f)
                dTime = 0f;
            if (dTime > 0.1f)
                dTime = 0.1f;
            float k = (float)Math.Exp(-coefficient * dTime);
            speed[0] *= k;
            speed[1] *= k;
            speed[2] *= k;
        }

        public void ZeroVerticalSpeed()
        {
            speed[1] = 0f;
        }

        /// <summary>Остановка частицы: скорость, ускорение и вращение обнуляются.</summary>
        public void Stop()
        {
            for (int a = 0; a < 3; a++)
            {
                speed[a] = 0f;
                power[a] = 0f;
                spin[a] = 0f;
            }
        }

        // ---------------------------------------------------------
        // ОБНОВЛЕНИЕ
        // ---------------------------------------------------------

        /// <summary>
        /// Обновление положения и поворота частицы на момент timeNow. Разница времени с прошлым обновлением
        /// ограничена 0,1 с, чтобы после паузы частица не совершала скачок.
        /// </summary>
        public void UpdatePosition(float timeNow)
        {
            float dTime = timeNow - lastTime;
            if (dTime < 0f)
                dTime = 0f;
            if (dTime > 0.1f)
                dTime = 0.1f;
            lifeTime -= dTime;
            lastTime = timeNow;

            // ускорение от взрыва затухает: модуль вектора уменьшается на attenuation в секунду
            float pm = (float)Math.Sqrt(power[0] * power[0] + power[1] * power[1] + power[2] * power[2]);
            if (pm > 0f)
            {
                float newModule = pm - attenuation * dTime;
                float k = newModule <= 0f ? 0f : newModule / pm;
                for (int a = 0; a < 3; a++)
                    power[a] *= k;
            }

            for (int a = 0; a < 3; a++)
            {
                float acceleration = grav[a] + power[a];
                position[a] += speed[a] * dTime + 0.5f * acceleration * dTime * dTime;
                speed[a] += acceleration * dTime;

                angle[a] += spin[a] * dTime;
                if (angle[a] > 360f || angle[a] < -360f)
                    angle[a] %= 360f;
            }
        }

        // ---------------------------------------------------------
        // ПОЛУЧЕНИЕ ПАРАМЕТРОВ
        // ---------------------------------------------------------

        public bool IsLife()
        {
            return lifeTime > 0f;
        }

        /// <summary>Доля оставшегося времени жизни (1 - только создана, 0 - исчезла).</summary>
        public float LifeFraction
        {
            get { return maxLifeTime > 0f ? Math.Max(0f, lifeTime / maxLifeTime) : 0f; }
        }

        public float GetSize() { return size; }
        public float GetPositionX() { return position[0]; }
        public float GetPositionY() { return position[1]; }
        public float GetPositionZ() { return position[2]; }
        public float GetSpeed(int axis) { return speed[axis]; }
        public float GetAngle(int axis) { return angle[axis]; }
    }
}
