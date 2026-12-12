using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Text;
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
    /// Кисть растрового редактора (лабораторная работа №6, Стасюк О. Р.).
    /// Хранит маску кисти: красные пиксели RGB(255,0,0) считаются незначимыми
    /// (прозрачными), все остальные - значимыми при рисовании.
    /// </summary>
    public class anBrush
    {
        // объект Bitmap, в котором хранится битовая карта кисти
        public Bitmap myBrush;

        // флаг, сигнализирующий о том, что установленная кисть является ластиком
        private bool IsErase = false;

        // стандартная (квадратная) кисть, с указанием масштаба
        // и флагом закраски узлов
        public anBrush(int Value, bool Special)
        {
            if (!Special)
            {
                myBrush = new Bitmap(Value, Value);
                for (int ax = 0; ax < Value; ax++)
                    for (int bx = 0; bx < Value; bx++)
                        myBrush.SetPixel(0, 0, Color.Black);
                // не является ластиком
                IsErase = false;
            }
            else
            {
                // здесь размещаются предустановленные кисти
                // кисть в виде перекрестия двух линий является кистью по умолчанию
                // на тот случай, если задан не описанный номер кисти
                switch (Value)
                {
                    // специальная кисть по умолчанию
                    default:
                    {
                        myBrush = new Bitmap(5, 5);
                        for (int ax = 0; ax < 5; ax++)
                            for (int bx = 0; bx < 5; bx++)
                                myBrush.SetPixel(ax, bx, Color.Red);
                        myBrush.SetPixel(0, 2, Color.Black);
                        myBrush.SetPixel(1, 2, Color.Black);
                        myBrush.SetPixel(2, 0, Color.Black);
                        myBrush.SetPixel(2, 1, Color.Black);
                        myBrush.SetPixel(2, 2, Color.Black);
                        myBrush.SetPixel(2, 3, Color.Black);
                        myBrush.SetPixel(2, 4, Color.Black);
                        myBrush.SetPixel(3, 2, Color.Black);
                        myBrush.SetPixel(4, 2, Color.Black);
                        // не является ластиком
                        IsErase = false;
                        break;
                    }
                    case 1: // стерка
                    {
                        // создается так же, как и обычная кисть,
                        // но имеет флаг IsErase равный true
                        myBrush = new Bitmap(5, 5);
                        for (int ax = 0; ax < Value; ax++)
                            for (int bx = 0; bx < Value; bx++)
                                myBrush.SetPixel(0, 0, Color.Black);
                        // является ластиком
                        IsErase = true;
                        break;
                    }
                    case 2: // практическое задание: кисть с инициалами и номером группы
                    {
                        myBrush = CreateTextMask("Стасюк О. Р.", "ПРИ-123");
                        // не является ластиком
                        IsErase = false;
                        break;
                    }
                }
            }
        }

        // второй конструктор позволяет загружать кисть из стороннего bmp-файла
        // (пиксели, которые должны стать невидимыми, задаются красным цветом RGB(255,0,0))
        public anBrush(string FromFile)
        {
            string path = Directory.GetCurrentDirectory();
            path += "\\" + FromFile;
            myBrush = new Bitmap(path);
        }

        // функция, которая используется для получения информации
        // о том, является ли данная кисть ластиком
        public bool IsBrushErase()
        {
            return IsErase;
        }

        /// <summary>
        /// Создает маску кисти из двух строк текста (инициалы и номер группы).
        /// Фон маски - красный (незначимые пиксели), буквы - черные (значимые).
        /// Текст выводится без сглаживания, чтобы в маске были только чистые
        /// красные и чистые черные пиксели.
        /// </summary>
        private static Bitmap CreateTextMask(string line1, string line2)
        {
            using (Font f = new Font("Arial", 28, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                // измеряем размер надписи
                SizeF size1, size2;
                using (Bitmap tmp = new Bitmap(1, 1))
                {
                    using (Graphics gm = Graphics.FromImage(tmp))
                    {
                        gm.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                        size1 = gm.MeasureString(line1, f);
                        size2 = gm.MeasureString(line2, f);
                    }
                }
                int pad = 4;
                int w = (int)Math.Ceiling(Math.Max(size1.Width, size2.Width)) + pad * 2;
                int h1 = (int)Math.Ceiling(size1.Height);
                int h2 = (int)Math.Ceiling(size2.Height);
                int h = h1 + h2 + pad * 2;

                Bitmap mask = new Bitmap(w, h);
                using (Graphics g = Graphics.FromImage(mask))
                {
                    // все пиксели - красные (незначимые)
                    g.Clear(Color.Red);
                    g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                    // черные буквы (значимые пиксели)
                    g.DrawString(line1, f, Brushes.Black, pad, pad);
                    g.DrawString(line2, f, Brushes.Black, pad, pad + h1);
                }
                // ось Y в OpenGL направлена вверх, поэтому маску переворачиваем по вертикали,
                // чтобы надпись на экране читалась правильно
                mask.RotateFlip(RotateFlipType.RotateNoneFlipY);
                return mask;
            }
        }
    }
}
