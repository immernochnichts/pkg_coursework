using System;
using Tao.OpenGl;
using lab14_stasyuk;

namespace lab15_stasyuk
{
    /// <summary>
    /// Огонь в костре: зацикленный анимированный спрайт пламени (атлас из 77 кадров: 11 столбцов, 7 строк)
    /// и зацикленный звук горения. Спрайт поворачивается к наблюдателю вокруг вертикальной оси, пламя остается прямым.
    /// Громкость звука зависит от расстояния до костра. Огонь принадлежит импортированной модели костра:
    /// при скрытии импортированных моделей он исчезает вместе со звуком.
    /// </summary>
    public class CampfireFire
    {
        private readonly float x, z;
        private readonly float bottomY;
        private readonly float height;

        // наибольшая громкость звука костра (0..1) у самого костра; запись звука громкая, поэтому берется малая доля
        private const float MaxVolume = 0.2f;

        private SpriteAnimation flame = new SpriteAnimation("zone/models/pfx_ani-fire01", 11, 7, 77, 24f);
        private WaveSound sound;
        private bool soundTried = false;

        /// <param name="bottomY">высота нижнего края пламени (внутри бочки)</param>
        /// <param name="height">высота кадра пламени</param>
        public CampfireFire(float x, float bottomY, float z, float height)
        {
            this.x = x;
            this.z = z;
            this.bottomY = bottomY;
            this.height = height;
        }

        /// <summary>
        /// Обновление звука: active - огонь должен гореть (модели показаны, меню закрыто);
        /// listenerX, listenerZ - положение наблюдателя на плане.
        /// </summary>
        public void Update(float listenerX, float listenerZ, bool active)
        {
            if (!soundTried)
            {
                soundTried = true;
                sound = WaveSound.FromResource("sounds.campfire.wav");
            }
            if (sound == null)
                return;

            if (!active)
            {
                if (sound.IsPlaying)
                    sound.Stop();
                return;
            }

            // громкость падает с расстоянием: у костра - MaxVolume, дальше 25 м звука почти нет
            float dx = listenerX - x;
            float dz = listenerZ - z;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            float k = 1f - (d - 1.5f) / 25f;
            if (k < 0f)
                k = 0f;
            if (k > 1f)
                k = 1f;
            float vol = MaxVolume * k * k;

            if (!sound.IsLooping)
                sound.PlayLoop(vol);
            else
                sound.SetVolume(vol);
        }

        /// <summary>
        /// Рисует пламя (после непрозрачных объектов). right - ось камеры "вправо" в мировых координатах,
        /// из нее берется только горизонтальная составляющая.
        /// </summary>
        public void Draw(float time, float[] right)
        {
            if (!ImportedModels.Visible)
                return;

            float rx = right[0];
            float rz = right[2];
            float len = (float)Math.Sqrt(rx * rx + rz * rz);
            if (len < 0.0001f)
            {
                rx = 1f;
                rz = 0f;
            }
            else
            {
                rx /= len;
                rz /= len;
            }

            float[] r = { rx, 0f, rz };
            float[] up = { 0f, 1f, 0f };

            // атлас: ширина кадра относится к высоте как 7 : 11
            float width = height * 7f / 11f;
            int frame = (int)(time * flame.FramesPerSecond) % flame.FrameCount;

            SpriteAnimation.BeginBlend();
            flame.DrawFrame(frame, x, bottomY + height * 0.5f, z, width, height, r, up, 1f, true);
            SpriteAnimation.EndBlend();
        }

        /// <summary>Останавливает звук (закрытие сцены, меню).</summary>
        public void StopSound()
        {
            if (sound != null)
                sound.Stop();
        }

        public void Shutdown()
        {
            if (sound != null)
            {
                sound.Dispose();
                sound = null;
            }
            soundTried = false;
        }
    }
}
