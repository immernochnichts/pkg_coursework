using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Collections;
using System.Windows.Forms;
using System.IO;
using Tao.OpenGl;
using Tao.FreeGlut;
using Tao.Platform.Windows;

namespace lab6_stasyuk
{
    /// <summary>
    /// Класс, реализующий "ядро" растрового редактора: управляет слоями, кистями,
    /// цветом, рисованием и визуализацией.
    /// </summary>
    public class anEngine
    {
        // размеры изображения
        private int picture_size_x, picture_size_y;

        // положение полос прокрутки (будет использовано в будущем)
        private int scroll_x, scroll_y;

        // размер оконной части (объекта AnT)
        private int screen_width, screen_height;

        // номер активного слоя
        private int ActiveLayerNom;

        // массив слоев
        private ArrayList Layers = new ArrayList();

        // стандартная кисть
        private anBrush standartBrush;

        // последний установленный цвет
        private Color LastColorInUse = Color.Black;

        // конструктор класса
        public anEngine(int size_x, int size_y, int screen_w, int screen_h)
        {
            // при инициализации экземпляра класса сохраняем настройки
            // размеров элементов и изображения в локальных переменных
            picture_size_x = size_x;
            picture_size_y = size_y;
            screen_width = screen_w;
            screen_height = screen_h;
            // полосы прокрутки пока отсутствуют, поэтому просто обнуляем значение переменных
            scroll_x = 0;
            scroll_y = 0;
            // добавляем новый слой для работы
            Layers.Add(new anLayer(picture_size_x, picture_size_y));
            // номер активного слоя - 0
            ActiveLayerNom = 0;
            // и создаем стандартную кисть
            standartBrush = new anBrush(3, false);
        }

        // функция для установки номера активного слоя
        public void SetActiveLayerNom(int nom)
        {
            // текущий слой больше не будет активным, следовательно надо создать
            // новый дисплейный список для его быстрой визуализации
            ((anLayer)Layers[ActiveLayerNom]).CreateNewList();
            // новый активный слой получает установленный активный цвет предыдущего активного слоя
            ((anLayer)Layers[nom]).SetColor(((anLayer)Layers[ActiveLayerNom]).GetColor());
            // установка номера активного слоя
            ActiveLayerNom = nom;
        }

        // получение активного слоя (используется фильтрами, лабораторная работа №7)
        public anLayer GetActiveLayer()
        {
            return (anLayer)Layers[ActiveLayerNom];
        }

        // установка видимости / невидимости слоя
        public void SetWisibilityLayerNom(int nom, bool visible)
        {
            // функция в методических указаниях пока не реализована
        }

        // рисование текущей кистью
        public void Drawing(int x, int y)
        {
            // транслируем координаты, в которых проходит рисование, стандартной кистью
            ((anLayer)Layers[ActiveLayerNom]).Draw(standartBrush, x, y);
        }

        // визуализация
        public void SwapImage()
        {
            // вызываем функцию визуализации для всех слоев
            for (int ax = 0; ax < Layers.Count; ax++)
            {
                // если этот слой является активным в данный момент
                if (ax == ActiveLayerNom)
                {
                    // вызываем визуализацию данного слоя напрямую
                    ((anLayer)Layers[ax]).RenderImage(false);
                }
                else
                {
                    // вызываем визуализацию слоя из дисплейного списка
                    ((anLayer)Layers[ax]).RenderImage(true);
                }
            }
        }

        // функция установки стандартной кисти, передается только размер
        public void SetStandartBrush(int SizeB)
        {
            standartBrush = new anBrush(SizeB, false);
        }

        // функция установки специальной кисти
        public void SetSpecialBrush(int Nom)
        {
            standartBrush = new anBrush(Nom, true);
        }

        // установка кисти из файла
        public void SetBrushFromFile(string FileName)
        {
            standartBrush = new anBrush(FileName);
        }

        // получение текущей кисти (используется при добавлении сплайнов на слой, лабораторная работа №8)
        public anBrush GetBrush()
        {
            return standartBrush;
        }

        // установка готовой кисти
        public void SetBrush(anBrush brush)
        {
            standartBrush = brush;
        }

        // функция установки активного цвета
        public void SetColor(Color NewColor)
        {
            ((anLayer)Layers[ActiveLayerNom]).SetColor(NewColor);
            LastColorInUse = NewColor;
        }

        // функция добавления слоя
        public void AddLayer()
        {
            // добавляем слой в массив слоев ArrayList
            int AddingLayer = Layers.Add(new anLayer(picture_size_x, picture_size_y));
            // устанавливаем его активным
            SetActiveLayerNom(AddingLayer);
        }

        // функция удаления слоев
        public void RemoveLayer(int nom)
        {
            // если номер корректен (в диапазоне добавленных в ArrayList)
            // и удаляемый слой не единственный
            if (nom < Layers.Count && nom >= 0 && Layers.Count > 1)
            {
                // удаляем дисплейный список удаляемого слоя
                ((anLayer)Layers[nom]).ClearList();
                // удаляем запись о слое
                Layers.RemoveAt(nom);
                // делаем активным слой 0 и передаем ему текущий активный цвет
                // (индекс прежнего активного слоя после удаления может выйти за границы списка,
                // поэтому цвет берем из последнего установленного)
                ActiveLayerNom = 0;
                ((anLayer)Layers[0]).SetColor(LastColorInUse);
            }
        }

        // получение финального изображения (суммирование всех слоев)
        public Bitmap GetFinalImage()
        {
            // заготовка результирующего изображения
            // данное решение не является оптимальным по быстродействию, но при этом является самым простым способом решения задачи
            Bitmap resaultBitmap = new Bitmap(picture_size_x, picture_size_y);
            for (int ax = 0; ax < Layers.Count; ax++)
            {
                // получаем массив пикселей данного слоя
                int[,,] tmp_layer_data = ((anLayer)Layers[ax]).GetDrawingPlace();
                // проходим двумя циклами по информации о пикселях данного слоя
                for (int a = 0; a < picture_size_x; a++)
                {
                    for (int b = 0; b < picture_size_y; b++)
                    {
                        // если пиксель не помечен как "прозрачный"
                        if (tmp_layer_data[a, b, 3] != 1)
                        {
                            // устанавливаем данный пиксель на результирующее изображение
                            resaultBitmap.SetPixel(a, b, Color.FromArgb(tmp_layer_data[a, b, 0], tmp_layer_data[a, b, 1], tmp_layer_data[a, b, 2]));
                        }
                        else
                        {
                            if (ax == 0) // нулевой слой - необходимо закрасить белым отсутствующие пиксели
                            {
                                // закрашиваем белым цветом
                                resaultBitmap.SetPixel(a, b, Color.FromArgb(255, 255, 255));
                            }
                        }
                    }
                }
            }
            // поворачиваем изображение для корректного отображения
            resaultBitmap.RotateFlip(RotateFlipType.Rotate180FlipX);
            // возвращаем результат
            return resaultBitmap;
        }

        // загрузка снимка экрана в активный слой: rgb - 3 байта на пиксель, строки идут снизу вверх (как в glReadPixels).
        // если снимок больше слоя, он уменьшается с сохранением пропорций; размещается в нижнем левом углу
        public void SetImageFromRgb(byte[] rgb, int srcW, int srcH)
        {
            int[,,] place = ((anLayer)Layers[ActiveLayerNom]).GetDrawingPlace();
            double scale = Math.Min(1.0, Math.Min((double)picture_size_x / srcW, (double)picture_size_y / srcH));
            int dw = (int)(srcW * scale);
            int dh = (int)(srcH * scale);
            for (int x = 0; x < dw; x++)
            {
                int sx = Math.Min(srcW - 1, (int)(x / scale));
                for (int y = 0; y < dh; y++)
                {
                    int sy = Math.Min(srcH - 1, (int)(y / scale));
                    int i = (sy * srcW + sx) * 3;
                    place[x, y, 0] = rgb[i];
                    place[x, y, 1] = rgb[i + 1];
                    place[x, y, 2] = rgb[i + 2];
                    place[x, y, 3] = 0;
                }
            }
        }

        // получение изображения для главного слоя
        public void SetImageToMainLayer(Bitmap layer)
        {
            // поворачиваем изображение (чтобы оно корректно отображалось в области редактирования)
            layer.RotateFlip(RotateFlipType.Rotate180FlipX);
            // запоминаем текущий цвет слоя и текущую кисть: на время загрузки используется
            // кисть 1x1, чтобы каждый пиксель изображения переносился ровно в одну точку слоя
            Color savedColor = ((anLayer)Layers[ActiveLayerNom]).GetColor();
            anBrush savedBrush = standartBrush;
            standartBrush = new anBrush(1, false);
            // проходим двумя циклами по всем пикселям изображения, подгруженного в класс Bitmap
            // получая цвет пикселя, устанавливаем его в текущий слой с помощью функции Drawing
            // данный алгоритм является медленным, но простым
            for (int ax = 0; ax < layer.Width; ax++)
            {
                for (int bx = 0; bx < layer.Height; bx++)
                {
                    // получение цвета пикселя изображения
                    SetColor(layer.GetPixel(ax, bx));
                    // отрисовка данного пикселя в слое
                    Drawing(ax, bx);
                }
            }
            // возвращаем прежние цвет и кисть
            standartBrush = savedBrush;
            SetColor(savedColor);
        }
    }
}
