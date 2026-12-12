using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using lab6_stasyuk;

namespace lab8_stasyuk
{
    /// <summary>
    /// Пункт меню "Сплайны" растрового редактора (лабораторная работа №8, Стасюк О. Р.).
    /// Пункты: создание сплайна, редактирование сплайна, контур по варианту, очистка.
    /// </summary>
    public class RasterSplinesMenu
    {
        private anSplineEditor splines;

        // функция, возвращающая текущий движок редактора
        private Func<anEngine> GetEngine;

        private ToolStripMenuItem splinesMenuItem;
        private ToolStripMenuItem созданиеСплайнаToolStripMenuItem;
        private ToolStripMenuItem редактированиеСплайнаToolStripMenuItem;
        private ToolStripMenuItem контурПоВариантуToolStripMenuItem;
        private ToolStripMenuItem добавитьНаСлойToolStripMenuItem;
        private ToolStripMenuItem очиститьСплайныToolStripMenuItem;

        public ToolStripMenuItem MenuItem
        {
            get { return splinesMenuItem; }
        }

        public RasterSplinesMenu(anSplineEditor splineEditor, Func<anEngine> engineProvider)
        {
            splines = splineEditor;
            GetEngine = engineProvider;

            splinesMenuItem = new ToolStripMenuItem("Сплайны");
            созданиеСплайнаToolStripMenuItem = new ToolStripMenuItem("Создание сплайна");
            редактированиеСплайнаToolStripMenuItem = new ToolStripMenuItem("Редактирование сплайна");
            контурПоВариантуToolStripMenuItem = new ToolStripMenuItem("Контур по варианту");
            добавитьНаСлойToolStripMenuItem = new ToolStripMenuItem("Добавить сплайны на слой");
            очиститьСплайныToolStripMenuItem = new ToolStripMenuItem("Очистить сплайны");

            созданиеСплайнаToolStripMenuItem.Click += new EventHandler(созданиеСплайнаToolStripMenuItem_Click);
            редактированиеСплайнаToolStripMenuItem.Click += new EventHandler(редактированиеСплайнаToolStripMenuItem_Click);
            контурПоВариантуToolStripMenuItem.Click += new EventHandler(контурПоВариантуToolStripMenuItem_Click);
            добавитьНаСлойToolStripMenuItem.Click += new EventHandler(добавитьНаСлойToolStripMenuItem_Click);
            очиститьСплайныToolStripMenuItem.Click += new EventHandler(очиститьСплайныToolStripMenuItem_Click);

            splinesMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                созданиеСплайнаToolStripMenuItem,
                редактированиеСплайнаToolStripMenuItem,
                контурПоВариантуToolStripMenuItem,
                добавитьНаСлойToolStripMenuItem,
                очиститьСплайныToolStripMenuItem
            });
        }

        // режим создания сплайна
        private void созданиеСплайнаToolStripMenuItem_Click(object sender, EventArgs e)
        {
            splines.SetMode(SplineMode.Create);
        }

        // режим редактирования сплайна
        private void редактированиеСплайнаToolStripMenuItem_Click(object sender, EventArgs e)
        {
            splines.SetMode(SplineMode.Edit);
        }

        // вывод контура по варианту задания
        private void контурПоВариантуToolStripMenuItem_Click(object sender, EventArgs e)
        {
            splines.ShowVariantContour();
        }

        // добавление сплайнов на активный слой (фиксация)
        private void добавитьНаСлойToolStripMenuItem_Click(object sender, EventArgs e)
        {
            splines.ApplyToLayer(GetEngine());
        }

        // удаление всех сплайнов
        private void очиститьСплайныToolStripMenuItem_Click(object sender, EventArgs e)
        {
            splines.Clear();
        }
    }
}
