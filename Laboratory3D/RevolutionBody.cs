using System;
using Tao.OpenGl;

namespace Laboratory3D
{
    /// <summary>
    /// Тело вращения. Образующая задается последовательностью точек GeometricArray
    /// (x - расстояние до оси вращения, y = 0, z - положение вдоль оси). Тело строится поворотом
    /// каждой точки образующей вокруг оси Z на угол Angle = 2*Pi / Meridians; в результате получается
    /// набор вершин ResultGeometric оболочки тела, из которых затем составляются точки, линии
    /// или полигоны с расчетом нормалей.
    /// </summary>
    public class RevolutionBody
    {
        // количество меридианов (Iter) и максимальное количество точек образующей
        public const int Meridians = 64;
        public const int MaxElements = 64;

        // точки образующей: [номер точки, координата]
        public double[,] GeometricArray = new double[MaxElements, 3];

        // вершины тела вращения: [номер точки образующей, номер меридиана, координата]
        public double[,,] ResultGeometric = new double[MaxElements, Meridians, 3];

        // нормали в вершинах: [номер точки образующей, номер меридиана, координата]
        private double[,,] normals = new double[MaxElements, Meridians, 3];

        // количество точек образующей
        public int CountElements = 0;

        // угол поворота между соседними меридианами
        private double Angle = 2 * Math.PI / Meridians;

        /// <summary>
        /// Добавляет точку образующей: radius - расстояние до оси, height - положение вдоль оси.
        /// Две одинаковые подряд идущие точки образуют четкое ребро (нормали на ребре не усредняются).
        /// </summary>
        public void AddPoint(double radius, double height)
        {
            if (CountElements >= MaxElements)
                throw new InvalidOperationException("Превышено максимальное количество точек образующей.");
            GeometricArray[CountElements, 0] = radius;
            GeometricArray[CountElements, 1] = 0;
            GeometricArray[CountElements, 2] = height;
            CountElements++;
        }

        /// <summary>
        /// Построение геометрии тела вращения и расчет нормалей.
        /// </summary>
        public void Build()
        {
            // цикл по последовательности точек кривой, на основе которой будет построено тело вращения
            for (int ax = 0; ax < CountElements; ax++)
            {
                // цикл по меридианам
                for (int bx = 0; bx < Meridians; bx++)
                {
                    if (bx > 0)
                    {
                        // для всех (bx > 0) элементов используется предыдущая построенная точка,
                        // которая поворачивается на установленный угол
                        double new_x = ResultGeometric[ax, bx - 1, 0] * Math.Cos(Angle) - ResultGeometric[ax, bx - 1, 1] * Math.Sin(Angle);
                        double new_y = ResultGeometric[ax, bx - 1, 0] * Math.Sin(Angle) + ResultGeometric[ax, bx - 1, 1] * Math.Cos(Angle);
                        ResultGeometric[ax, bx, 0] = new_x;
                        ResultGeometric[ax, bx, 1] = new_y;
                        ResultGeometric[ax, bx, 2] = GeometricArray[ax, 2];
                    }
                    else
                    {
                        // первый меридиан - исходная кривая (нулевой угол поворота)
                        ResultGeometric[ax, bx, 0] = GeometricArray[ax, 0];
                        ResultGeometric[ax, bx, 1] = GeometricArray[ax, 1];
                        ResultGeometric[ax, bx, 2] = GeometricArray[ax, 2];
                    }
                }
            }
            ComputeNormals();
        }

        // нормаль каждого полигона вычисляется как векторное произведение его диагоналей,
        // затем нормали полигонов суммируются в вершинах и нормализуются
        private void ComputeNormals()
        {
            Array.Clear(normals, 0, normals.Length);

            for (int ax = 0; ax < CountElements - 1; ax++)
            {
                for (int bx = 0; bx < Meridians; bx++)
                {
                    int b1 = (bx + 1) % Meridians;
                    // вершины полигона: p1 (ax, bx), p2 (ax + 1, bx), p3 (ax + 1, b1), p4 (ax, b1)
                    double d1x = ResultGeometric[ax + 1, b1, 0] - ResultGeometric[ax, bx, 0];
                    double d1y = ResultGeometric[ax + 1, b1, 1] - ResultGeometric[ax, bx, 1];
                    double d1z = ResultGeometric[ax + 1, b1, 2] - ResultGeometric[ax, bx, 2];
                    double d2x = ResultGeometric[ax + 1, bx, 0] - ResultGeometric[ax, b1, 0];
                    double d2y = ResultGeometric[ax + 1, bx, 1] - ResultGeometric[ax, b1, 1];
                    double d2z = ResultGeometric[ax + 1, bx, 2] - ResultGeometric[ax, b1, 2];
                    // нормаль направлена наружу от оси вращения
                    double n1 = d1y * d2z - d1z * d2y;
                    double n2 = d1z * d2x - d1x * d2z;
                    double n3 = d1x * d2y - d1y * d2x;

                    AddNormal(ax, bx, n1, n2, n3);
                    AddNormal(ax + 1, bx, n1, n2, n3);
                    AddNormal(ax + 1, b1, n1, n2, n3);
                    AddNormal(ax, b1, n1, n2, n3);
                }
            }

            for (int ax = 0; ax < CountElements; ax++)
            {
                for (int bx = 0; bx < Meridians; bx++)
                {
                    double len = Math.Sqrt(normals[ax, bx, 0] * normals[ax, bx, 0]
                        + normals[ax, bx, 1] * normals[ax, bx, 1]
                        + normals[ax, bx, 2] * normals[ax, bx, 2]);
                    if (len > 1e-12)
                    {
                        normals[ax, bx, 0] /= len;
                        normals[ax, bx, 1] /= len;
                        normals[ax, bx, 2] /= len;
                    }
                }
            }
        }

        private void AddNormal(int ax, int bx, double n1, double n2, double n3)
        {
            normals[ax, bx, 0] += n1;
            normals[ax, bx, 1] += n2;
            normals[ax, bx, 2] += n3;
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ (три режима)
        // ---------------------------------------------------------

        /// <summary>
        /// Режим 0: отображение в виде точек.
        /// </summary>
        public void DrawPoints()
        {
            Gl.glBegin(Gl.GL_POINTS);
            for (int ax = 0; ax < CountElements; ax++)
            {
                for (int bx = 0; bx < Meridians; bx++)
                {
                    Gl.glVertex3d(ResultGeometric[ax, bx, 0], ResultGeometric[ax, bx, 1], ResultGeometric[ax, bx, 2]);
                }
            }
            Gl.glEnd();
        }

        /// <summary>
        /// Режим 1: сеточное изображение (кольца по точкам образующей и меридианы).
        /// </summary>
        public void DrawLines()
        {
            // кольца
            for (int ax = 0; ax < CountElements; ax++)
            {
                Gl.glBegin(Gl.GL_LINE_LOOP);
                for (int bx = 0; bx < Meridians; bx++)
                {
                    Gl.glVertex3d(ResultGeometric[ax, bx, 0], ResultGeometric[ax, bx, 1], ResultGeometric[ax, bx, 2]);
                }
                Gl.glEnd();
            }
            // меридианы (через один, чтобы сетка не была слишком густой)
            for (int bx = 0; bx < Meridians; bx += 2)
            {
                Gl.glBegin(Gl.GL_LINE_STRIP);
                for (int ax = 0; ax < CountElements; ax++)
                {
                    Gl.glVertex3d(ResultGeometric[ax, bx, 0], ResultGeometric[ax, bx, 1], ResultGeometric[ax, bx, 2]);
                }
                Gl.glEnd();
            }
        }

        /// <summary>
        /// Режим 2: оболочка из четырехугольных полигонов с нормалями для корректного затенения.
        /// Вершины каждого полигона обходятся против часовой стрелки при взгляде снаружи,
        /// поэтому для поверхности можно использовать отсечение обратных граней.
        /// </summary>
        public void DrawSurface()
        {
            Gl.glBegin(Gl.GL_QUADS);
            for (int ax = 0; ax < CountElements - 1; ax++)
            {
                for (int bx = 0; bx < Meridians; bx++)
                {
                    // следующий меридиан (последний замыкается на начальный)
                    int b1 = (bx + 1) % Meridians;
                    EmitVertex(ax, bx);
                    EmitVertex(ax, b1);
                    EmitVertex(ax + 1, b1);
                    EmitVertex(ax + 1, bx);
                }
            }
            Gl.glEnd();
        }

        private void EmitVertex(int ax, int bx)
        {
            Gl.glNormal3d(normals[ax, bx, 0], normals[ax, bx, 1], normals[ax, bx, 2]);
            Gl.glVertex3d(ResultGeometric[ax, bx, 0], ResultGeometric[ax, bx, 1], ResultGeometric[ax, bx, 2]);
        }
    }
}
