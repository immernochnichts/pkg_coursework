using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using lab6_stasyuk;

namespace lab10_stasyuk
{
    /// <summary>
    /// Панель управления фракталами (Стасюк О. Р.): выбор режима отрисовки (comboBox1),
    /// глубина геометрического фрактала, кнопка запуска построения, показ/скрытие
    /// изображения и добавление его на слой.
    /// </summary>
    public class RasterFractalPanel
    {
        private anFractal fractal;
        private Func<Size> GetViewSize;
        private Func<anEngine> GetEngine;

        // элемент, в который передается фокус после выбора режима (область вывода AnT)
        private Control focusTarget;

        private Panel panel;
        private Label labelMode;
        private ComboBox comboBox1;
        private Label labelDepth;
        private NumericUpDown numericUpDown1;
        private Button button1;
        private Button button2;
        private Button button3;

        public Panel Panel
        {
            get { return panel; }
        }

        public RasterFractalPanel(anFractal fractalObject, Func<Size> viewSizeProvider, Func<anEngine> engineProvider, Control focusControl)
        {
            fractal = fractalObject;
            GetViewSize = viewSizeProvider;
            GetEngine = engineProvider;
            focusTarget = focusControl;

            panel = new Panel();
            panel.Dock = DockStyle.Top;
            panel.Height = 140;

            labelMode = new Label();
            labelMode.AutoSize = true;
            labelMode.Location = new Point(8, 6);
            labelMode.Text = "Режим отрисовки фрактала:";

            // элемент comboBox1 имеет тип dropDownList
            comboBox1 = new ComboBox();
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.Items.AddRange(new object[]
            {
                "Стандартный (Мандельброт)",
                "Жюлиа (c = 0,34 + 0,05i)",
                "Вариант 20: Z^4 - 1/C, C - точка",
                "Вариант 20: Z^4 - 1/C, C = 0,32 + 0,04i",
                "Снежинка Коха"
            });
            comboBox1.Location = new Point(8, 24);
            comboBox1.Size = new Size(184, 21);
            // устанавливаем первый элемент в comboBox
            comboBox1.SelectedIndex = 0;
            comboBox1.SelectedIndexChanged += new EventHandler(comboBox1_SelectedIndexChanged);

            labelDepth = new Label();
            labelDepth.AutoSize = true;
            labelDepth.Location = new Point(8, 54);
            labelDepth.Text = "Глубина (Коха):";

            numericUpDown1 = new NumericUpDown();
            numericUpDown1.Minimum = 0;
            numericUpDown1.Maximum = 7;
            numericUpDown1.Value = 4;
            numericUpDown1.Location = new Point(110, 50);
            numericUpDown1.Size = new Size(50, 20);

            button1 = new Button();
            button1.Text = "Построить";
            button1.Location = new Point(8, 80);
            button1.Size = new Size(90, 24);
            button1.Click += new EventHandler(button1_Click);

            button2 = new Button();
            button2.Text = "Скрыть";
            button2.Location = new Point(102, 80);
            button2.Size = new Size(90, 24);
            button2.Click += new EventHandler(button2_Click);

            button3 = new Button();
            button3.Text = "Добавить на слой";
            button3.Location = new Point(8, 108);
            button3.Size = new Size(184, 24);
            button3.Click += new EventHandler(button3_Click);

            panel.Controls.Add(labelMode);
            panel.Controls.Add(comboBox1);
            panel.Controls.Add(labelDepth);
            panel.Controls.Add(numericUpDown1);
            panel.Controls.Add(button1);
            panel.Controls.Add(button2);
            panel.Controls.Add(button3);
        }

        // после выбора режима фокус передается в область вывода,
        // чтобы список не перехватывал нажатия клавиш
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            focusTarget.Focus();
        }

        // старт построения фрактала
        private void button1_Click(object sender, EventArgs e)
        {
            Size view = GetViewSize();
            if (view.Width < 2 || view.Height < 2)
                return;
            fractal.Start(comboBox1.SelectedIndex, view.Width, view.Height, (int)numericUpDown1.Value);
            button2.Text = "Скрыть";
            focusTarget.Focus();
        }

        // показ и скрытие изображения фрактала
        private void button2_Click(object sender, EventArgs e)
        {
            if (!fractal.HasImage)
                return;
            fractal.Visible = !fractal.Visible;
            button2.Text = fractal.Visible ? "Скрыть" : "Показать";
            focusTarget.Focus();
        }

        // добавление изображения фрактала на активный слой
        private void button3_Click(object sender, EventArgs e)
        {
            if (!fractal.HasImage)
            {
                MessageBox.Show("Фрактал не построен.", "Внимание!", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            fractal.CopyToLayer(GetEngine().GetActiveLayer());
            button2.Text = "Показать";
            focusTarget.Focus();
        }

        // удаление фрактала (при создании нового проекта)
        public void Reset()
        {
            fractal.Clear();
            button2.Text = "Скрыть";
        }
    }
}
