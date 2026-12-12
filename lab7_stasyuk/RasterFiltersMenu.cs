using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using lab6_stasyuk;

namespace lab7_stasyuk
{
    /// <summary>
    /// Пункт меню "Фильтры" растрового редактора (лабораторная работа №7, Стасюк О. Р.).
    /// Содержит пункты: инвертирование цветов, увеличение резкости, размытие,
    /// тиснение, акварелизация. Каждому пункту назначен свой обработчик, который
    /// обращается к движку редактора (ProgrammDrawingEngine).
    /// </summary>
    public class RasterFiltersMenu
    {
        // функция, возвращающая текущий движок редактора (движок пересоздается при создании нового проекта)
        private Func<anEngine> GetEngine;

        // пункт меню "Фильтры" для добавления в меню программы
        private ToolStripMenuItem filtersMenuItem;

        private ToolStripMenuItem инвертироватьЦветаToolStripMenuItem;
        private ToolStripMenuItem увеличитьРезкостьToolStripMenuItem;
        private ToolStripMenuItem размытиеToolStripMenuItem;
        private ToolStripMenuItem тиснениеToolStripMenuItem;
        private ToolStripMenuItem акварелизацияToolStripMenuItem;

        public ToolStripMenuItem MenuItem
        {
            get { return filtersMenuItem; }
        }

        public RasterFiltersMenu(Func<anEngine> engineProvider)
        {
            GetEngine = engineProvider;

            filtersMenuItem = new ToolStripMenuItem("Фильтры");
            инвертироватьЦветаToolStripMenuItem = new ToolStripMenuItem("Инвертировать цвета");
            увеличитьРезкостьToolStripMenuItem = new ToolStripMenuItem("Увеличить резкость");
            размытиеToolStripMenuItem = new ToolStripMenuItem("Размытие");
            тиснениеToolStripMenuItem = new ToolStripMenuItem("Тиснение");
            акварелизацияToolStripMenuItem = new ToolStripMenuItem("Акварелизация");

            инвертироватьЦветаToolStripMenuItem.Click += new EventHandler(инвертироватьЦветаToolStripMenuItem_Click);
            увеличитьРезкостьToolStripMenuItem.Click += new EventHandler(увеличитьРезкостьToolStripMenuItem_Click);
            размытиеToolStripMenuItem.Click += new EventHandler(размытиеToolStripMenuItem_Click);
            тиснениеToolStripMenuItem.Click += new EventHandler(тиснениеToolStripMenuItem_Click);
            акварелизацияToolStripMenuItem.Click += new EventHandler(акварелизацияToolStripMenuItem_Click);

            filtersMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                инвертироватьЦветаToolStripMenuItem,
                увеличитьРезкостьToolStripMenuItem,
                размытиеToolStripMenuItem,
                тиснениеToolStripMenuItem,
                акварелизацияToolStripMenuItem
            });
        }

        private void инвертироватьЦветаToolStripMenuItem_Click(object sender, EventArgs e)
        {
            GetEngine().Filter_0();
        }

        private void увеличитьРезкостьToolStripMenuItem_Click(object sender, EventArgs e)
        {
            GetEngine().Filter_1();
        }

        private void размытиеToolStripMenuItem_Click(object sender, EventArgs e)
        {
            GetEngine().Filter_2();
        }

        private void тиснениеToolStripMenuItem_Click(object sender, EventArgs e)
        {
            GetEngine().Filter_3();
        }

        private void акварелизацияToolStripMenuItem_Click(object sender, EventArgs e)
        {
            GetEngine().Filter_4();
        }
    }
}
