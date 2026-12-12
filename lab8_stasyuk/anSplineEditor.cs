using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Tao.OpenGl;
using Tao.FreeGlut;
using lab6_stasyuk;

namespace lab8_stasyuk
{
    /// <summary>
    /// Режим работы со сплайнами в растровом редакторе.
    /// </summary>
    public enum SplineMode
    {
        // сплайны не редактируются, мышь работает как кисть
        Off,
        // режим создания сплайна (щелчок мыши добавляет управляющую точку)
        Create,
        // режим редактирования сплайна (управляющие точки перетаскиваются мышью)
        Edit
    }

    /// <summary>
    /// Редактор сплайнов (лабораторная работа №8, Стасюк О. Р.): обработка мыши,
    /// отрисовка управляющих точек и кривых поверх слоев растрового редактора,
    /// а также построение контура по индивидуальному заданию.
    /// Координаты передаются в системе координат OpenGL (начало слева внизу, 1 единица = 1 пиксель).
    /// </summary>
    public class anSplineEditor
    {
        // размер области вывода (необходим для построения контура по варианту)
        private Func<Size> GetViewSize;

        // все построенные сплайны
        private List<anSpline> Splines = new List<anSpline>();

        // сплайн, к которому добавляются точки в режиме создания
        private anSpline Current = null;

        // текущий режим
        private SplineMode mode = SplineMode.Off;

        // половина стороны квадрата, обозначающего управляющую точку
        private const int eps = 4;

        // текущие координаты курсора мыши
        private float lineX = 0, lineY = 0;

        /*
         * Состояние захвата вершины мышью (при редактировании)
         */
        // -1 означает, что нет захваченной вершины,
        // иначе указываются номер сплайна и номер его точки
        private int capturedSpline = -1;
        private int capturedPoint = -1;

        public anSplineEditor(Func<Size> viewSizeProvider)
        {
            GetViewSize = viewSizeProvider;
        }

        /// <summary>
        /// Возвращает список всех построенных сплайнов (копия списка, сами сплайны общие).
        /// Используется для геометрических преобразований.
        /// </summary>
        public List<anSpline> GetSplines()
        {
            return new List<anSpline>(Splines);
        }

        public SplineMode Mode
        {
            get { return mode; }
        }

        // ---------------------------------------------------------
        // УПРАВЛЕНИЕ РЕЖИМАМИ
        // ---------------------------------------------------------

        /// <summary>
        /// Установка режима. При входе в режим создания начинается новый сплайн.
        /// </summary>
        public void SetMode(SplineMode newMode)
        {
            // если выходим из режима создания, не добавив ни одной точки, удаляем пустой сплайн
            if (Current != null && Current.Count == 0)
                Splines.Remove(Current);
            Current = null;
            capturedSpline = -1;
            capturedPoint = -1;
            mode = newMode;
            if (mode == SplineMode.Create)
            {
                Current = new anSpline();
                Splines.Add(Current);
            }
        }

        /// <summary>
        /// Удаление всех сплайнов.
        /// </summary>
        public void Clear()
        {
            Splines.Clear();
            Current = null;
            capturedSpline = -1;
            capturedPoint = -1;
            // в режиме создания сразу начинаем новый сплайн
            if (mode == SplineMode.Create)
            {
                Current = new anSpline();
                Splines.Add(Current);
            }
        }

        // ---------------------------------------------------------
        // ОБРАБОТКА МЫШИ
        // ---------------------------------------------------------

        // обработка движения мыши
        public void MouseMove(int x, int y)
        {
            // запоминаем предыдущие координаты и сохраняем текущие
            float lastX = lineX;
            float lastY = lineY;
            lineX = x;
            lineY = y;
            // если режим редактирования и точка захвачена (пользователь удерживает кнопку мыши)
            if (mode == SplineMode.Edit && capturedSpline != -1)
            {
                // то мы вносим разницу с последними координатами курсора,
                // другими словами перемещаем захваченную точку
                PointF p = Splines[capturedSpline].Points[capturedPoint];
                p.X -= lastX - lineX;
                p.Y -= lastY - lineY;
                Splines[capturedSpline].Points[capturedPoint] = p;
            }
        }

        // щелчок мыши
        public void MouseClick(int x, int y)
        {
            // если мы находимся в режиме создания сплайна
            if (mode == SplineMode.Create && Current != null)
            {
                lineX = x;
                lineY = y;
                // создаем новую контрольную точку
                Current.Points.Add(new PointF(lineX, lineY));
            }
        }

        // нажата клавиша мыши
        public void MouseDown(int x, int y)
        {
            // если режим редактирования сплайна
            if (mode == SplineMode.Edit)
            {
                lineX = x;
                lineY = y;
                // проходим циклом по всем установленным контрольным точкам
                for (int k = 0; k < Splines.Count; k++)
                {
                    for (int ax = 0; ax < Splines[k].Count; ax++)
                    {
                        PointF p = Splines[k].Points[ax];
                        // если точка попадает под курсор
                        if (lineX < p.X + 5 && lineX > p.X - 5 && lineY < p.Y + 5 && lineY > p.Y - 5)
                        {
                            // отмечаем ее как захваченную
                            capturedSpline = k;
                            capturedPoint = ax;
                            // мы нашли нужную точку
                            return;
                        }
                    }
                }
            }
        }

        // клавиша мыши отпущена - перемещение точки должно остановиться
        public void MouseUp()
        {
            // отмечаем, что нет захваченной точки
            capturedSpline = -1;
            capturedPoint = -1;
        }

        // ---------------------------------------------------------
        // ОТРИСОВКА
        // ---------------------------------------------------------

        // функция визуализации текста
        private void PrintText2D(float x, float y, string text)
        {
            // устанавливаем позицию вывода растровых символов
            // в переданных координатах x и y
            Gl.glRasterPos2f(x, y);
            // в цикле foreach перебираем символы строки
            foreach (char char_for_draw in text)
            {
                // визуализируем символ с помощью функции glutBitmapCharacter
                Glut.glutBitmapCharacter(Glut.GLUT_BITMAP_8_BY_13, char_for_draw);
            }
        }

        /// <summary>
        /// Отрисовка сплайнов поверх изображения. Кривые отображаются всегда,
        /// управляющие точки и подписи - только в режимах создания и редактирования.
        /// </summary>
        public void Draw()
        {
            if (Splines.Count == 0 && mode == SplineMode.Off)
                return;

            bool showPoints = (mode != SplineMode.Off);

            // установка черного цвета
            Gl.glColor3f(0, 0, 0);

            for (int k = 0; k < Splines.Count; k++)
            {
                // управляющие точки: в режиме создания к ним добавляется точка, следующая за мышью,
                // для создания интерактивности приложения
                List<PointF> pts = new List<PointF>(Splines[k].Points);
                if (mode == SplineMode.Create && Splines[k] == Current)
                    pts.Add(new PointF(lineX, lineY));

                if (showPoints)
                {
                    // цикл по контрольным точкам
                    for (int i = 0; i < pts.Count; i++)
                    {
                        // сохраняем координаты точки
                        float X = pts[i].X;
                        float Y = pts[i].Y;
                        bool isCaptured = (k == capturedSpline && i == capturedPoint);
                        // если точка выделена (перетаскивается мышью)
                        if (isCaptured)
                        {
                            // для ее отрисовки будут использоваться более толстые линии
                            Gl.glLineWidth(3.0f);
                        }
                        // начинаем отрисовку точки (квадрат)
                        Gl.glBegin(Gl.GL_LINE_LOOP);
                        Gl.glVertex2d(X - eps, Y - eps);
                        Gl.glVertex2d(X + eps, Y - eps);
                        Gl.glVertex2d(X + eps, Y + eps);
                        Gl.glVertex2d(X - eps, Y + eps);
                        Gl.glEnd();
                        // если была захваченная точка - необходимо вернуть толщину линий
                        if (isCaptured)
                        {
                            Gl.glLineWidth(1.0f);
                        }
                    }
                    // подписываем координаты точек и их номера
                    for (int i = 0; i < pts.Count; i++)
                    {
                        PrintText2D(pts[i].X - 20, pts[i].Y - 20, "P " + i.ToString() + ": " + pts[i].X.ToString("F0") + ", " + pts[i].Y.ToString("F0"));
                    }
                }

                // отрисовка кривой
                List<PointF> curve = anSpline.CalcCurve(pts);
                if (curve.Count > 0)
                {
                    Gl.glLineWidth(2.0f);
                    Gl.glBegin(Gl.GL_LINE_STRIP);
                    for (int i = 0; i < curve.Count; i++)
                    {
                        Gl.glVertex2d(curve[i].X, curve[i].Y);
                    }
                    Gl.glEnd();
                    Gl.glLineWidth(1.0f);
                }
            }

            if (showPoints)
            {
                // координаты курсора
                PrintText2D(lineX + 5, lineY + 5, "[ x: " + lineX.ToString("F0") + " ; y: " + lineY.ToString("F0") + " ]");
            }
        }

        // ---------------------------------------------------------
        // ДОБАВЛЕНИЕ СПЛАЙНОВ НА СЛОЙ
        // ---------------------------------------------------------

        /// <summary>
        /// Фиксирует все построенные сплайны на активном слое: кривые прорисовываются
        /// в слое пикселями активного цвета (кисть 3х3), после чего сплайны удаляются
        /// с экрана, так как становятся частью изображения слоя.
        /// </summary>
        public void ApplyToLayer(anEngine engine)
        {
            // завершаем создание сплайна (пустой сплайн будет удален)
            SetMode(SplineMode.Off);

            anLayer layer = engine.GetActiveLayer();

            // на время прорисовки устанавливаем кисть 3х3, чтобы толщина линии не зависела от выбранной кисти
            anBrush savedBrush = engine.GetBrush();
            engine.SetStandartBrush(3);

            for (int k = 0; k < Splines.Count; k++)
            {
                // точки кривой
                List<PointF> curve = anSpline.CalcCurve(Splines[k].Points);
                for (int i = 0; i < curve.Count; i++)
                {
                    if (i == 0)
                    {
                        DrawPixel(engine, layer, curve[0].X, curve[0].Y);
                        continue;
                    }
                    // между соседними точками кривой пиксели добавляются с шагом не более одного пикселя,
                    // чтобы линия получилась сплошной
                    PointF a = curve[i - 1];
                    PointF b = curve[i];
                    float dx = b.X - a.X;
                    float dy = b.Y - a.Y;
                    int steps = (int)Math.Ceiling(Math.Max(Math.Abs(dx), Math.Abs(dy)));
                    if (steps < 1)
                        steps = 1;
                    for (int j = 1; j <= steps; j++)
                    {
                        DrawPixel(engine, layer, a.X + dx * j / steps, a.Y + dy * j / steps);
                    }
                }
            }

            // возвращаем прежнюю кисть
            engine.SetBrush(savedBrush);

            // сплайны зафиксированы на слое и больше не отображаются как отдельные объекты
            Clear();
        }

        // рисование одной точки в слое (точки за пределами слоя пропускаются)
        private static void DrawPixel(anEngine engine, anLayer layer, float x, float y)
        {
            int ix = (int)Math.Round(x);
            int iy = (int)Math.Round(y);
            if (ix < 0 || iy < 0 || ix >= layer.Width || iy >= layer.Heigth)
                return;
            engine.Drawing(ix, iy);
        }

        // ---------------------------------------------------------
        // КОНТУР ПО ИНДИВИДУАЛЬНОМУ ЗАДАНИЮ
        // ---------------------------------------------------------

        // Контур задан в условных единицах (клетках исходного рисунка): u - по горизонтали,
        // v - по вертикали (сверху вниз). Каждая строка массива: { u, v, кратность точки }.
        // Угловые точки задаются трижды: тогда сплайн проходит точно через угол и образует излом,
        // а между такими точками получается прямая линия. Точки, лежащие на плавных участках (дуга),
        // задаются один или два раза.

        // внешний контур (обход по часовой стрелке, начиная с левого верхнего угла)
        private static readonly float[,] OuterContour = new float[,]
        {
            { 1f, 3f, 3f }, { 2f, 3f, 3f }, { 2f, 1f, 3f }, { 5f, 1f, 3f },
            { 5f, 3f, 3f }, { 7f, 3f, 3f }, { 7f, 1f, 3f }, { 10f, 1f, 3f },
            { 10f, 3f, 3f }, { 12f, 3f, 3f }, { 12f, 1f, 3f }, { 14f, 1f, 3f },
            { 14f, 7f, 3f }, { 11f, 7f, 3f }, { 11f, 8f, 3f }, { 14f, 8f, 3f },
            { 14f, 12f, 3f }, { 15f, 12f, 3f },
            // вертикальный участок переходит в дугу (четверть окружности)
            { 15f, 18.6f, 2f }, { 14.844f, 19.521f, 1f }, { 14.322f, 20.302f, 1f }, { 13.541f, 20.824f, 1f },
            { 12.62f, 21f, 2f },
            { 8f, 21f, 3f }, { 8f, 19f, 3f }, { 6f, 19f, 3f },
            { 6f, 21f, 3f }, { 3f, 21f, 3f }, { 3f, 19f, 3f }, { 1f, 19f, 3f }
        };

        // прямоугольник
        private static readonly float[,] RectangleContour = new float[,]
        {
            { 5f, 6f, 3f }, { 7f, 6f, 3f }, { 7f, 14f, 3f }, { 5f, 14f, 3f }
        };

        /// <summary>
        /// Строит сплайны, повторяющие контур индивидуального задания, и размещает их по центру области вывода.
        /// Ранее построенные сплайны удаляются.
        /// </summary>
        public void ShowVariantContour()
        {
            Size view = GetViewSize();
            // контур занимает по горизонтали 14 условных единиц (от 1 до 15), по вертикали - 20 (от 1 до 21)
            float unit = (float)Math.Floor(Math.Min(view.Width * 0.9 / 14.0, view.Height * 0.9 / 20.0));
            if (unit < 4f)
                unit = 4f;
            float offsetX = (view.Width - 14 * unit) / 2f - 1 * unit;
            float offsetTop = (view.Height - 20 * unit) / 2f - 1 * unit;

            Splines.Clear();
            Current = null;
            capturedSpline = -1;
            capturedPoint = -1;
            mode = SplineMode.Off;

            Splines.Add(BuildClosedSpline(OuterContour, unit, offsetX, offsetTop, view.Height));
            Splines.Add(BuildClosedSpline(RectangleContour, unit, offsetX, offsetTop, view.Height));
            Splines.Add(BuildClosedSpline(CircleControlPoints(), unit, offsetX, offsetTop, view.Height));
        }

        // управляющие точки окружности (центр 12;18, радиус 2 условные единицы):
        // B-сплайн не проходит через управляющие точки, поэтому радиус, на котором они расположены,
        // немного больше радиуса окружности
        private static float[,] CircleControlPoints()
        {
            const int count = 12;
            const double controlRadius = 2.094;
            float[,] rows = new float[count, 3];
            for (int k = 0; k < count; k++)
            {
                double angle = 2 * Math.PI * k / count;
                rows[k, 0] = (float)(12 + controlRadius * Math.Cos(angle));
                rows[k, 1] = (float)(18 + controlRadius * Math.Sin(angle));
                rows[k, 2] = 1f;
            }
            return rows;
        }

        // построение замкнутого сплайна по описанию контура
        private static anSpline BuildClosedSpline(float[,] rows, float unit, float offsetX, float offsetTop, int viewHeight)
        {
            anSpline spline = new anSpline();
            for (int r = 0; r < rows.GetLength(0); r++)
            {
                // перевод условных единиц в координаты области вывода (ось Y направлена вверх)
                float x = offsetX + rows[r, 0] * unit;
                float y = viewHeight - (offsetTop + rows[r, 1] * unit);
                int repeat = (int)rows[r, 2];
                for (int k = 0; k < repeat; k++)
                    spline.Points.Add(new PointF(x, y));
            }
            // для замкнутой кривой три первые точки повторяются в конце последовательности
            for (int i = 0; i < 3; i++)
                spline.Points.Add(spline.Points[i]);
            return spline;
        }
    }
}
