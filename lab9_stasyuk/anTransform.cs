using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using lab8_stasyuk;

namespace lab9_stasyuk
{
    /// <summary>
    /// Геометрические преобразования с помощью матриц (Стасюк О. Р.).
    /// Объектом преобразований являются управляющие точки всех построенных сплайнов
    /// (в том числе сплайнов контура по варианту). Так как B-сплайн сохраняется при аффинных
    /// преобразованиях, достаточно преобразовать управляющие точки: кривая по ним строится заново.
    /// Точки описываются пространственными координатами P = (x, y, z), поэтому используются
    /// матрицы размерностью 4 x 4 (однородные координаты). Преобразования выполняются относительно
    /// центра области рисования, который принимается за начало координат.
    /// </summary>
    public class anTransform
    {
        // ---------------------------------------------------------
        // КОНСТАНТЫ ПРЕОБРАЗОВАНИЙ (вариант 20)
        // ---------------------------------------------------------

        // угол поворота Alpha = Pi/6
        public static readonly float Alpha = (float)(Math.PI / 6.0);

        // константы переноса по осям X, Y, Z: Tx = 250, Ty = -250
        // (для оси Z, которой нет в варианте, используется константа оси X)
        public static readonly float[] Translate = new float[] { 250f, -250f, 250f };

        // константы масштабирования по осям X, Y, Z: Sx = 1.5, Sy = 0.5
        // (для оси Z, которой нет в варианте, используется константа оси X)
        public static readonly float[] Scale = new float[] { 1.5f, 0.5f, 1.5f };

        // ---------------------------------------------------------

        // редактор сплайнов, управляющие точки которого преобразуются
        private anSplineEditor splines;

        // функция, возвращающая размер области рисования
        private Func<Size> GetViewSize;

        // координаты z управляющих точек (координаты x и y хранятся в самих сплайнах)
        private Dictionary<anSpline, List<float>> zValues = new Dictionary<anSpline, List<float>>();

        public anTransform(anSplineEditor splineEditor, Func<Size> viewSizeProvider)
        {
            splines = splineEditor;
            GetViewSize = viewSizeProvider;
        }

        // создание единичной матрицы 4 x 4
        private static float[,] CreateIdentity()
        {
            float[,] m = new float[4, 4];
            m[0, 0] = 1;
            m[1, 1] = 1;
            m[2, 2] = 1;
            m[3, 3] = 1;
            return m;
        }

        // функция масштабирования: коэффициент и ось (0 - X, 1 - Y, 2 - Z)
        public void CreateZoom(float coef, int os)
        {
            // создаем матрицу
            float[,] Zoom = CreateIdentity();
            // устанавливаем коэффициент масштабирования для необходимой (выбранной и переданной в качестве параметра) оси
            Zoom[os, os] = coef;
            // вызываем функцию для выполнения умножения матрицы
            // координат вершин геометрического объекта
            // на созданную в данной функции матрицу
            multiply(Zoom);
        }

        // функция переноса: расстояние и ось (0 - X, 1 - Y, 2 - Z)
        public void CreateTranslate(float translate, int os)
        {
            // создаем матрицу
            float[,] Tran = CreateIdentity();
            // устанавливаем коэффициент переноса для необходимой (выбранной и переданной в качестве параметра) оси
            Tran[os, 3] = translate;
            multiply(Tran);
        }

        // реализация поворота: угол и ось, вокруг которой выполняется поворот (0 - X, 1 - Y, 2 - Z)
        public void CreateRotate(float angle, int os)
        {
            // оси, лежащие в плоскости поворота: для оси Z это X и Y, для оси X - Y и Z, для оси Y - Z и X
            int a = (os + 1) % 3;
            int b = (os + 2) % 3;
            // массив, который будет содержать матрицу
            float[,] Rotate = CreateIdentity();
            Rotate[a, a] = (float)Math.Cos(angle);
            Rotate[a, b] = (float)Math.Sin(angle);
            Rotate[b, a] = (float)-Math.Sin(angle);
            Rotate[b, b] = (float)Math.Cos(angle);
            multiply(Rotate);
        }

        // функция умножения вектора координат точек объекта на матрицу преобразования
        private void multiply(float[,] matrix)
        {
            Size view = GetViewSize();
            // центр области рисования - начало координат для преобразований
            float cx = view.Width / 2f;
            float cy = view.Height / 2f;

            List<anSpline> list = splines.GetSplines();

            // удаляем данные о сплайнах, которых больше нет
            List<anSpline> removed = new List<anSpline>();
            foreach (anSpline key in zValues.Keys)
            {
                if (!list.Contains(key))
                    removed.Add(key);
            }
            foreach (anSpline key in removed)
                zValues.Remove(key);

            // проходим циклом по всем сплайнам и их управляющим точкам
            // (вектор P = [x, y, z, 1]) и умножаем каждый вектор на матрицу
            // результат сразу заносим в массив точек
            foreach (anSpline s in list)
            {
                List<float> z;
                if (!zValues.TryGetValue(s, out z))
                {
                    z = new List<float>();
                    zValues[s] = z;
                }
                // у новых точек координата z равна нулю
                while (z.Count < s.Count)
                    z.Add(0f);

                for (int ax = 0; ax < s.Count; ax++)
                {
                    float x = s.Points[ax].X - cx;
                    float y = s.Points[ax].Y - cy;
                    float zz = z[ax];

                    float res_1 = matrix[0, 0] * x + matrix[0, 1] * y + matrix[0, 2] * zz + matrix[0, 3];
                    float res_2 = matrix[1, 0] * x + matrix[1, 1] * y + matrix[1, 2] * zz + matrix[1, 3];
                    float res_3 = matrix[2, 0] * x + matrix[2, 1] * y + matrix[2, 2] * zz + matrix[2, 3];

                    s.Points[ax] = new PointF(res_1 + cx, res_2 + cy);
                    z[ax] = res_3;
                }
            }
        }
    }
}
