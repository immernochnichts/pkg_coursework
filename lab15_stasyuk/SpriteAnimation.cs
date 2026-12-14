using System;
using Tao.OpenGl;
using StalkerOutOfPrimitives.Gfx;

namespace lab15_stasyuk
{
    /// <summary>
    /// Анимированный спрайт на основе атласа: кадры анимации лежат в одной текстуре в виде сетки
    /// (по строкам слева направо, сверху вниз). Кадр рисуется прямоугольником, повернутым к камере.
    /// Рисовать нужно между вызовами BeginBlend и EndBlend после всех непрозрачных объектов.
    /// </summary>
    public class SpriteAnimation
    {
        public readonly string TextureName;
        public readonly int Columns;
        public readonly int Rows;
        public readonly int FrameCount;
        public readonly float FramesPerSecond;

        public SpriteAnimation(string textureName, int columns, int rows, int frameCount, float framesPerSecond)
        {
            TextureName = textureName;
            Columns = columns;
            Rows = rows;
            FrameCount = frameCount;
            FramesPerSecond = framesPerSecond;
        }

        /// <summary>Длительность одного прохода анимации (с).</summary>
        public float Duration
        {
            get { return FrameCount / FramesPerSecond; }
        }

        /// <summary>Номер кадра через age секунд после начала (без зацикливания).</summary>
        public int FrameAt(float age)
        {
            return (int)(age * FramesPerSecond);
        }

        /// <summary>Подготовка к рисованию прозрачных спрайтов: без освещения, со смешиванием, без записи глубины.</summary>
        public static void BeginBlend()
        {
            Gl.glDisable(Gl.GL_LIGHTING);
            Gl.glEnable(Gl.GL_BLEND);
            Gl.glDepthMask(Gl.GL_FALSE);
        }

        public static void EndBlend()
        {
            Textured.End();
            Gl.glDepthMask(Gl.GL_TRUE);
            Gl.glDisable(Gl.GL_BLEND);
            Gl.glEnable(Gl.GL_LIGHTING);
            Gl.glColor4f(1f, 1f, 1f, 1f);
        }

        /// <summary>
        /// Рисует кадр с центром в точке (cx, cy, cz). Векторы right и up задают плоскость прямоугольника
        /// (для поворота к камере это оси камеры). additive - цвета складываются (огонь), иначе обычное смешивание (дым).
        /// </summary>
        public void DrawFrame(int frame, float cx, float cy, float cz, float width, float height,
            float[] right, float[] up, float alpha, bool additive)
        {
            if (!TextureManager.Enabled)
                return;
            if (frame < 0)
                frame = 0;
            if (frame >= FrameCount)
                frame = FrameCount - 1;

            // зажим по краям текстуры: кадры атласа не должны подмешивать соседние
            Texture tex = TextureManager.Get(TextureName, true);
            Textured.Begin(tex);
            Gl.glBlendFunc(Gl.GL_SRC_ALPHA, additive ? Gl.GL_ONE : Gl.GL_ONE_MINUS_SRC_ALPHA);
            Gl.glColor4f(1f, 1f, 1f, alpha);

            // текстурные координаты кадра (изображение загружается снизу вверх, поэтому строка 0 - верхняя)
            int col = frame % Columns;
            int row = frame / Columns;
            float eps = 0.5f / 1024f;
            float u0 = (float)col / Columns + eps;
            float u1 = (float)(col + 1) / Columns - eps;
            float vTop = 1f - (float)row / Rows - eps;
            float vBottom = 1f - (float)(row + 1) / Rows + eps;

            float hw = width * 0.5f;
            float hh = height * 0.5f;
            Gl.glBegin(Gl.GL_QUADS);
            Corner(u0, vBottom, cx, cy, cz, -hw, -hh, right, up);
            Corner(u1, vBottom, cx, cy, cz, hw, -hh, right, up);
            Corner(u1, vTop, cx, cy, cz, hw, hh, right, up);
            Corner(u0, vTop, cx, cy, cz, -hw, hh, right, up);
            Gl.glEnd();
        }

        private static void Corner(float u, float v, float cx, float cy, float cz, float a, float b, float[] right, float[] up)
        {
            Gl.glTexCoord2f(u, v);
            Gl.glVertex3f(cx + right[0] * a + up[0] * b, cy + right[1] * a + up[1] * b, cz + right[2] * a + up[2] * b);
        }
    }
}
