using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace lab9_stasyuk
{
    /// <summary>
    /// Панель выбора осей для геометрических преобразований и обработка клавиш (Стасюк О. Р.).
    /// Клавиши W / S - перенос по выбранной оси, Z / X - масштабирование по выбранной оси,
    /// A / D - поворот вокруг выбранной оси.
    /// </summary>
    public class RasterTransformPanel
    {
        private anTransform transform;

        // элемент, в который передается фокус после выбора оси (область вывода AnT)
        private Control focusTarget;

        private Panel panel;
        private Label labelAxis;
        private ComboBox comboBox1;
        private Label labelRotate;
        private ComboBox comboBox2;
        private Label labelKeys;

        public Panel Panel
        {
            get { return panel; }
        }

        public RasterTransformPanel(anTransform transformation, Control focusControl)
        {
            transform = transformation;
            focusTarget = focusControl;

            panel = new Panel();
            panel.Dock = DockStyle.Top;
            panel.Height = 104;

            // ось переноса и масштабирования
            labelAxis = new Label();
            labelAxis.AutoSize = true;
            labelAxis.Location = new Point(8, 6);
            labelAxis.Text = "Ось переноса и масштаба:";

            comboBox1 = new ComboBox();
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox1.Items.AddRange(new object[] { "X", "Y", "Z" });
            comboBox1.Location = new Point(8, 24);
            comboBox1.Size = new Size(60, 21);
            comboBox1.SelectedIndex = 0;
            comboBox1.SelectedIndexChanged += new EventHandler(comboBox_SelectedIndexChanged);

            // ось вращения
            labelRotate = new Label();
            labelRotate.AutoSize = true;
            labelRotate.Location = new Point(8, 54);
            labelRotate.Text = "Ось вращения:";

            comboBox2 = new ComboBox();
            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.Items.AddRange(new object[] { "X", "Y", "Z" });
            comboBox2.Location = new Point(8, 72);
            comboBox2.Size = new Size(60, 21);
            // по умолчанию плоский поворот выполняется вокруг оси Z
            comboBox2.SelectedIndex = 2;
            comboBox2.SelectedIndexChanged += new EventHandler(comboBox_SelectedIndexChanged);

            // подсказка по клавишам
            labelKeys = new Label();
            labelKeys.AutoSize = true;
            labelKeys.Location = new Point(90, 26);
            labelKeys.Text = "W / S - перенос\nZ / X - масштаб\nA / D - поворот";

            panel.Controls.Add(labelAxis);
            panel.Controls.Add(comboBox1);
            panel.Controls.Add(labelRotate);
            panel.Controls.Add(comboBox2);
            panel.Controls.Add(labelKeys);
        }

        // дополнительное событие для элементов comboBox - если произошло
        // изменение значения - установить фокус в элемент AnT
        // чтобы избежать перехват события нажатия клавиши данным элементом
        private void comboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            // устанавливаем фокус в AnT
            focusTarget.Focus();
        }

        /// <summary>
        /// Обработка нажатия клавиши (аналог обработчика AnT_KeyDown).
        /// Возвращает true, если клавиша обработана как команда преобразования.
        /// Константы переноса, поворота и масштабирования заданы в классе anTransform.
        /// </summary>
        public bool ProcessKey(KeyEventArgs e)
        {
            if (e.Control || e.Alt)
                return false;

            // выбранные оси
            int os = comboBox1.SelectedIndex;
            int osRotate = comboBox2.SelectedIndex;

            // Z и X отвечают за масштабирование
            if (e.KeyCode == Keys.Z)
            {
                // вызов функции, в которой мы реализуем масштабирование -
                // передаем коэффициент масштабирования и выбранную ось
                transform.CreateZoom(anTransform.Scale[os], os);
                return true;
            }
            if (e.KeyCode == Keys.X)
            {
                // обратное масштабирование
                transform.CreateZoom(1.0f / anTransform.Scale[os], os);
                return true;
            }
            // W и S отвечают за перенос
            if (e.KeyCode == Keys.W)
            {
                // вызов функции, в которой мы реализуем перенос -
                // передаем коэффициент переноса и выбранную ось
                transform.CreateTranslate(anTransform.Translate[os], os);
                return true;
            }
            if (e.KeyCode == Keys.S)
            {
                transform.CreateTranslate(-anTransform.Translate[os], os);
                return true;
            }
            // A и D отвечают за поворот
            if (e.KeyCode == Keys.A)
            {
                // вызов функции, в которой мы реализуем поворот -
                // передаем угол поворота и ось вращения
                transform.CreateRotate(anTransform.Alpha, osRotate);
                return true;
            }
            if (e.KeyCode == Keys.D)
            {
                transform.CreateRotate(-anTransform.Alpha, osRotate);
                return true;
            }
            return false;
        }
    }
}
