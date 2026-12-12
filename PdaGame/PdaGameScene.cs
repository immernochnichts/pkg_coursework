using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Tao.OpenGl;
using Tao.FreeGlut;
using Tao.Platform.Windows;
using StalkerOutOfPrimitives.Gfx;

namespace PdaGame
{
    /// <summary>
    /// 2D сцена: мини-игра внутри КПК. На экране КПК показана карта Кордона (панорамирование и масштабирование),
    /// по ней перемещается иконка игрока, который стреляет в мутантов, наступающих волнами.
    /// Растровый редактор открывается поверх снимка текущего кадра этой сцены (см. RequestSnapshot).
    /// </summary>
    public class PdaGameScene
    {
        // ---------------------------------------------------------
        // РЕСУРСЫ И РАЗМЕТКА КПК
        // ---------------------------------------------------------

        // файлы текстур в папке Textures (расширение можно менять: dds, png, tga, jpg)
        private const string PdaTexture = "pda/ui_pda";
        private const string IconsTexture = "pda/ui_icons_map";
        private const string MapTexture = "pda/kordon_map";
        private const string PlayerTexture = "pda/player";
        private const string PointerTexture = "pda/player_pointer";

        // анимированный спрайт: атлас 256 x 64 пикселя, 16 кадров по 32 x 32 (8 столбцов, 2 строки)
        private const string SpriteTexture = "pda/pda_anims_03";
        private const float SpriteAtlasW = 256f;
        private const float SpriteAtlasH = 64f;
        private const float SpriteCell = 32f;
        private const int SpriteCols = 8;
        private const int SpriteFrames = 16;
        private const float SpriteFps = 12f;      // кадров в секунду
        private const float SpriteSize = 72f;     // размер на экране, пикселей
        private const float SpriteMargin = 8f;    // отступ от краев экрана КПК

        // размеры карты (в пикселях изображения; это же мировые координаты игры, Y направлена вверх)
        private const float MapW = 1024f;
        private const float MapH = 2048f;

        // прямоугольник, занимаемый корпусом КПК на изображении 1024 x 1024 (отсчет от левого верхнего угла)
        private const float FrameCx = 491.5f;
        private const float FrameCy = 348.5f;
        private const float FrameW = 826f;
        private const float FrameH = 573f;

        // экран КПК на этом же изображении
        private const float ScreenL = 100f;
        private const float ScreenR = 880f;
        private const float ScreenT = 79f;
        private const float ScreenB = 620f;

        // атлас иконок: 8 x 8 ячеек по 32 пикселя
        private const float AtlasCell = 32f;
        private const float AtlasSize = 256f;

        // ---------------------------------------------------------
        // ПАРАМЕТРЫ ИГРЫ
        // ---------------------------------------------------------
        private const float PlayerSpeed = 110f;
        private const float PlayerRadius = 9f;
        private const float PlayerIconSize = 24f;
        private const float BulletSpeed = 520f;
        private const float BulletRange = 420f;
        private const float BulletDamage = 14f;
        private const float FireInterval = 0.2f;
        private const int MagazineSize = 12;
        private const float ReloadTime = 1.1f;
        private const float AnomalyRadius = 40f;
        private const float MinIconSize = 18f;

        private class MonsterType
        {
            public string Name;
            public float Hp, Speed, Damage, Cooldown, Radius;
            public int Score;
            public float DropChance;
            public int Row, Col;

            public MonsterType(string name, float hp, float speed, float damage, float cooldown, float radius,
                int score, float dropChance, int row, int col)
            {
                Name = name; Hp = hp; Speed = speed; Damage = damage; Cooldown = cooldown; Radius = radius;
                Score = score; DropChance = dropChance; Row = row; Col = col;
            }
        }

        // иконки взяты из атласа (строка, столбец)
        private static readonly MonsterType Dog = new MonsterType("dog", 20f, 72f, 8f, 0.7f, 10f, 10, 0.20f, 1, 4);
        private static readonly MonsterType Boar = new MonsterType("boar", 60f, 46f, 15f, 1.0f, 12f, 25, 0.35f, 3, 5);
        private static readonly MonsterType Bloodsucker = new MonsterType("bloodsucker", 110f, 58f, 22f, 1.0f, 13f, 60, 0.60f, 1, 1);

        private class Monster
        {
            public MonsterType Type;
            public float X, Y, Hp, AttackCooldown, Hurt;
        }

        private class Bullet
        {
            public float X, Y, Dx, Dy, Travelled;
        }

        private class Neutral
        {
            public float X, Y, HomeX, HomeY, TargetX, TargetY, WaitTime;
        }

        private class Pickup
        {
            public float X, Y, Life;
            public bool IsAmmo;
        }

        private class Corpse
        {
            public float X, Y, Life;
        }

        // аномалии: центры в мировых координатах (Y вверх)
        private static readonly float[] AnomalyX = { 700f, 300f, 820f, 420f, 640f };
        private static readonly float[] AnomalyY = { 1718f, 1428f, 868f, 548f, 298f };

        // ---------------------------------------------------------
        // СОСТОЯНИЕ
        // ---------------------------------------------------------
        private SimpleOpenGlControl AnT;
        private Form ownerForm;
        private bool isOpen = false;
        private bool inputEnabled = true;
        private bool started = false;

        private Random rnd = new Random();
        private Stopwatch stopwatch = new Stopwatch();
        private long lastTicks = 0;

        // игрок
        private float px, py, hp, aimAngle;
        private int ammo, reserve;
        private float reloadTimer, fireCooldown, hurtFlash;
        private bool dead;

        // списки объектов
        private List<Monster> monsters = new List<Monster>();
        private List<Bullet> bullets = new List<Bullet>();
        private List<Neutral> neutrals = new List<Neutral>();
        private List<Pickup> pickups = new List<Pickup>();
        private List<Corpse> corpses = new List<Corpse>();

        // волны и счет
        private int wave, toSpawn, score;
        private static int best = 0;
        private float spawnTimer, waveBreak;
        private bool waitingNext;
        private string message = "";
        private float messageTime;

        // ввод
        private bool keyW, keyA, keyS, keyD, firing, panning;
        private float mouseX, mouseY, lastPanX, lastPanY;

        // камера на карте
        private float camX, camY, zoomK = 1.7f;
        private bool following = true;

        // разметка текущего кадра (в пикселях окна, Y вверх)
        private float scale, frameOx, frameOy, sx0, sy0, sx1, sy1, sw, sh, zBase, zoom;

        // снимок кадра для растрового редактора
        private bool snapshotRequested = false;

        /// <summary>Снимок готов (RGB, 3 байта на пиксель, строки снизу вверх).</summary>
        public bool SnapshotReady = false;
        public byte[] SnapshotData = null;
        public int SnapshotWidth = 0;
        public int SnapshotHeight = 0;

        public PdaGameScene(SimpleOpenGlControl openGlControl, Form owner)
        {
            AnT = openGlControl;
            ownerForm = owner;
        }

        public bool IsOpen
        {
            get { return isOpen; }
        }

        /// <summary>Игра принимает ввод и обновляется (false, пока открыто игровое меню).</summary>
        public bool InputEnabled
        {
            get { return inputEnabled; }
            set
            {
                inputEnabled = value;
                if (!value)
                {
                    keyW = keyA = keyS = keyD = false;
                    firing = false;
                    panning = false;
                }
            }
        }

        // ---------------------------------------------------------
        // ОТКРЫТИЕ И ЗАКРЫТИЕ
        // ---------------------------------------------------------

        public void Open()
        {
            if (isOpen)
                return;

            Gl.glClearColor(0.05f, 0.06f, 0.05f, 1.0f);
            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glDisable(Gl.GL_DEPTH_TEST);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);

            if (!started)
            {
                Reset();
                started = true;
            }

            AnT.MouseMove += new MouseEventHandler(AnT_MouseMove);
            AnT.MouseDown += new MouseEventHandler(AnT_MouseDown);
            AnT.MouseUp += new MouseEventHandler(AnT_MouseUp);
            AnT.MouseWheel += new MouseEventHandler(AnT_MouseWheel);
            ownerForm.KeyDown += new KeyEventHandler(Form_KeyDown);
            ownerForm.KeyUp += new KeyEventHandler(Form_KeyUp);

            stopwatch.Reset();
            stopwatch.Start();
            lastTicks = 0;
            isOpen = true;
        }

        public void Close()
        {
            if (!isOpen)
                return;

            AnT.MouseMove -= new MouseEventHandler(AnT_MouseMove);
            AnT.MouseDown -= new MouseEventHandler(AnT_MouseDown);
            AnT.MouseUp -= new MouseEventHandler(AnT_MouseUp);
            AnT.MouseWheel -= new MouseEventHandler(AnT_MouseWheel);
            ownerForm.KeyDown -= new KeyEventHandler(Form_KeyDown);
            ownerForm.KeyUp -= new KeyEventHandler(Form_KeyUp);

            InputEnabled = false;
            Gl.glDisable(Gl.GL_SCISSOR_TEST);
            Gl.glDisable(Gl.GL_TEXTURE_2D);
            Gl.glDisable(Gl.GL_BLEND);
            isOpen = false;
        }

        /// <summary>Запрашивает снимок текущего кадра: он будет сделан при ближайшей отрисовке.</summary>
        public void RequestSnapshot()
        {
            snapshotRequested = true;
            SnapshotReady = false;
        }

        public void ClearSnapshot()
        {
            SnapshotReady = false;
            SnapshotData = null;
        }

        // новая игра
        public void Reset()
        {
            px = 540f;
            py = 1070f;
            hp = 100f;
            ammo = MagazineSize;
            reserve = 60;
            reloadTimer = 0f;
            fireCooldown = 0f;
            hurtFlash = 0f;
            dead = false;
            score = 0;
            wave = 0;
            toSpawn = 0;
            waitingNext = false;
            monsters.Clear();
            bullets.Clear();
            pickups.Clear();
            corpses.Clear();

            neutrals.Clear();
            float[] nx = { 470f, 610f, 520f };
            float[] ny = { 1030f, 1110f, 1180f };
            for (int i = 0; i < nx.Length; i++)
            {
                Neutral n = new Neutral();
                n.X = n.HomeX = n.TargetX = nx[i];
                n.Y = n.HomeY = n.TargetY = ny[i];
                n.WaitTime = (float)rnd.NextDouble() * 2f;
                neutrals.Add(n);
            }

            camX = px;
            camY = py;
            following = true;
            StartWave();
        }

        // ---------------------------------------------------------
        // ВВОД
        // ---------------------------------------------------------

        private void Form_KeyDown(object sender, KeyEventArgs e)
        {
            if (!isOpen || !inputEnabled)
                return;

            switch (e.KeyCode)
            {
                case Keys.W: keyW = true; break;
                case Keys.A: keyA = true; break;
                case Keys.S: keyS = true; break;
                case Keys.D: keyD = true; break;
                case Keys.R:
                    if (dead)
                        Reset();
                    else
                        StartReload();
                    break;
                case Keys.C:
                    following = true;
                    break;
            }
        }

        private void Form_KeyUp(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.W: keyW = false; break;
                case Keys.A: keyA = false; break;
                case Keys.S: keyS = false; break;
                case Keys.D: keyD = false; break;
            }
        }

        private void AnT_MouseMove(object sender, MouseEventArgs e)
        {
            float x = e.X;
            float y = AnT.Height - e.Y;
            if (panning && inputEnabled)
            {
                // карта сдвигается вслед за мышью
                camX -= (x - lastPanX) / zoom;
                camY -= (y - lastPanY) / zoom;
                following = false;
            }
            lastPanX = x;
            lastPanY = y;
            mouseX = x;
            mouseY = y;
        }

        private void AnT_MouseDown(object sender, MouseEventArgs e)
        {
            if (!inputEnabled)
                return;
            mouseX = e.X;
            mouseY = AnT.Height - e.Y;
            if (e.Button == MouseButtons.Left)
                firing = true;
            else if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle)
            {
                panning = true;
                lastPanX = mouseX;
                lastPanY = mouseY;
            }
        }

        private void AnT_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                firing = false;
            else if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle)
                panning = false;
        }

        // колесо мыши: масштаб карты; точка под курсором остается на месте (если камера не следует за игроком)
        private void AnT_MouseWheel(object sender, MouseEventArgs e)
        {
            if (!inputEnabled)
                return;

            ComputeLayout();
            float beforeX, beforeY;
            ScreenToWorld(e.X, AnT.Height - e.Y, out beforeX, out beforeY);

            zoomK *= (float)Math.Pow(1.15, e.Delta / 120.0);
            ComputeLayout();

            if (!following)
            {
                float afterX, afterY;
                ScreenToWorld(e.X, AnT.Height - e.Y, out afterX, out afterY);
                camX += beforeX - afterX;
                camY += beforeY - afterY;
            }
        }

        // ---------------------------------------------------------
        // РАЗМЕТКА И ПРЕОБРАЗОВАНИЕ КООРДИНАТ
        // ---------------------------------------------------------

        // положение КПК в окне, область экрана, масштаб карты и допустимое положение камеры
        private void ComputeLayout()
        {
            float w = AnT.Width;
            float h = AnT.Height;
            scale = Math.Min(w / (FrameW + 34f), h / (FrameH + 27f));
            frameOx = w / 2f - FrameCx * scale;
            frameOy = h / 2f + FrameCy * scale;

            sx0 = frameOx + ScreenL * scale;
            sx1 = frameOx + ScreenR * scale;
            sy1 = frameOy - ScreenT * scale;
            sy0 = frameOy - ScreenB * scale;
            sw = sx1 - sx0;
            sh = sy1 - sy0;

            // при минимальном масштабе карта целиком заполняет экран КПК
            zBase = Math.Max(sw / MapW, sh / MapH);
            if (zoomK < 1f)
                zoomK = 1f;
            if (zoomK > 6f)
                zoomK = 6f;
            zoom = zBase * zoomK;

            float hw = sw / (2f * zoom);
            float hh = sh / (2f * zoom);
            if (camX < hw) camX = hw;
            if (camX > MapW - hw) camX = MapW - hw;
            if (camY < hh) camY = hh;
            if (camY > MapH - hh) camY = MapH - hh;
        }

        private float WorldToScreenX(float wx) { return sx0 + sw / 2f + (wx - camX) * zoom; }
        private float WorldToScreenY(float wy) { return sy0 + sh / 2f + (wy - camY) * zoom; }

        private void ScreenToWorld(float x, float y, out float wx, out float wy)
        {
            wx = camX + (x - sx0 - sw / 2f) / zoom;
            wy = camY + (y - sy0 - sh / 2f) / zoom;
        }

        // ---------------------------------------------------------
        // ИГРОВАЯ ЛОГИКА
        // ---------------------------------------------------------

        private void StartWave()
        {
            wave++;
            toSpawn = 4 + 2 * wave;
            spawnTimer = 0f;
            waitingNext = false;
            SetMessage("WAVE " + wave, 2.5f);
        }

        private void SetMessage(string text, float time)
        {
            message = text;
            messageTime = time;
        }

        private MonsterType PickType()
        {
            int roll = rnd.Next(100);
            if (wave <= 1)
                return Dog;
            if (wave == 2)
                return roll < 70 ? Dog : Boar;
            if (wave < 5)
                return roll < 50 ? Dog : (roll < 80 ? Boar : Bloodsucker);
            return roll < 30 ? Dog : (roll < 60 ? Boar : Bloodsucker);
        }

        private bool InAnomaly(float x, float y, float extra)
        {
            for (int i = 0; i < AnomalyX.Length; i++)
            {
                float dx = x - AnomalyX[i];
                float dy = y - AnomalyY[i];
                float r = AnomalyRadius + extra;
                if (dx * dx + dy * dy < r * r)
                    return true;
            }
            return false;
        }

        // мутанты появляются на расстоянии 260 - 360 от игрока, но не в аномалии и не слишком близко
        private void SpawnMonster()
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                double a = rnd.NextDouble() * Math.PI * 2.0;
                float d = 260f + (float)rnd.NextDouble() * 100f;
                float x = px + (float)Math.Cos(a) * d;
                float y = py + (float)Math.Sin(a) * d;
                x = Math.Max(20f, Math.Min(MapW - 20f, x));
                y = Math.Max(20f, Math.Min(MapH - 20f, y));
                float ddx = x - px;
                float ddy = y - py;
                if (ddx * ddx + ddy * ddy < 200f * 200f || InAnomaly(x, y, 10f))
                    continue;

                Monster m = new Monster();
                m.Type = PickType();
                m.X = x;
                m.Y = y;
                m.Hp = m.Type.Hp;
                m.AttackCooldown = 0f;
                monsters.Add(m);
                return;
            }
        }

        private void StartReload()
        {
            if (reloadTimer <= 0f && ammo < MagazineSize && reserve > 0)
                reloadTimer = ReloadTime;
        }

        private static bool SegmentHitsCircle(float x0, float y0, float x1, float y1, float cx, float cy, float r)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            float len2 = dx * dx + dy * dy;
            float t = 0f;
            if (len2 > 1e-6f)
            {
                t = ((cx - x0) * dx + (cy - y0) * dy) / len2;
                if (t < 0f) t = 0f;
                if (t > 1f) t = 1f;
            }
            float qx = x0 + dx * t - cx;
            float qy = y0 + dy * t - cy;
            return qx * qx + qy * qy <= r * r;
        }

        private void Update(float dt)
        {
            if (hurtFlash > 0f) hurtFlash -= dt;
            if (messageTime > 0f) messageTime -= dt;

            // прицел: игрок смотрит на курсор
            float mx, my;
            ScreenToWorld(mouseX, mouseY, out mx, out my);
            aimAngle = (float)Math.Atan2(my - py, mx - px);

            if (!dead)
            {
                UpdatePlayer(dt);
                UpdateWaves(dt);
            }

            UpdateMonsters(dt);
            UpdateBullets(dt);
            UpdateNeutrals(dt);

            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                pickups[i].Life -= dt;
                if (pickups[i].Life <= 0f)
                    pickups.RemoveAt(i);
            }
            for (int i = corpses.Count - 1; i >= 0; i--)
            {
                corpses[i].Life -= dt;
                if (corpses[i].Life <= 0f)
                    corpses.RemoveAt(i);
            }

            // камера
            if (following)
            {
                float k = Math.Min(1f, 8f * dt);
                camX += (px - camX) * k;
                camY += (py - camY) * k;
            }
        }

        private void UpdatePlayer(float dt)
        {
            float dx = 0f, dy = 0f;
            if (keyW) dy += 1f;
            if (keyS) dy -= 1f;
            if (keyD) dx += 1f;
            if (keyA) dx -= 1f;
            if (dx != 0f || dy != 0f)
            {
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                px += dx / len * PlayerSpeed * dt;
                py += dy / len * PlayerSpeed * dt;
                px = Math.Max(12f, Math.Min(MapW - 12f, px));
                py = Math.Max(12f, Math.Min(MapH - 12f, py));
            }

            // аномалия
            if (InAnomaly(px, py, 0f))
            {
                hp -= 18f * dt;
                hurtFlash = 0.15f;
            }

            // перезарядка и стрельба
            if (reloadTimer > 0f)
            {
                reloadTimer -= dt;
                if (reloadTimer <= 0f)
                {
                    int take = Math.Min(MagazineSize - ammo, reserve);
                    ammo += take;
                    reserve -= take;
                }
            }
            if (fireCooldown > 0f)
                fireCooldown -= dt;

            if (firing && fireCooldown <= 0f && reloadTimer <= 0f)
            {
                if (ammo > 0)
                {
                    Bullet b = new Bullet();
                    b.Dx = (float)Math.Cos(aimAngle);
                    b.Dy = (float)Math.Sin(aimAngle);
                    b.X = px + b.Dx * 14f;
                    b.Y = py + b.Dy * 14f;
                    bullets.Add(b);
                    ammo--;
                    fireCooldown = FireInterval;
                }
                else
                    StartReload();
            }
            if (ammo == 0 && reserve > 0 && reloadTimer <= 0f)
                StartReload();

            // подбор предметов
            for (int i = pickups.Count - 1; i >= 0; i--)
            {
                float ddx = pickups[i].X - px;
                float ddy = pickups[i].Y - py;
                if (ddx * ddx + ddy * ddy < 20f * 20f)
                {
                    if (pickups[i].IsAmmo)
                    {
                        reserve += 24;
                        SetMessage("+24 ammo", 1.2f);
                    }
                    else
                    {
                        hp = Math.Min(100f, hp + 30f);
                        SetMessage("+30 HP", 1.2f);
                    }
                    pickups.RemoveAt(i);
                }
            }

            if (hp <= 0f)
            {
                hp = 0f;
                dead = true;
                firing = false;
                if (score > best)
                    best = score;
            }
        }

        private void UpdateWaves(float dt)
        {
            if (toSpawn > 0)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    SpawnMonster();
                    toSpawn--;
                    spawnTimer = 0.5f;
                }
            }
            else if (monsters.Count == 0)
            {
                if (!waitingNext)
                {
                    waitingNext = true;
                    waveBreak = 3f;
                    hp = Math.Min(100f, hp + 10f);
                    reserve += 20;
                    SetMessage("WAVE CLEARED   +10 HP   +20 ammo", 2.5f);
                }
                else
                {
                    waveBreak -= dt;
                    if (waveBreak <= 0f)
                        StartWave();
                }
            }
        }

        private void UpdateMonsters(float dt)
        {
            for (int i = monsters.Count - 1; i >= 0; i--)
            {
                Monster m = monsters[i];
                if (m.Hurt > 0f) m.Hurt -= dt;
                if (m.AttackCooldown > 0f) m.AttackCooldown -= dt;

                // аномалия поражает и мутантов
                if (InAnomaly(m.X, m.Y, 0f))
                {
                    m.Hp -= 25f * dt;
                    m.Hurt = 0.15f;
                    if (m.Hp <= 0f)
                    {
                        corpses.Add(MakeCorpse(m.X, m.Y));
                        monsters.RemoveAt(i);
                        continue;
                    }
                }

                // движение к игроку
                float dx = px - m.X;
                float dy = py - m.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float reach = PlayerRadius + m.Type.Radius;
                if (!dead && dist > reach * 0.8f && dist > 0.001f)
                {
                    m.X += dx / dist * m.Type.Speed * dt;
                    m.Y += dy / dist * m.Type.Speed * dt;
                }

                // мутанты не сливаются друг с другом
                for (int j = 0; j < monsters.Count; j++)
                {
                    if (j == i)
                        continue;
                    Monster o = monsters[j];
                    float ox = m.X - o.X;
                    float oy = m.Y - o.Y;
                    float od = (float)Math.Sqrt(ox * ox + oy * oy);
                    float min = m.Type.Radius + o.Type.Radius;
                    if (od < min && od > 0.001f)
                    {
                        float push = (min - od) * 0.5f;
                        m.X += ox / od * push;
                        m.Y += oy / od * push;
                    }
                }

                // атака
                if (!dead && dist < reach + 2f && m.AttackCooldown <= 0f)
                {
                    hp -= m.Type.Damage;
                    m.AttackCooldown = m.Type.Cooldown;
                    hurtFlash = 0.35f;
                }
            }
        }

        private Corpse MakeCorpse(float x, float y)
        {
            Corpse c = new Corpse();
            c.X = x;
            c.Y = y;
            c.Life = 2.5f;
            return c;
        }

        private void UpdateBullets(float dt)
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                Bullet b = bullets[i];
                float step = BulletSpeed * dt;
                float nx = b.X + b.Dx * step;
                float ny = b.Y + b.Dy * step;
                bool remove = false;

                // попадание в мутанта (проверяется весь отрезок, пройденный за кадр)
                for (int j = monsters.Count - 1; j >= 0 && !remove; j--)
                {
                    Monster m = monsters[j];
                    if (SegmentHitsCircle(b.X, b.Y, nx, ny, m.X, m.Y, m.Type.Radius + 2f))
                    {
                        m.Hp -= BulletDamage;
                        m.Hurt = 0.15f;
                        remove = true;
                        if (m.Hp <= 0f)
                            KillMonster(j);
                    }
                }

                // попадание в нейтрального сталкера
                for (int j = 0; j < neutrals.Count && !remove; j++)
                {
                    if (SegmentHitsCircle(b.X, b.Y, nx, ny, neutrals[j].X, neutrals[j].Y, 10f))
                    {
                        remove = true;
                        score = Math.Max(0, score - 15);
                        SetMessage("DO NOT SHOOT STALKERS!   -15", 1.5f);
                    }
                }

                b.X = nx;
                b.Y = ny;
                b.Travelled += step;
                if (remove || b.Travelled > BulletRange || nx < 0f || ny < 0f || nx > MapW || ny > MapH)
                    bullets.RemoveAt(i);
            }
        }

        private void KillMonster(int index)
        {
            Monster m = monsters[index];
            score += m.Type.Score;
            if (score > best)
                best = score;
            corpses.Add(MakeCorpse(m.X, m.Y));

            if (rnd.NextDouble() < m.Type.DropChance)
            {
                Pickup p = new Pickup();
                p.X = m.X;
                p.Y = m.Y;
                p.Life = 20f;
                p.IsAmmo = rnd.Next(2) == 0;
                pickups.Add(p);
            }
            monsters.RemoveAt(index);
        }

        // нейтральные сталкеры бродят около своей стоянки
        private void UpdateNeutrals(float dt)
        {
            for (int i = 0; i < neutrals.Count; i++)
            {
                Neutral n = neutrals[i];
                float dx = n.TargetX - n.X;
                float dy = n.TargetY - n.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist < 3f)
                {
                    n.WaitTime -= dt;
                    if (n.WaitTime <= 0f)
                    {
                        n.TargetX = n.HomeX + ((float)rnd.NextDouble() - 0.5f) * 160f;
                        n.TargetY = n.HomeY + ((float)rnd.NextDouble() - 0.5f) * 160f;
                        n.WaitTime = 1f + (float)rnd.NextDouble() * 3f;
                    }
                }
                else
                {
                    n.X += dx / dist * 22f * dt;
                    n.Y += dy / dist * 22f * dt;
                }
            }
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        public void Render()
        {
            if (!isOpen)
                return;

            long now = stopwatch.ElapsedTicks;
            float dt = (float)(now - lastTicks) / (float)Stopwatch.Frequency;
            lastTicks = now;
            if (dt > 0.05f)
                dt = 0.05f;

            ComputeLayout();
            if (inputEnabled)
                Update(dt);
            ComputeLayout();

            int w = AnT.Width;
            int h = AnT.Height;
            Gl.glViewport(0, 0, w, h);
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glLoadIdentity();
            Gl.glOrtho(0.0, w, 0.0, h, -1.0, 1.0);
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glLoadIdentity();

            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glDisable(Gl.GL_DEPTH_TEST);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glClear(Gl.GL_COLOR_BUFFER_BIT | Gl.GL_DEPTH_BUFFER_BIT);

            // корпус КПК
            Texture pda = TextureManager.Get(PdaTexture, true);
            Gl.glColor4f(1f, 1f, 1f, 1f);
            Bind(pda);
            DrawTexturedQuad(frameOx, frameOy - 1024f * scale, frameOx + 1024f * scale, frameOy, 0f, 0f, 1f, 1f);

            // содержимое экрана: рисование ограничено прямоугольником экрана
            Gl.glEnable(Gl.GL_SCISSOR_TEST);
            Gl.glScissor((int)Math.Floor(sx0), (int)Math.Floor(sy0), (int)Math.Ceiling(sw), (int)Math.Ceiling(sh));
            DrawMap();
            DrawWorld();

            // блики и царапины стекла из изображения КПК накладываются на карту
            Gl.glBlendFunc(Gl.GL_ONE, Gl.GL_ONE);
            Gl.glColor4f(0.6f, 0.6f, 0.6f, 1f);
            Bind(pda);
            DrawTexturedQuad(frameOx, frameOy - 1024f * scale, frameOx + 1024f * scale, frameOy, 0f, 0f, 1f, 1f);
            Unbind();
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, Gl.GL_ONE_MINUS_SRC_ALPHA);

            DrawHud();
            Gl.glDisable(Gl.GL_SCISSOR_TEST);

            if (snapshotRequested)
                TakeSnapshot(w, h);

            Gl.glFlush();
            AnT.Invalidate();
        }

        // считывание кадра из буфера цвета
        private void TakeSnapshot(int w, int h)
        {
            byte[] data = new byte[w * h * 3];
            GCHandle handle = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                Gl.glPixelStorei(Gl.GL_PACK_ALIGNMENT, 1);
                Gl.glReadPixels(0, 0, w, h, Gl.GL_RGB, Gl.GL_UNSIGNED_BYTE, handle.AddrOfPinnedObject());
            }
            finally
            {
                handle.Free();
            }
            SnapshotData = data;
            SnapshotWidth = w;
            SnapshotHeight = h;
            SnapshotReady = true;
            snapshotRequested = false;
        }

        private void Bind(Texture t)
        {
            Gl.glEnable(Gl.GL_TEXTURE_2D);
            Gl.glBindTexture(Gl.GL_TEXTURE_2D, t.Id);
            Gl.glTexEnvi(Gl.GL_TEXTURE_ENV, Gl.GL_TEXTURE_ENV_MODE, Gl.GL_MODULATE);
        }

        private void Unbind()
        {
            Gl.glDisable(Gl.GL_TEXTURE_2D);
        }

        private void DrawTexturedQuad(float x0, float y0, float x1, float y1, float u0, float v0, float u1, float v1)
        {
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glTexCoord2f(u0, v0); Gl.glVertex2f(x0, y0);
            Gl.glTexCoord2f(u1, v0); Gl.glVertex2f(x1, y0);
            Gl.glTexCoord2f(u1, v1); Gl.glVertex2f(x1, y1);
            Gl.glTexCoord2f(u0, v1); Gl.glVertex2f(x0, y1);
            Gl.glEnd();
        }

        private void DrawRect(float x0, float y0, float x1, float y1)
        {
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glVertex2f(x0, y0);
            Gl.glVertex2f(x1, y0);
            Gl.glVertex2f(x1, y1);
            Gl.glVertex2f(x0, y1);
            Gl.glEnd();
        }

        // карта с небольшим зеленоватым оттенком, как на экране КПК
        private void DrawMap()
        {
            Texture map = TextureManager.Get(MapTexture, true);
            Gl.glColor4f(0.88f, 1f, 0.88f, 1f);
            Bind(map);
            DrawTexturedQuad(WorldToScreenX(0f), WorldToScreenY(0f), WorldToScreenX(MapW), WorldToScreenY(MapH), 0f, 0f, 1f, 1f);
            Unbind();
        }

        // иконка из атласа: ячейка (row, col), размер в мировых единицах (на экране не меньше MinIconSize)
        private void DrawIcon(float wx, float wy, float worldSize, float angleDeg, int row, int col,
            float r, float g, float b, float a)
        {
            float x = WorldToScreenX(wx);
            float y = WorldToScreenY(wy);
            float size = Math.Max(worldSize * zoom, MinIconSize);
            if (x < sx0 - size || x > sx1 + size || y < sy0 - size || y > sy1 + size)
                return;

            float u0 = (col * AtlasCell + 0.5f) / AtlasSize;
            float u1 = ((col + 1) * AtlasCell - 0.5f) / AtlasSize;
            float vTop = 1f - (row * AtlasCell + 0.5f) / AtlasSize;
            float vBottom = 1f - ((row + 1) * AtlasCell - 0.5f) / AtlasSize;

            Gl.glColor4f(r, g, b, a);
            Gl.glPushMatrix();
            Gl.glTranslatef(x, y, 0f);
            Gl.glRotatef(angleDeg, 0f, 0f, 1f);
            float hs = size / 2f;
            DrawTexturedQuad(-hs, -hs, hs, hs, u0, vBottom, u1, vTop);
            Gl.glPopMatrix();
        }

        private void DrawWorld()
        {
            Texture icons = TextureManager.Get(IconsTexture, true);
            Bind(icons);

            // аномалии пульсируют
            float pulse = 0.65f + 0.25f * (float)Math.Sin(stopwatch.ElapsedMilliseconds / 250.0);
            for (int i = 0; i < AnomalyX.Length; i++)
                DrawIcon(AnomalyX[i], AnomalyY[i], AnomalyRadius * 2.2f, 0f, 6, 5, 1f, 1f, 1f, pulse);

            for (int i = 0; i < pickups.Count; i++)
            {
                Pickup p = pickups[i];
                // в последние секунды предмет мигает
                float alpha = p.Life < 4f ? (((int)(p.Life * 6f)) % 2 == 0 ? 1f : 0.35f) : 1f;
                if (p.IsAmmo)
                    DrawIcon(p.X, p.Y, 20f, 0f, 4, 6, 1f, 1f, 1f, alpha);
                else
                    DrawIcon(p.X, p.Y, 20f, 0f, 4, 2, 1f, 1f, 1f, alpha);
            }

            for (int i = 0; i < corpses.Count; i++)
                DrawIcon(corpses[i].X, corpses[i].Y, 22f, 0f, 1, 6, 1f, 1f, 1f, Math.Min(1f, corpses[i].Life / 1.2f));

            for (int i = 0; i < neutrals.Count; i++)
                DrawIcon(neutrals[i].X, neutrals[i].Y, 24f, 0f, 7, 0, 1f, 1f, 1f, 1f);

            for (int i = 0; i < monsters.Count; i++)
            {
                Monster m = monsters[i];
                float g = m.Hurt > 0f ? 0.4f : 1f;
                DrawIcon(m.X, m.Y, m.Type.Radius * 2.4f, 0f, m.Type.Row, m.Type.Col, 1f, g, g, 1f);
            }
            Unbind();

            // полоски здоровья раненых мутантов
            for (int i = 0; i < monsters.Count; i++)
            {
                Monster m = monsters[i];
                if (m.Hp >= m.Type.Hp)
                    continue;
                float x = WorldToScreenX(m.X);
                float y = WorldToScreenY(m.Y) + Math.Max(m.Type.Radius * 1.2f * zoom, MinIconSize / 2f) + 3f;
                float half = Math.Max(m.Type.Radius * zoom, 9f);
                float frac = m.Hp / m.Type.Hp;
                Gl.glColor4f(0f, 0f, 0f, 0.7f);
                DrawRect(x - half - 1f, y - 1f, x + half + 1f, y + 4f);
                Gl.glColor4f(0.85f * (1f - frac) + 0.1f, 0.8f * frac + 0.1f, 0.1f, 1f);
                DrawRect(x - half, y, x - half + 2f * half * frac, y + 3f);
            }

            // пули: короткие трассеры
            Gl.glLineWidth(2f);
            Gl.glColor4f(1f, 0.9f, 0.4f, 1f);
            Gl.glBegin(Gl.GL_LINES);
            for (int i = 0; i < bullets.Count; i++)
            {
                Bullet b = bullets[i];
                float x = WorldToScreenX(b.X);
                float y = WorldToScreenY(b.Y);
                float len = Math.Max(10f, 14f * zoom);
                Gl.glVertex2f(x, y);
                Gl.glVertex2f(x - b.Dx * len, y - b.Dy * len);
            }
            Gl.glEnd();
            Gl.glLineWidth(1f);

            // игрок: круг с силуэтом неподвижен, к курсору поворачивается только треугольник-указатель
            if (!dead)
            {
                Texture player = TextureManager.Get(PlayerTexture, true);
                float x = WorldToScreenX(px);
                float y = WorldToScreenY(py);
                float size = Math.Max(PlayerIconSize * 1.3f * zoom, MinIconSize * 1.3f);

                Bind(player);
                Gl.glColor4f(1f, 1f, 1f, 1f);
                DrawTexturedQuad(x - size / 2f, y - size / 2f, x + size / 2f, y + size / 2f, 0f, 0f, 1f, 1f);
                Unbind();

                // указатель: отдельная текстура вдвое больше круга (круг в ее центре), вершина направлена вдоль +X
                Texture pointer = TextureManager.Get(PointerTexture, true);
                Bind(pointer);
                Gl.glPushMatrix();
                Gl.glTranslatef(x, y, 0f);
                Gl.glRotatef(aimAngle * 180f / (float)Math.PI, 0f, 0f, 1f);
                Gl.glColor4f(1f, 1f, 1f, 1f);
                DrawTexturedQuad(-size, -size, size, size, 0f, 0f, 1f, 1f);
                Gl.glPopMatrix();
                Unbind();
            }
        }

        // ---------------------------------------------------------
        // ИНТЕРФЕЙС ПОВЕРХ КАРТЫ
        // ---------------------------------------------------------

        private void DrawText(float x, float y, string s, IntPtr font)
        {
            Gl.glRasterPos2f(x, y);
            foreach (char c in s)
                Glut.glutBitmapCharacter(font, c);
        }

        private void DrawCenteredText(float y, string s)
        {
            float x = (sx0 + sx1) / 2f - s.Length * 4.5f;
            DrawText(x, y, s, Glut.GLUT_BITMAP_9_BY_15);
        }

        // Анимированный спрайт в правом верхнем углу экрана КПК (под верхней строкой состояния).
        // Кадры лежат в атласе в порядке слева направо и сверху вниз; номер кадра вычисляется по времени,
        // после последнего кадра воспроизведение начинается заново (циклическая анимация).
        private void DrawAnimatedSprite()
        {
            Texture atlas = TextureManager.Get(SpriteTexture, true);

            int frame = (int)(stopwatch.Elapsed.TotalSeconds * SpriteFps) % SpriteFrames;
            int col = frame % SpriteCols;
            int row = frame / SpriteCols;

            // текстурные координаты кадра; отступ в полпикселя исключает захват соседних кадров
            float u0 = (col * SpriteCell + 0.5f) / SpriteAtlasW;
            float u1 = ((col + 1) * SpriteCell - 0.5f) / SpriteAtlasW;
            float vTop = 1f - (row * SpriteCell + 0.5f) / SpriteAtlasH;
            float vBottom = 1f - ((row + 1) * SpriteCell - 0.5f) / SpriteAtlasH;

            float x1 = sx1 - SpriteMargin;
            float x0 = x1 - SpriteSize;
            float y1 = sy1 - 26f - SpriteMargin;
            float y0 = y1 - SpriteSize;

            Gl.glColor4f(1f, 1f, 1f, 1f);
            Bind(atlas);
            DrawTexturedQuad(x0, y0, x1, y1, u0, vBottom, u1, vTop);
            Unbind();
        }

        private void DrawHud()
        {
            // красная вспышка при получении урона
            if (hurtFlash > 0f)
            {
                Gl.glColor4f(0.8f, 0f, 0f, Math.Min(0.35f, hurtFlash));
                DrawRect(sx0, sy0, sx1, sy1);
            }

            // верхняя строка: здоровье, патроны, волна, счет
            Gl.glColor4f(0f, 0f, 0f, 0.55f);
            DrawRect(sx0, sy1 - 26f, sx1, sy1);
            float frac = Math.Max(0f, Math.Min(1f, hp / 100f));
            Gl.glColor4f(1f - frac, frac, 0.1f, 0.9f);
            DrawRect(sx0, sy1 - 28f, sx0 + sw * frac, sy1 - 25f);

            string reload = reloadTimer > 0f ? " (reloading)" : "";
            string top = string.Format(CultureInfo.InvariantCulture,
                "HP {0}   AMMO {1}/{2}{3}   WAVE {4}   SCORE {5}   BEST {6}",
                (int)Math.Ceiling(hp), ammo, reserve, reload, wave, score, best);
            Gl.glColor4f(0.85f, 1f, 0.8f, 1f);
            DrawText(sx0 + 8f, sy1 - 18f, top, Glut.GLUT_BITMAP_8_BY_13);

            // нижняя строка с подсказкой
            Gl.glColor4f(0f, 0f, 0f, 0.55f);
            DrawRect(sx0, sy0, sx1, sy0 + 20f);
            Gl.glColor4f(0.75f, 0.85f, 0.7f, 1f);
            DrawText(sx0 + 8f, sy0 + 6f,
                "WASD move  LMB fire  R reload  RMB drag pan  wheel zoom  C follow  Esc menu",
                Glut.GLUT_BITMAP_8_BY_13);

            // сообщение о событиях игры
            if (messageTime > 0f && !dead)
            {
                Gl.glColor4f(1f, 0.9f, 0.5f, Math.Min(1f, messageTime));
                DrawCenteredText(sy1 - 60f, message);
            }

            // анимированный спрайт в правом верхнем углу экрана
            DrawAnimatedSprite();

            // перекрестие у курсора
            Texture icons = TextureManager.Get(IconsTexture, true);
            Bind(icons);
            float cs = 22f;
            float u0 = (2 * AtlasCell + 0.5f) / AtlasSize;
            float u1 = (3 * AtlasCell - 0.5f) / AtlasSize;
            float vTop = 1f - (7 * AtlasCell + 0.5f) / AtlasSize;
            float vBottom = 1f - (8 * AtlasCell - 0.5f) / AtlasSize;
            Gl.glColor4f(1f, 1f, 1f, 0.9f);
            DrawTexturedQuad(mouseX - cs / 2f, mouseY - cs / 2f, mouseX + cs / 2f, mouseY + cs / 2f, u0, vBottom, u1, vTop);

            // смерть игрока: значок SOS и итог
            if (dead)
            {
                Unbind();
                Gl.glColor4f(0f, 0f, 0f, 0.55f);
                DrawRect(sx0, sy0, sx1, sy1);
                Bind(icons);
                float su0 = (7 * AtlasCell + 0.5f) / AtlasSize;
                float su1 = (8 * AtlasCell - 0.5f) / AtlasSize;
                float svTop = 1f - (2 * AtlasCell + 0.5f) / AtlasSize;
                float svBottom = 1f - (3 * AtlasCell - 0.5f) / AtlasSize;
                float cx = (sx0 + sx1) / 2f;
                float cy = (sy0 + sy1) / 2f + 50f;
                Gl.glColor4f(1f, 1f, 1f, 1f);
                DrawTexturedQuad(cx - 48f, cy - 48f, cx + 48f, cy + 48f, su0, svBottom, su1, svTop);
                Unbind();
                Gl.glColor4f(1f, 0.85f, 0.6f, 1f);
                DrawCenteredText(cy - 75f, "YOU DIED   score " + score + "   best " + best);
                DrawCenteredText(cy - 98f, "press R to restart");
            }
            Unbind();
        }
    }
}
