using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using lab6_stasyuk;

namespace lab7_stasyuk
{
    /// <summary>
    /// Фильтры обработки растровых изображений (лабораторная работа №7, Стасюк О. Р.).
    /// Фильтры Filter_0 - Filter_4 реализованы как методы расширения класса anEngine,
    /// а Invers и PixelTransformation - как методы расширения класса слоя anLayer,
    /// поэтому вызываются так же, как и в методических указаниях:
    /// ProgrammDrawingEngine.Filter_0(), слой.Invers() и т.д.
    /// Фильтры применяются к активному слою.
    /// </summary>
    public static class anFilters
    {
        // ---------------------------------------------------------
        // ФИЛЬТРЫ (ДВИЖОК)
        // ---------------------------------------------------------

        // фильтр для инвертирования цветов
        public static void Filter_0(this anEngine engine)
        {
            // вызываем функцию инвертирования класса anLayer
            engine.GetActiveLayer().Invers();
        }

        // фильтр увеличения резкости
        public static void Filter_1(this anEngine engine)
        {
            // собираем матрицу
            float[] mat = new float[9];
            mat[0] = -0.1f;
            mat[1] = -0.1f;
            mat[2] = -0.1f;
            mat[3] = -0.1f;
            mat[4] = 1.8f;
            mat[5] = -0.1f;
            mat[6] = -0.1f;
            mat[7] = -0.1f;
            mat[8] = -0.1f;
            // вызываем функцию обработки, передавая туда матрицу и дополнительные параметры
            engine.GetActiveLayer().PixelTransformation(mat, 0, 1, false);
        }

        // фильтр размытия
        public static void Filter_2(this anEngine engine)
        {
            // собираем матрицу
            float[] mat = new float[9];
            mat[0] = 0.05f;
            mat[1] = 0.05f;
            mat[2] = 0.05f;
            mat[3] = 0.05f;
            mat[4] = 0.6f;
            mat[5] = 0.05f;
            mat[6] = 0.05f;
            mat[7] = 0.05f;
            mat[8] = 0.05f;
            // вызываем функцию обработки, передавая туда матрицу и дополнительные параметры
            engine.GetActiveLayer().PixelTransformation(mat, 0, 1, false);
        }

        // фильтр тиснения
        public static void Filter_3(this anEngine engine)
        {
            // собираем матрицу
            float[] mat = new float[9];
            mat[0] = -1.0f;
            mat[1] = -1.0f;
            mat[2] = -1.0f;
            mat[3] = -1.0f;
            mat[4] = 8.0f;
            mat[5] = -1.0f;
            mat[6] = -1.0f;
            mat[7] = -1.0f;
            mat[8] = -1.0f;
            // вызываем функцию обработки, передавая туда матрицу и дополнительные параметры
            engine.GetActiveLayer().PixelTransformation(mat, 0, 2, true);
        }

        // фильтр акварелизации
        public static void Filter_4(this anEngine engine)
        {
            // собираем матрицу
            // для данного фильтра необходимо произвести два преобразования
            float[] mat = new float[9];
            mat[0] = 0.50f;
            mat[1] = 1.0f;
            mat[2] = 0.50f;
            mat[3] = 1.0f;
            mat[4] = 2.0f;
            mat[5] = 1.0f;
            mat[6] = 0.50f;
            mat[7] = 1.0f;
            mat[8] = 0.50f;
            // вызываем функцию обработки, передавая туда матрицу и дополнительные параметры
            engine.GetActiveLayer().PixelTransformation(mat, 0, 1.125f, true);
            mat[0] = -0.5f;
            mat[1] = -0.5f;
            mat[2] = -0.5f;
            mat[3] = -0.5f;
            mat[4] = 6.0f;
            mat[5] = -0.5f;
            mat[6] = -0.5f;
            mat[7] = -0.5f;
            mat[8] = -0.5f;
            // вызываем функцию обработки, передавая туда матрицу и дополнительные параметры
            engine.GetActiveLayer().PixelTransformation(mat, 0, 0.5f, false);
        }

        // ---------------------------------------------------------
        // ОБРАБОТКА СЛОЯ
        // ---------------------------------------------------------

        // инвертирование цветов
        public static void Invers(this anLayer layer)
        {
            // массив пикселей слоя и его размеры
            int[,,] DrawPlace = layer.GetDrawingPlace();
            int Width = layer.Width;
            int Heigth = layer.Heigth;

            // циклами перебираем все пиксели изображения
            for (int Y = 0; Y < Heigth; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    // и инвертируем цвет, установленный в RGB составляющих, на обратный (255-R) (255-G) (255-B)
                    DrawPlace[X, Y, 0] = 255 - DrawPlace[X, Y, 0];
                    DrawPlace[X, Y, 1] = 255 - DrawPlace[X, Y, 1];
                    DrawPlace[X, Y, 2] = 255 - DrawPlace[X, Y, 2];
                }
            }
        }

        // функция обработки слоя изображения на основе полученной матрицы и дополнительных параметров
        // corr - коррекция составляющей цвета - после обработки каждого пикселя к каждой его составляющей будет
        // прибавлено данное значение
        // COEFF - коэффициент, реализующий усиление работы фильтра
        // need_count_correction - необходимость корректировки значения полученного пикселя после прохода фильтра
        // если данный параметр установлен, то каждая составляющая цвета, перед тем как быть приведенной к виду 0-255
        // будет разделена на количество произошедших с ней преобразований
        // это необходимо для корректной работы некоторых фильтров
        public static void PixelTransformation(this anLayer layer, float[] mat, int corr, float COEFF, bool need_count_correction)
        {
            // массив пикселей слоя и его размеры
            int[,,] DrawPlace = layer.GetDrawingPlace();
            int Width = layer.Width;
            int Heigth = layer.Heigth;

            // копия исходного изображения: значения соседних пикселей берутся из нее,
            // чтобы уже обработанные пиксели не влияли на результат обработки следующих
            int[,,] Source = (int[,,])DrawPlace.Clone();

            // массив для получения результирующего пикселя
            float[] resault_RGB = new float[3];
            int count = 0;
            // проходим циклом по всем пикселям слоя
            for (int Y = 0; Y < Heigth; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    // цикл по всем составляющим (0-2, т.е. R G B)
                    for (int c = 0, ax = 0, bx = 0; c < 3; c++)
                    {
                        // обнуление составляющей результата
                        resault_RGB[c] = 0;
                        // обнуление счетчика обработок
                        count = 0;
                        // два цикла для захвата области 3х3 вокруг обрабатываемого пикселя
                        for (bx = -1; bx < 2; bx++)
                        {
                            for (ax = -1; ax < 2; ax++)
                            {
                                // если мы не попали в рамки, просто используем центральный пиксель, и продолжаем цикл
                                if (X + ax < 0 || X + ax > Width - 1 || Y + bx < 0 || Y + bx > Heigth - 1)
                                {
                                    // считаем составляющую в одной из точек, используем коэффициент в матрице
                                    // (под номером текущей итерации), коэффициент усиления (COEFF) и прибавляем коррекцию (corr)
                                    resault_RGB[c] += (float)(Source[X, Y, c]) * mat[count] * COEFF + corr;
                                    // счетчик обработок = ячейке матрицы с необходимым коэффициентом
                                    count++;
                                    // продолжаем цикл
                                    continue;
                                }
                                // иначе, если мы укладываемся в изображение (не пересекаем границы), используем соседние пиксели,
                                // корректируем ячейку массива параметрами ax, bx
                                resault_RGB[c] += (float)(Source[X + ax, Y + bx, c]) * mat[count] * COEFF + corr;
                                // счетчик обработок = ячейке матрицы с необходимым коэффициентом
                                count++;
                            }
                        }
                    }
                    // теперь для всех составляющих корректируем цвет
                    for (int c = 0; c < 3; c++)
                    {
                        // если требуется разделить результат до приведения к 0-255, разделив на количество проведенных операций
                        if (count != 0 && need_count_correction)
                        {
                            // выполняем данное деление
                            resault_RGB[c] /= count;
                        }
                        // если значение меньше нуля
                        if (resault_RGB[c] < 0)
                        {
                            // приравниваем к нулю
                            resault_RGB[c] = 0;
                        }
                        // если больше 255
                        if (resault_RGB[c] > 255)
                        {
                            // приравниваем к 255
                            resault_RGB[c] = 255;
                        }
                        // записываем в массив цветов слоя новое значение
                        DrawPlace[X, Y, c] = (int)resault_RGB[c];
                    }
                }
            }
        }
    }
}
