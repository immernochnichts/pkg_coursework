using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using Tao.OpenGl;
using lab6_stasyuk;

namespace lab10_stasyuk
{
    // данный класс - это набор параметров, которые мы будем передавать в поток
    public class ParamsForThread
    {
        public ParamsForThread(int startH, int endH, int Width, int Height)
        {
            _FromImageH = startH;
            _ToImageH = endH;
            _ImageW = Width;
            _ImageH = Height;
        }
        // элемент, установленный в comboBox1
        public int code_mode;
        // параметры части изображения, которое будет рассчитываться в данном потоке
        public int _FromImageH;
        public int _ToImageH;
        public int _ImageW;
        public int _ImageH;
        // массив пикселей, в который поток заносит результат
        public byte[,,] pixels;
        // номер текущего расчета (если он изменился, поток прекращает работу)
        public int generation;
    }

    /// <summary>
    /// Построение фракталов (Стасюк О. Р.): множества Мандельброта и Жюлиа, фрактал по варианту
    /// (закон Z = Z^4 - 1/C) и геометрический фрактал (снежинка Коха).
    /// Изображение вычисляется несколькими потоками и выводится функцией glDrawPixels.
    /// </summary>
    public class anFractal
    {
        // режимы отрисовки (порядок соответствует элементам comboBox1)
        public const int ModeStandard = 0;      // множество Мандельброта
        public const int ModeJulia = 1;         // множество Жюлиа
        public const int ModeVariantPoint = 2;  // вариант 20: Z = Z^4 - 1/C, C - точка плоскости
        public const int ModeVariantConst = 3;  // вариант 20: Z = Z^4 - 1/C, C - константа (Cx, Cy)
        public const int ModeKoch = 4;          // геометрический фрактал: снежинка Коха

        // константы Cx и Cy для режимов с постоянным значением C
        static private double[,] mode_ = new double[5, 2];

        // границы области комплексной плоскости для каждого режима: xmin, ymin, xmax, ymax
        static private double[,] bounds_ = new double[5, 4];

        // количество потоков
        private const int ThreadsCount = 8;

        // максимальное количество итераций
        private const int MaxIterations = 64;

        static anFractal()
        {
            // режим Жюлиа
            mode_[ModeJulia, 0] = 0.34;
            mode_[ModeJulia, 1] = 0.05;
            // вариант 20: Cx = 0.32, Cy = 0.04
            mode_[ModeVariantConst, 0] = 0.32;
            mode_[ModeVariantConst, 1] = 0.04;

            // стандартные границы
            for (int m = 0; m < 2; m++)
            {
                bounds_[m, 0] = -3;
                bounds_[m, 1] = -2;
                bounds_[m, 2] = 1;
                bounds_[m, 3] = 2;
            }
            // границы варианта 20: Xmin = -1.5, Ymin = -1.2, Xmax = 1.5, Ymax = 1.5
            for (int m = 2; m < 4; m++)
            {
                bounds_[m, 0] = -1.5;
                bounds_[m, 1] = -1.2;
                bounds_[m, 2] = 1.5;
                bounds_[m, 3] = 1.5;
            }
        }

        // массив пикселей (первый индекс - строка снизу вверх, второй - столбец, третий - R G B)
        private byte[,,] PixelsArray = null;
        private int imageWidth = 0;
        private int imageHeight = 0;

        // номер текущего расчета
        private volatile int generation = 0;

        // объекты, содержащие настройки для потоков
        private ParamsForThread[] threadInputParams = new ParamsForThread[ThreadsCount];

        // объекты для управления потоками
        private Thread[] threads = new Thread[ThreadsCount];

        // фрактал построен
        public bool HasImage
        {
            get { return PixelsArray != null; }
        }

        // изображение фрактала выводится на экран
        public bool Visible = false;

        // удаление изображения и остановка расчета
        public void Clear()
        {
            generation++;
            PixelsArray = null;
            Visible = false;
        }

        /// <summary>
        /// Запуск построения фрактала.
        /// </summary>
        /// <param name="mode">режим (номер в comboBox1)</param>
        /// <param name="width">ширина изображения в пикселях</param>
        /// <param name="height">высота изображения в пикселях</param>
        /// <param name="depth">глубина рекурсии геометрического фрактала</param>
        public void Start(int mode, int width, int height, int depth)
        {
            // останавливаем предыдущий расчет
            generation++;
            imageWidth = width;
            imageHeight = height;
            byte[,,] pixels = new byte[height, width, 3];

            if (mode == ModeKoch)
            {
                // геометрический фрактал строится сразу: белый фон и черные линии
                for (int ay = 0; ay < height; ay++)
                    for (int ax = 0; ax < width; ax++)
                    {
                        pixels[ay, ax, 0] = 255;
                        pixels[ay, ax, 1] = 255;
                        pixels[ay, ax, 2] = 255;
                    }
                PixelsArray = pixels;
                DrawKochSnowflake(depth);
                Visible = true;
                return;
            }

            PixelsArray = pixels;
            Visible = true;

            // делим столбцы обрабатываемого изображения между потоками
            for (int i = 0; i < ThreadsCount; i++)
            {
                threadInputParams[i] = new ParamsForThread(width * i / ThreadsCount, width * (i + 1) / ThreadsCount, width, height);
                threadInputParams[i].code_mode = mode;
                threadInputParams[i].pixels = pixels;
                threadInputParams[i].generation = generation;
                /*создаем потоки, в качестве параметров передаем имя выполняемой функции*/
                threads[i] = new Thread(CalculateImage);
                // потоки фоновые, чтобы не мешать завершению программы
                threads[i].IsBackground = true;
                //расставляем приоритеты для потоков ниже среднего
                threads[i].Priority = ThreadPriority.Lowest;
            }
            // запускаем каждый поток, в качестве параметра передаем настройки потока
            for (int i = 0; i < ThreadsCount; i++)
            {
                threads[i].Start(threadInputParams[i]);
            }
        }

        // функция вычисления изображения
        private void CalculateImage(object Settings)
        {
            // получаем параметры через объект Settings, приводя его к типу ParamsForThread
            ParamsForThread thisThreadSettings = (ParamsForThread)Settings;
            // инициализация начальных значений переменных
            int mode = thisThreadSettings.code_mode;
            double xmin = bounds_[mode, 0];
            double ymin = bounds_[mode, 1];
            double xmax = bounds_[mode, 2];
            double ymax = bounds_[mode, 3];
            int W = thisThreadSettings._ImageW;
            int H = thisThreadSettings._ImageH;
            double dx = (xmax - xmin) / (double)(W - 1);
            double dy = (ymax - ymin) / (double)(H - 1);
            double x, y, X, Y, Cx, Cy;
            double offsetRe = 0, offsetIm = 0;
            // циклы по всем пикселям результирующего изображения
            for (int ax = thisThreadSettings._FromImageH; ax < thisThreadSettings._ToImageH; ax++)
            {
                // если запущен новый расчет, прекращаем работу
                if (thisThreadSettings.generation != generation)
                    return;

                for (int bx = 0; bx < H; bx++)
                {
                    // подготовка к выполнению итерации
                    x = xmin + ax * dx;
                    y = ymin + bx * dy;
                    Cx = x;
                    Cy = y;
                    X = x;
                    Y = y;
                    double ix = 0, iy = 0;
                    int n = 0;

                    // для закона Z = Z^4 - 1/C вычисляем слагаемое -1/C
                    if (mode == ModeVariantPoint || mode == ModeVariantConst)
                    {
                        double cRe = Cx;
                        double cIm = Cy;
                        if (mode == ModeVariantConst)
                        {
                            cRe = mode_[mode, 0];
                            cIm = mode_[mode, 1];
                        }
                        double d = cRe * cRe + cIm * cIm;
                        if (d < 1e-12)
                            d = 1e-12;
                        // 1/C = (cRe - i*cIm) / d
                        offsetRe = -cRe / d;
                        offsetIm = cIm / d;
                    }

                    // выполнение итерации
                    while ((ix * ix + iy * iy < 4) && (n < MaxIterations))
                    {
                        // если режим установлен - standart
                        if (mode == ModeStandard)
                        {
                            ix = X * X - Y * Y + Cx;
                            iy = 2 * X * Y + Cy;
                        }
                        else if (mode == ModeJulia)
                        {
                            // иначе используем значения из массива mode_ используя индекс comboBox1,
                            // переданный в поток через thisThreadSettings
                            ix = X * X - Y * Y + mode_[mode, 0];
                            iy = 2 * X * Y + mode_[mode, 1];
                        }
                        else
                        {
                            // закон Z = Z^4 - 1/C: сначала Z^2, затем (Z^2)^2
                            double a = X * X - Y * Y;
                            double b = 2 * X * Y;
                            ix = a * a - b * b + offsetRe;
                            iy = 2 * a * b + offsetIm;
                        }
                        n++;
                        X = ix;
                        Y = iy;
                    }
                    // заносим значение цвета в массив, описывающий результирующее изображение
                    // (значение цвета не может быть меньше нуля, точки множества остаются черными)
                    byte color = (byte)Math.Max(0, 255 - n * 4);
                    thisThreadSettings.pixels[bx, ax, 0] = color;
                    thisThreadSettings.pixels[bx, ax, 1] = color;
                    thisThreadSettings.pixels[bx, ax, 2] = color;
                }
            }
        }

        // ---------------------------------------------------------
        // ГЕОМЕТРИЧЕСКИЙ ФРАКТАЛ: СНЕЖИНКА КОХА
        // ---------------------------------------------------------

        // построение снежинки Коха заданной глубины: каждая сторона правильного треугольника
        // на каждом шаге заменяется ломаной-генератором из четырех отрезков
        private void DrawKochSnowflake(int depth)
        {
            double cx = imageWidth / 2.0;
            double cy = imageHeight / 2.0;
            double R = 0.42 * Math.Min(imageWidth, imageHeight);
            // вершины исходного треугольника (обход против часовой стрелки)
            double[] vx = new double[3];
            double[] vy = new double[3];
            for (int i = 0; i < 3; i++)
            {
                double angle = (90 + 120 * i) * Math.PI / 180.0;
                vx[i] = cx + R * Math.Cos(angle);
                vy[i] = cy + R * Math.Sin(angle);
            }
            for (int i = 0; i < 3; i++)
            {
                DrawKochSegment(vx[i], vy[i], vx[(i + 1) % 3], vy[(i + 1) % 3], depth);
            }
        }

        // рекурсивное построение одной стороны
        private void DrawKochSegment(double x1, double y1, double x2, double y2, int depth)
        {
            if (depth <= 0)
            {
                DrawLine((int)Math.Round(x1), (int)Math.Round(y1), (int)Math.Round(x2), (int)Math.Round(y2));
                return;
            }
            double dx = x2 - x1;
            double dy = y2 - y1;
            // точки, делящие отрезок на три равные части
            double ax = x1 + dx / 3;
            double ay = y1 + dy / 3;
            double bx = x1 + 2 * dx / 3;
            double by = y1 + 2 * dy / 3;
            // вершина "зубца": средняя треть отрезка, повернутая на 60 градусов по часовой стрелке
            double cos = Math.Cos(-Math.PI / 3);
            double sin = Math.Sin(-Math.PI / 3);
            double px = ax + (bx - ax) * cos - (by - ay) * sin;
            double py = ay + (bx - ax) * sin + (by - ay) * cos;
            DrawKochSegment(x1, y1, ax, ay, depth - 1);
            DrawKochSegment(ax, ay, px, py, depth - 1);
            DrawKochSegment(px, py, bx, by, depth - 1);
            DrawKochSegment(bx, by, x2, y2, depth - 1);
        }

        // рисование отрезка в массиве пикселей (алгоритм Брезенхема)
        private void DrawLine(int x0, int y0, int x1, int y1)
        {
            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;
            while (true)
            {
                if (x0 >= 0 && x0 < imageWidth && y0 >= 0 && y0 < imageHeight)
                {
                    PixelsArray[y0, x0, 0] = 0;
                    PixelsArray[y0, x0, 1] = 0;
                    PixelsArray[y0, x0, 2] = 0;
                }
                if (x0 == x1 && y0 == y1)
                    break;
                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        // ---------------------------------------------------------
        // ВЫВОД И ДОБАВЛЕНИЕ НА СЛОЙ
        // ---------------------------------------------------------

        // функция отрисовки: выводит весь массив пикселей одним вызовом glDrawPixels
        public void Draw()
        {
            byte[,,] pixels = PixelsArray;
            if (pixels == null || !Visible)
                return;

            // ширина строки изображения не обязательно кратна четырем байтам
            Gl.glPixelStorei(Gl.GL_UNPACK_ALIGNMENT, 1);
            // устанавливаем позицию вывода (левый нижний угол области рисования)
            Gl.glRasterPos2i(0, 0);
            // визуализируем массив
            Gl.glDrawPixels(imageWidth, imageHeight, Gl.GL_RGB, Gl.GL_UNSIGNED_BYTE, pixels);
        }

        /// <summary>
        /// Переносит изображение фрактала в активный слой редактора и убирает его с экрана.
        /// </summary>
        public void CopyToLayer(anLayer layer)
        {
            byte[,,] pixels = PixelsArray;
            if (pixels == null)
                return;

            int[,,] place = layer.GetDrawingPlace();
            int w = Math.Min(imageWidth, layer.Width);
            int h = Math.Min(imageHeight, layer.Heigth);
            for (int ax = 0; ax < w; ax++)
            {
                for (int bx = 0; bx < h; bx++)
                {
                    place[ax, bx, 0] = pixels[bx, ax, 0];
                    place[ax, bx, 1] = pixels[bx, ax, 1];
                    place[ax, bx, 2] = pixels[bx, ax, 2];
                    // пиксель больше не прозрачный
                    place[ax, bx, 3] = 0;
                }
            }
            Visible = false;
        }
    }
}
