using System;
using Tao.OpenGl;

namespace StalkerOutOfPrimitives.Gfx
{
    /// <summary>
    /// Вспомогательные функции рисования с текстурами. Перед рисованием вызывается Begin, после - End.
    /// Цвет glColor умножается на цвет текстуры (режим GL_MODULATE), поэтому серая текстура
    /// можно "перекрасить" цветом объекта, а белый цвет оставляет текстуру без изменений.
    /// </summary>
    public static class Textured
    {
        private static Glu.GLUquadric quadric;
        private static bool quadricCreated = false;

        /// <summary>Включает текстурирование выбранной текстурой (если текстурирование отключено, рисование идет цветом).</summary>
        public static void Begin(Texture texture)
        {
            if (!TextureManager.Enabled || texture == null)
            {
                Gl.glDisable(Gl.GL_TEXTURE_2D);
                return;
            }
            Gl.glEnable(Gl.GL_TEXTURE_2D);
            Gl.glBindTexture(Gl.GL_TEXTURE_2D, texture.Id);
            Gl.glTexEnvi(Gl.GL_TEXTURE_ENV, Gl.GL_TEXTURE_ENV_MODE, Gl.GL_MODULATE);
        }

        /// <summary>
        /// То же, что Begin, но пикселы текстуры с прозрачностью ниже порога не рисуются
        /// (листва, решетки, заборы). Заканчивается вызовом EndAlphaTest.
        /// </summary>
        public static void BeginAlphaTest(Texture texture, float threshold)
        {
            Begin(texture);
            Gl.glEnable(Gl.GL_ALPHA_TEST);
            Gl.glAlphaFunc(Gl.GL_GREATER, threshold);
        }

        public static void EndAlphaTest()
        {
            Gl.glDisable(Gl.GL_ALPHA_TEST);
            End();
        }

        /// <summary>
        /// Задает цвет объекта. При включенных текстурах цвет умножается на текстуру, поэтому
        /// используется заданный оттенок только для объектов, которые нужно перекрасить (tint = true),
        /// иначе берется белый цвет, и текстура видна без искажений.
        /// </summary>
        public static void Color(float r, float g, float b, bool tint)
        {
            if (TextureManager.Enabled && !tint)
                Gl.glColor3f(1f, 1f, 1f);
            else
                Gl.glColor3f(r, g, b);
        }

        /// <summary>Отключает текстурирование.</summary>
        public static void End()
        {
            Gl.glDisable(Gl.GL_TEXTURE_2D);
        }

        /// <summary>
        /// Горизонтальный прямоугольник (нормаль вверх). Текстура повторяется tilesPerUnit раз на единицу длины.
        /// </summary>
        public static void FloorQuad(float x0, float z0, float x1, float z1, float y, float tilesPerUnit)
        {
            float u = (x1 - x0) * tilesPerUnit;
            float v = (z1 - z0) * tilesPerUnit;
            Gl.glNormal3f(0f, 1f, 0f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x0, y, z0);
            Gl.glTexCoord2f(0f, v); Gl.glVertex3f(x0, y, z1);
            Gl.glTexCoord2f(u, v); Gl.glVertex3f(x1, y, z1);
            Gl.glTexCoord2f(u, 0f); Gl.glVertex3f(x1, y, z0);
            Gl.glEnd();
        }

        /// <summary>
        /// Вертикальный прямоугольник в плоскости z = const (нормаль в сторону +Z).
        /// </summary>
        public static void WallQuad(float x0, float y0, float x1, float y1, float z, float tilesPerUnit)
        {
            float u = (x1 - x0) * tilesPerUnit;
            float v = (y1 - y0) * tilesPerUnit;
            Gl.glNormal3f(0f, 0f, 1f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x0, y0, z);
            Gl.glTexCoord2f(u, 0f); Gl.glVertex3f(x1, y0, z);
            Gl.glTexCoord2f(u, v); Gl.glVertex3f(x1, y1, z);
            Gl.glTexCoord2f(0f, v); Gl.glVertex3f(x0, y1, z);
            Gl.glEnd();
        }

        /// <summary>
        /// Параллелепипед с центром в начале координат. Текстурные координаты зависят от размеров граней:
        /// текстура повторяется tilesPerUnit раз на единицу длины, поэтому она не растягивается на больших гранях.
        /// </summary>
        public static void Box(float sx, float sy, float sz, float tilesPerUnit)
        {
            float x = sx / 2f;
            float y = sy / 2f;
            float z = sz / 2f;
            float ax = sx * tilesPerUnit;
            float ay = sy * tilesPerUnit;
            float az = sz * tilesPerUnit;

            Gl.glBegin(Gl.GL_QUADS);

            Gl.glNormal3f(0f, 0f, 1f);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(-x, -y, z);
            Gl.glTexCoord2f(ax, 0f); Gl.glVertex3f(x, -y, z);
            Gl.glTexCoord2f(ax, ay); Gl.glVertex3f(x, y, z);
            Gl.glTexCoord2f(0f, ay); Gl.glVertex3f(-x, y, z);

            Gl.glNormal3f(0f, 0f, -1f);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x, -y, -z);
            Gl.glTexCoord2f(ax, 0f); Gl.glVertex3f(-x, -y, -z);
            Gl.glTexCoord2f(ax, ay); Gl.glVertex3f(-x, y, -z);
            Gl.glTexCoord2f(0f, ay); Gl.glVertex3f(x, y, -z);

            Gl.glNormal3f(1f, 0f, 0f);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x, -y, z);
            Gl.glTexCoord2f(az, 0f); Gl.glVertex3f(x, -y, -z);
            Gl.glTexCoord2f(az, ay); Gl.glVertex3f(x, y, -z);
            Gl.glTexCoord2f(0f, ay); Gl.glVertex3f(x, y, z);

            Gl.glNormal3f(-1f, 0f, 0f);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(-x, -y, -z);
            Gl.glTexCoord2f(az, 0f); Gl.glVertex3f(-x, -y, z);
            Gl.glTexCoord2f(az, ay); Gl.glVertex3f(-x, y, z);
            Gl.glTexCoord2f(0f, ay); Gl.glVertex3f(-x, y, -z);

            Gl.glNormal3f(0f, 1f, 0f);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(-x, y, z);
            Gl.glTexCoord2f(ax, 0f); Gl.glVertex3f(x, y, z);
            Gl.glTexCoord2f(ax, az); Gl.glVertex3f(x, y, -z);
            Gl.glTexCoord2f(0f, az); Gl.glVertex3f(-x, y, -z);

            Gl.glNormal3f(0f, -1f, 0f);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(-x, -y, -z);
            Gl.glTexCoord2f(ax, 0f); Gl.glVertex3f(x, -y, -z);
            Gl.glTexCoord2f(ax, az); Gl.glVertex3f(x, -y, z);
            Gl.glTexCoord2f(0f, az); Gl.glVertex3f(-x, -y, z);

            Gl.glEnd();
        }

        /// <summary>
        /// Сфера с текстурными координатами (ось сферы направлена вдоль оси Z, текстура один раз охватывает сферу).
        /// </summary>
        public static void Sphere(float radius, int slices, int stacks)
        {
            if (!quadricCreated)
            {
                quadric = Glu.gluNewQuadric();
                Glu.gluQuadricTexture(quadric, Gl.GL_TRUE);
                Glu.gluQuadricNormals(quadric, Glu.GLU_SMOOTH);
                quadricCreated = true;
            }
            Glu.gluSphere(quadric, radius, slices, stacks);
        }
    }
}
