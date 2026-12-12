using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;

namespace lab8_stasyuk
{
    /// <summary>
    /// Сплайн (кубический B-сплайн) на плоскости: хранит управляющие точки
    /// и вычисляет точки кривой (лабораторная работа №8, Стасюк О. Р.).
    /// </summary>
    public class anSpline
    {
        // количество сегментов при расчете каждого участка сплайна
        public const int N = 30;

        // управляющие точки сплайна
        public List<PointF> Points = new List<PointF>();

        public int Count
        {
            get { return Points.Count; }
        }

        /// <summary>
        /// Расчет точек кривой по списку управляющих точек.
        /// Для расчета участка кривой между точками P(i) и P(i+1) используются также
        /// точки P(i-1) и P(i+2), поэтому первый участок располагается между
        /// точками P1 и P2, а последний - между точками P(n-2) и P(n-1).
        /// </summary>
        public static List<PointF> CalcCurve(IList<PointF> points)
        {
            List<PointF> curve = new List<PointF>();
            int n = points.Count;
            double X, Y, t;
            double xA, xB, xC, xD, yA, yB, yC, yD;
            double a0, a1, a2, a3, b0, b1, b2, b3;
            // используем все точки, для которых существуют точки i-1 и i+2
            for (int i = 1; i < n - 2; i++)
            {
                // реализация алгоритма для калькуляции сплайна
                xA = points[i - 1].X;
                xB = points[i].X;
                xC = points[i + 1].X;
                xD = points[i + 2].X;
                yA = points[i - 1].Y;
                yB = points[i].Y;
                yC = points[i + 1].Y;
                yD = points[i + 2].Y;
                a3 = (-xA + 3 * (xB - xC) + xD) / 6.0;
                a2 = (xA - 2 * xB + xC) / 2.0;
                a1 = (xC - xA) / 2.0;
                a0 = (xA + 4 * xB + xC) / 6.0;
                b3 = (-yA + 3 * (yB - yC) + yD) / 6.0;
                b2 = (yA - 2 * yB + yC) / 2.0;
                b1 = (yC - yA) / 2.0;
                b0 = (yA + 4 * yB + yC) / 6.0;
                // отрисовка сегментов
                for (int j = 0; j <= N; j++)
                {
                    // параметр t на отрезке от 0 до 1
                    t = (double)j / (double)N;
                    // генерация координат
                    X = (((a3 * t + a2) * t + a1) * t + a0);
                    Y = (((b3 * t + b2) * t + b1) * t + b0);
                    curve.Add(new PointF((float)X, (float)Y));
                }
            }
            return curve;
        }
    }
}
