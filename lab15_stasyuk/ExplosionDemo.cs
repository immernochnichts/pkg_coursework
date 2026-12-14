using System;
using Tao.OpenGl;
using lab14_stasyuk;

namespace lab15_stasyuk
{
    /// <summary>
    /// Взрыв канистры в сцене: на траве рядом с БТР стоят канистра и три деревянные коробки (две внизу, одна сверху).
    /// По команде канистра исчезает, на ее месте появляется анимированный спрайт взрыва (огненный шар и дым),
    /// проигрывается звук, разлетаются искры (система частиц) и семь кусков каждой коробки (частицы-модели).
    /// Куски вращаются в полете, отскакивают от земли и препятствий и остаются лежать на земле.
    /// Команда восстановления возвращает канистру и коробки на место.
    /// Объекты - импортированные модели: при скрытии импортированных моделей они пропадают вместе с эффектами.
    /// </summary>
    public class ExplosionDemo
    {
        private const string ModelFolder = "Models/zone/";
        private const string TextureFolder = "zone/models";

        // положение эпицентра над землей (середина канистры)
        private const float EpicenterHeight = 0.3f;

        private ModelInstance canister;
        private anModelLoader[] boxModels = new anModelLoader[7];
        private DestructibleBox[] boxes;
        private Explosion sparks;
        private SpriteAnimation fireball;
        private SpriteAnimation smoke;
        private WaveSound explosionSound;

        private bool triedToLoad = false;
        private bool ready = false;
        private bool exploded = false;
        private float explosionTime = 0f;
        private float ex, ey, ez;

        /// <summary>Высота земли под точкой плана (x, z).</summary>
        public Func<float, float, float> GroundHeight;

        /// <summary>Попадает ли точка (x, y, z) в препятствие сцены (для отскока обломков).</summary>
        public Func<float, float, float, bool> Collides;

        public ExplosionDemo(float canisterX, float canisterZ, float canisterYaw)
        {
            canister = new ModelInstance(ModelFolder + "kanistra.obj", TextureFolder, canisterX, 0f, canisterZ, canisterYaw, 1f);
            canister.Centered = true;
            canister.Solid = true;

            sparks = new Explosion(canisterX, EpicenterHeight, canisterZ, 10f, 220);

            // атласы спрайтов: взрыв - 8 столбцов и 7 строк (56 кадров), дым - такой же атлас
            fireball = new SpriteAnimation("zone/models/pfx_ani-explosion-02", 8, 7, 56, 30f);
            smoke = new SpriteAnimation("zone/models/pfx_ani-explosion-02a", 8, 7, 56, 30f);
        }

        /// <summary>Канистра уже взорвалась.</summary>
        public bool Exploded
        {
            get { return exploded; }
        }

        // модели загружаются при первом обращении (контекст OpenGL уже активен)
        private bool EnsureLoaded()
        {
            if (!triedToLoad)
            {
                triedToLoad = true;
                bool ok = true;
                for (int i = 0; i < boxModels.Length; i++)
                {
                    boxModels[i] = new anModelLoader();
                    if (boxModels[i].LoadModel(ModelFolder + "box_prt" + (i + 1) + ".obj", TextureFolder) != 0)
                        ok = false;
                }

                if (ok)
                {
                    // три коробки: две на земле рядом, третья сверху на них; небольшие повороты для естественного вида
                    float h = boxModels[0].MaxY;
                    for (int i = 1; i < boxModels.Length; i++)
                        h = Math.Max(h, boxModels[i].MaxY);

                    boxes = new DestructibleBox[3];
                    boxes[0] = new DestructibleBox(boxModels, 16.26f, 0f, 8.0f, 8f);
                    boxes[1] = new DestructibleBox(boxModels, 17.24f, 0f, 8.1f, -5f);
                    boxes[2] = new DestructibleBox(boxModels, 16.75f, h - 0.01f, 8.05f, 20f);
                    ready = true;
                }
            }
            return ready;
        }

        // ---------------------------------------------------------
        // УПРАВЛЕНИЕ
        // ---------------------------------------------------------

        /// <summary>Взрыв: канистра исчезает, запускаются спрайт, звук, искры и разлет кусков коробок.</summary>
        public void Trigger(float time, float listenerX, float listenerZ)
        {
            if (exploded || !ImportedModels.Visible || !EnsureLoaded())
                return;

            exploded = true;
            explosionTime = time;
            ex = canister.X;
            ez = canister.Z;
            float g = GroundHeight != null ? GroundHeight(ex, ez) : 0f;
            ey = g + EpicenterHeight;

            for (int i = 0; i < boxes.Length; i++)
                boxes[i].Explode(ex, ey, ez, time);

            sparks.GroundHeight = GroundHeight;
            sparks.SetNewPosition(ex, ey, ez);
            sparks.Boooom(time);

            // звук: чем дальше наблюдатель, тем тише (но не тише трети)
            if (explosionSound == null)
                explosionSound = WaveSound.FromResource("sounds.explosion.wav");
            if (explosionSound != null)
            {
                float dx = listenerX - ex;
                float dz = listenerZ - ez;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                float vol = 1.2f - d / 60f;
                if (vol > 1f)
                    vol = 1f;
                if (vol < 0.33f)
                    vol = 0.33f;
                explosionSound.Play(vol);
            }
        }

        /// <summary>Возвращает канистру и коробки на место (для повторной демонстрации).</summary>
        public void Restore()
        {
            if (!exploded)
                return;
            exploded = false;
            sparks.Stop();
            if (explosionSound != null)
                explosionSound.Stop();
            if (ready)
            {
                for (int i = 0; i < boxes.Length; i++)
                    boxes[i].Reset();
            }
        }

        /// <summary>Останавливает звук (при закрытии сцены или показе меню).</summary>
        public void StopSound()
        {
            if (explosionSound != null)
                explosionSound.Stop();
        }

        // ---------------------------------------------------------
        // РАСЧЕТ, СТОЛКНОВЕНИЯ, РИСОВАНИЕ
        // ---------------------------------------------------------

        /// <summary>Расчет полета обломков; вызывается в каждом кадре.</summary>
        public void Update(float time)
        {
            if (!ImportedModels.Visible || !EnsureLoaded() || !exploded)
                return;
            for (int i = 0; i < boxes.Length; i++)
                boxes[i].Update(time, GroundHeight, Collides);
        }

        /// <summary>Мешают ли пройти канистра и целые коробки (разрушенные и взорвавшаяся канистра не мешают).</summary>
        public bool Blocks(float x, float z, float radius)
        {
            if (!ImportedModels.Visible || exploded || !EnsureLoaded())
                return false;
            if (canister.Blocks(x, z, radius))
                return true;
            for (int i = 0; i < boxes.Length; i++)
            {
                if (boxes[i].Blocks(x, z, radius))
                    return true;
            }
            return false;
        }

        /// <summary>Рисует непрозрачные объекты: канистру, целые коробки или обломки.</summary>
        public void Draw()
        {
            if (!ImportedModels.Visible || !EnsureLoaded())
                return;
            if (!exploded)
                canister.Draw();
            for (int i = 0; i < boxes.Length; i++)
                boxes[i].Draw();
        }

        /// <summary>
        /// Рисует спрайт взрыва и искры (после всех непрозрачных объектов). right и up - оси камеры в мировых
        /// координатах: спрайт всегда повернут к наблюдателю.
        /// </summary>
        public void DrawEffects(float time, float[] right, float[] up)
        {
            if (!ImportedModels.Visible || !exploded)
                return;

            float age = time - explosionTime;
            int frame = fireball.FrameAt(age);
            if (frame < fireball.FrameCount)
            {
                SpriteAnimation.BeginBlend();
                // дым выше и крупнее огня, рисуется первым (обычное смешивание), поверх него огненный шар (сложение цветов)
                smoke.DrawFrame(frame, ex, ey + 2.4f, ez, 6.5f, 6.5f, right, up, 1f, false);
                fireball.DrawFrame(frame, ex, ey + 1.5f, ez, 5f, 5f, right, up, 1f, true);
                SpriteAnimation.EndBlend();
            }

            sparks.Calculate(time);
        }

        /// <summary>Освобождает звук.</summary>
        public void Shutdown()
        {
            if (explosionSound != null)
            {
                explosionSound.Dispose();
                explosionSound = null;
            }
        }
    }
}
