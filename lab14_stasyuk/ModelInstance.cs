using System;
using Tao.OpenGl;

namespace lab14_stasyuk
{
    /// <summary>
    /// Общие настройки импортированных моделей. Скрытые модели не рисуются и не мешают проходить.
    /// </summary>
    public static class ImportedModels
    {
        /// <summary>Показывать ли импортированные модели (переключается в меню Настройки).</summary>
        public static bool Visible = true;
    }

    /// <summary>
    /// Импортированная модель, размещенная в сцене: положение, поворот вокруг вертикальной оси и масштаб.
    /// Модель загружается при первом обращении (когда контекст OpenGL уже активен).
    /// Если модель твердая (Solid), игрок не может пройти сквозь ее габаритный параллелепипед.
    /// </summary>
    public class ModelInstance
    {
        public string FileName;
        public string TextureFolder;
        public float X, Y, Z;
        public float Yaw;
        public float Scale;
        public bool Solid = true;

        // true: положение X, Z задает центр габаритов модели, а Y - уровень земли (самая нижняя точка модели
        // ставится на высоту Y); так модели из игры, начало координат которых лежит где угодно, ставятся точно
        public bool Centered = false;

        private anModelLoader model = new anModelLoader();
        private bool triedToLoad = false;

        public ModelInstance(string fileName, string textureFolder, float x, float y, float z, float yaw, float scale)
        {
            FileName = fileName;
            TextureFolder = textureFolder;
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            Scale = scale;
        }

        public anModelLoader Model
        {
            get { return model; }
        }

        private bool EnsureLoaded()
        {
            if (!triedToLoad)
            {
                triedToLoad = true;
                model.LoadModel(FileName, TextureFolder);
            }
            return model.IsLoaded;
        }

        // центр габаритов модели на плане (в единицах модели)
        private float PivotX
        {
            get { return (model.MinX + model.MaxX) * 0.5f; }
        }

        private float PivotZ
        {
            get { return (model.MinZ + model.MaxZ) * 0.5f; }
        }

        /// <summary>
        /// Высота поверхности модели над точкой плана (worldX, worldZ). Используется для ландшафта
        /// (положение и масштаб учитываются, поворот - нет). false, если модель не загружена, скрыта или над точкой ее нет.
        /// </summary>
        public bool GetGroundHeight(float worldX, float worldZ, out float height)
        {
            height = 0f;
            if (!ImportedModels.Visible || !EnsureLoaded())
                return false;

            float h;
            if (!model.GetHeightAt((worldX - X) / Scale, (worldZ - Z) / Scale, out h))
                return false;
            height = Y + h * Scale;
            return true;
        }

        /// <summary>Модель загружена и не скрыта в меню (для ландшафта: можно ли рисовать его вместо плоской земли).</summary>
        public bool IsActive
        {
            get { return ImportedModels.Visible && EnsureLoaded(); }
        }

        /// <summary>Рисует модель на своем месте (если импортированные модели не скрыты).</summary>
        public void Draw()
        {
            if (!ImportedModels.Visible || !EnsureLoaded())
                return;

            Gl.glPushMatrix();
            Gl.glTranslatef(X, Y, Z);
            Gl.glRotatef(Yaw, 0f, 1f, 0f);
            Gl.glScalef(Scale, Scale, Scale);
            if (Centered)
                Gl.glTranslatef(-PivotX, -model.MinY, -PivotZ);
            model.DrawModel();
            Gl.glPopMatrix();
        }

        /// <summary>
        /// Попадает ли игрок (круг радиуса radius в точке (px, pz) на плане) в габаритный
        /// параллелепипед модели. Проверка выполняется в системе координат модели, поэтому
        /// повернутая модель блокирует проход точно, а не по описанному прямоугольнику.
        /// </summary>
        public bool Blocks(float px, float pz, float radius)
        {
            if (!Solid || !ImportedModels.Visible || !EnsureLoaded())
                return false;

            float dx = px - X;
            float dz = pz - Z;
            float a = Yaw * (float)Math.PI / 180f;
            float c = (float)Math.Cos(a);
            float s = (float)Math.Sin(a);

            // обратный поворот вокруг оси Y: переход из мировых координат в координаты модели
            float lx = (c * dx - s * dz) / Scale;
            float lz = (s * dx + c * dz) / Scale;
            if (Centered)
            {
                lx += PivotX;
                lz += PivotZ;
            }
            float r = radius / Scale;

            return lx > model.MinX - r && lx < model.MaxX + r &&
                   lz > model.MinZ - r && lz < model.MaxZ + r;
        }
    }
}
