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
using lab7_stasyuk;
using lab8_stasyuk;
using lab9_stasyuk;
using lab10_stasyuk;

namespace lab6_stasyuk
{
    /// <summary>
    /// "2D сцена": оболочка растрового редактора (лабораторная работа №6, Стасюк О. Р.).
    /// Содержит код оболочки из методических указаний (раздел 6.1 - 6.5):
    /// меню, панели инструментов, список слоев, выбор цвета, обработку мыши,
    /// инициализацию проекции и визуализацию. Интерфейс редактора создается
    /// программно и появляется только при открытии этой сцены.
    /// Область вывода OpenGL - общий элемент AnT главного окна.
    /// </summary>
    public class RasterEditorScene
    {
        // ---------------------------------------------------------
        // ЭЛЕМЕНТЫ ГЛАВНОГО ОКНА, В КОТОРЫХ РАЗМЕЩАЕТСЯ РЕДАКТОР
        // ---------------------------------------------------------
        private Panel mainPanel;
        private SimpleOpenGlControl AnT;

        // ---------------------------------------------------------
        // СОСТОЯНИЕ РЕДАКТОРА
        // ---------------------------------------------------------

        // экземпляр класса движка растрового редактора
        private anEngine ProgrammDrawingEngine;

        // текущий активный слой
        private int ActiveLayer = 0;

        // счетчик слоев
        private int LayersCount = 1;

        // счетчик всех создаваемых слоев для генерации имен
        private int AllLayrsCount = 1;

        // сцена открыта
        private bool isOpen = false;

        // главная форма (для обработки клавиши Enter)
        private Form ownerForm;

        // интерфейс редактора уже создан
        private bool uiBuilt = false;

        /// <summary>Сцена открыта и отображается.</summary>
        public bool IsOpen
        {
            get { return isOpen; }
        }

        /// <summary>
        /// Разрешено ли рисование мышью (отключается, пока открыто игровое меню).
        /// </summary>
        public bool InputEnabled = true;

        // ---------------------------------------------------------
        // ЭЛЕМЕНТЫ ИНТЕРФЕЙСА РЕДАКТОРА
        // ---------------------------------------------------------

        // меню программы: Файл, Рисование, Слои
        private MenuStrip menuStrip1;
        private ToolStripMenuItem файлToolStripMenuItem;
        private ToolStripMenuItem чистыйПроектToolStripMenuItem;
        private ToolStripMenuItem изФайлаToolStripMenuItem;
        private ToolStripMenuItem сохранитьToolStripMenuItem;
        private ToolStripMenuItem выходToolStripMenuItem;
        private ToolStripMenuItem рисованиеToolStripMenuItem;
        private ToolStripMenuItem карандашToolStripMenuItem;
        private ToolStripMenuItem кистьToolStripMenuItem;
        private ToolStripMenuItem стеркаToolStripMenuItem;
        private ToolStripMenuItem инициалыToolStripMenuItem;
        private ToolStripMenuItem слоиToolStripMenuItem;
        private ToolStripMenuItem добавитьСлойToolStripMenuItem;
        private ToolStripMenuItem удалитьСлойToolStripMenuItem;

        // меню "Фильтры" (лабораторная работа №7)
        private RasterFiltersMenu filtersMenu;

        // сплайны (лабораторная работа №8): редактор сплайнов и меню "Сплайны"
        private anSplineEditor splines;
        private RasterSplinesMenu splinesMenu;

        // геометрические преобразования: матрицы и панель выбора осей
        private anTransform transform;
        private RasterTransformPanel transformPanel;

        // фракталы: построение изображения и панель управления
        private anFractal fractal;
        private RasterFractalPanel fractalPanel;

        // левая панель инструментов (кисти)
        private ToolStrip toolStrip1;
        private ToolStripButton toolStripButton1;
        private ToolStripButton toolStripButton2;
        private ToolStripButton toolStripButton3;
        private ToolStripButton toolStripButton6;
        private ToolStripButton toolStripButton7;
        private ToolStripButton toolStripButton8;

        // правая панель: слои и цвет
        private Panel rightPanel;
        private ToolStrip toolStrip2;
        private ToolStripButton toolStripButton4;
        private ToolStripButton toolStripButton5;
        private CheckedListBox LayersControl;
        private Panel colorsPanel;
        private Panel color1;
        private Panel color2;
        private LinkLabel linkLabel1;

        // диалоги
        private ColorDialog changeColor;
        private OpenFileDialog openFileDialog1;
        private SaveFileDialog saveFileDialog1;

        public RasterEditorScene(Panel mainPanel, SimpleOpenGlControl openGlControl)
        {
            this.mainPanel = mainPanel;
            this.AnT = openGlControl;
        }

        // ---------------------------------------------------------
        // ОТКРЫТИЕ СЦЕНЫ, ПРОЕКЦИЯ, ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        /// <summary>
        /// Открывает 2D сцену: серый фон, интерфейс растрового редактора,
        /// проекция и чистый проект (аналог кода Form1_Load из методических указаний).
        /// Повторный вызов при уже открытой сцене ничего не меняет.
        /// </summary>
        public void Open()
        {
            if (isOpen)
                return;

            if (!uiBuilt)
            {
                BuildInterface();
                uiBuilt = true;
            }

            // размещаем элементы интерфейса редактора в главной панели
            // (контрол AnT должен остаться последним в порядке стыковки, чтобы занять
            // всю оставшуюся область, поэтому после добавления он выводится "на передний план")
            mainPanel.SuspendLayout();
            mainPanel.Controls.Add(rightPanel);
            mainPanel.Controls.Add(toolStrip1);
            mainPanel.Controls.Add(menuStrip1);
            AnT.BringToFront();
            mainPanel.ResumeLayout(true);
            mainPanel.PerformLayout();

            // серый фон на весь экран
            Gl.glClearColor(0.6f, 0.6f, 0.6f, 1.0f);

            // проекция, соответствующая размерам элемента AnT
            ApplyProjection();

            // создаем движок растрового редактора и главный слой
            // (при повторном открытии сцены проект сохраняется)
            if (ProgrammDrawingEngine == null)
                CreateCleanProject();

            // обработка мыши и изменения размеров области вывода
            AnT.MouseMove += new MouseEventHandler(AnT_MouseMove);
            AnT.MouseDown += new MouseEventHandler(AnT_MouseDown);
            AnT.MouseUp += new MouseEventHandler(AnT_MouseUp);
            AnT.MouseClick += new MouseEventHandler(AnT_MouseClick);

            // обработка клавиши Enter (переход из режима создания сплайна в режим редактирования)
            // главная форма получает нажатия клавиш до дочерних элементов (KeyPreview)
            ownerForm = mainPanel.FindForm();
            if (ownerForm != null)
                ownerForm.KeyDown += new KeyEventHandler(OwnerForm_KeyDown);
            AnT.Resize += new EventHandler(AnT_Resize);

            isOpen = true;
        }

        /// <summary>
        /// Открывает редактор с новым проектом, в главный слой которого загружен снимок кадра
        /// (rgb - 3 байта на пиксель, строки снизу вверх). Если снимок не помещается в область рисования,
        /// он уменьшается с сохранением пропорций.
        /// </summary>
        public void OpenWithImage(byte[] rgb, int width, int height)
        {
            Open();
            // размеры области вывода изменились после появления панелей редактора
            ApplyProjection();
            CreateCleanProject();
            ProgrammDrawingEngine.SetImageFromRgb(rgb, width, height);
        }

        /// <summary>
        /// Закрывает 2D сцену: убирает интерфейс редактора и отключает обработчики событий.
        /// Проект (слои, сплайны, фрактал) сохраняется до следующего открытия сцены.
        /// </summary>
        public void Close()
        {
            if (!isOpen)
                return;

            AnT.MouseMove -= new MouseEventHandler(AnT_MouseMove);
            AnT.MouseDown -= new MouseEventHandler(AnT_MouseDown);
            AnT.MouseUp -= new MouseEventHandler(AnT_MouseUp);
            AnT.MouseClick -= new MouseEventHandler(AnT_MouseClick);
            AnT.Resize -= new EventHandler(AnT_Resize);
            if (ownerForm != null)
                ownerForm.KeyDown -= new KeyEventHandler(OwnerForm_KeyDown);

            // выходим из режимов создания и редактирования сплайнов
            splines.SetMode(SplineMode.Off);

            mainPanel.SuspendLayout();
            mainPanel.Controls.Remove(rightPanel);
            mainPanel.Controls.Remove(toolStrip1);
            mainPanel.Controls.Remove(menuStrip1);
            mainPanel.ResumeLayout(true);

            isOpen = false;
        }

        /// <summary>
        /// Установка 2D ортогональной проекции: размер видимой области равен размеру
        /// элемента AnT, т.е. координата X на элементе AnT равна координате X в OpenGL,
        /// а координата Y в OpenGL равна AnT.Height - Y'.
        /// </summary>
        private void ApplyProjection()
        {
            if (AnT.Width <= 0 || AnT.Height <= 0)
                return;

            // устанавливаем порт вывода, основываясь на размерах элемента управления AnT
            Gl.glViewport(0, 0, AnT.Width, AnT.Height);
            // устанавливаем проекционную матрицу
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            // очищаем ее
            Gl.glLoadIdentity();
            Glu.gluOrtho2D(0.0, AnT.Width, 0.0, AnT.Height);
            // переходим к объектно-видовой матрице
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
        }

        // при изменении размеров области вывода пересчитываем проекцию
        private void AnT_Resize(object sender, EventArgs e)
        {
            ApplyProjection();
        }

        /// <summary>
        /// Функция рисования (вызывается по событию Tick таймера главного окна).
        /// </summary>
        public void Drawing()
        {
            if (!isOpen)
                return;

            // очистка буфера цвета и буфера глубины
            Gl.glClear(Gl.GL_COLOR_BUFFER_BIT | Gl.GL_DEPTH_BUFFER_BIT);
            // очищение текущей матрицы
            Gl.glLoadIdentity();
            // установка черного цвета
            Gl.glColor3f(0, 0, 0);
            // визуализация изображения из движка
            ProgrammDrawingEngine.SwapImage();
            // изображение фрактала (если построено) выводится поверх слоев
            fractal.Draw();
            // сплайны отображаются поверх изображения
            splines.Draw();
            // дожидаемся завершения визуализации кадра
            Gl.glFlush();
            // сигнал для обновления элемента, реализующего визуализацию
            AnT.Invalidate();
        }

        // ---------------------------------------------------------
        // ОБРАБОТКА МЫШИ
        // ---------------------------------------------------------

        // функция обработчик события движения мыши (событие MouseMove для элемента AnT)
        private void AnT_MouseMove(object sender, MouseEventArgs e)
        {
            if (!InputEnabled)
                return;

            // если включен режим работы со сплайнами, мышь управляет сплайном
            if (splines.Mode != SplineMode.Off)
            {
                splines.MouseMove(e.X, AnT.Height - e.Y);
                return;
            }

            // если нажата левая клавиша мыши
            if (e.Button == MouseButtons.Left)
                ProgrammDrawingEngine.Drawing(e.X, AnT.Height - e.Y);
        }

        // отпечаток кисти в точке нажатия левой клавиши мыши
        // (позволяет поставить одиночный отпечаток, в том числе кистью с инициалами)
        private void AnT_MouseDown(object sender, MouseEventArgs e)
        {
            if (!InputEnabled)
                return;

            if (e.Button != MouseButtons.Left)
                return;

            // в режиме редактирования сплайна нажатие захватывает управляющую точку
            if (splines.Mode != SplineMode.Off)
            {
                splines.MouseDown(e.X, AnT.Height - e.Y);
                return;
            }

            ProgrammDrawingEngine.Drawing(e.X, AnT.Height - e.Y);
        }

        // нажатие клавиши Enter в режиме создания сплайна завершает добавление точек
        // и переключает программу в режим редактирования сплайна
        private void OwnerForm_KeyDown(object sender, KeyEventArgs e)
        {
            // клавиши геометрических преобразований: W/S - перенос, Z/X - масштабирование, A/D - поворот
            if (isOpen && InputEnabled && transformPanel.ProcessKey(e))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (e.KeyCode == Keys.Enter && isOpen && InputEnabled && splines.Mode == SplineMode.Create)
            {
                splines.SetMode(SplineMode.Edit);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        // клавиша мыши отпущена: захваченная точка сплайна освобождается
        private void AnT_MouseUp(object sender, MouseEventArgs e)
        {
            splines.MouseUp();
        }

        // щелчок мыши: в режиме создания сплайна добавляется управляющая точка
        private void AnT_MouseClick(object sender, MouseEventArgs e)
        {
            if (!InputEnabled)
                return;

            if (e.Button == MouseButtons.Left && splines.Mode == SplineMode.Create)
                splines.MouseClick(e.X, AnT.Height - e.Y);
        }

        // ---------------------------------------------------------
        // СОЗДАНИЕ ИНТЕРФЕЙСА
        // ---------------------------------------------------------

        // загрузка иконки, встроенной в сборку как ресурс (папка Icons проекта)
        // если иконку загрузить не удалось, возвращается null и кнопка остается текстовой
        private static Image LoadIcon(string fileName)
        {
            try
            {
                System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
                using (Stream stream = asm.GetManifestResourceStream("icons." + fileName))
                {
                    if (stream == null)
                        return null;
                    using (Image tmp = Image.FromStream(stream))
                    {
                        return new Bitmap(tmp);
                    }
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        // настройка кнопки панели инструментов: иконка (или текст, если иконки нет) и подсказка
        private void SetButtonIcon(ToolStripButton button, string text, string iconFile)
        {
            Image icon = LoadIcon(iconFile);
            if (icon != null)
            {
                button.Image = icon;
                button.DisplayStyle = ToolStripItemDisplayStyle.Image;
            }
            else
            {
                button.Text = text;
                button.DisplayStyle = ToolStripItemDisplayStyle.Text;
            }
        }

        private ToolStripButton CreateToolButton(string text, string iconFile, string toolTip, EventHandler handler)
        {
            ToolStripButton button = new ToolStripButton();
            button.ToolTipText = toolTip;
            button.AutoSize = false;
            button.Size = new Size(40, 40);
            button.Font = new Font("Arial", 7.5F);
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.ImageAlign = ContentAlignment.MiddleCenter;
            SetButtonIcon(button, text, iconFile);
            button.Click += handler;
            return button;
        }

        private void BuildInterface()
        {
            // =====================================================
            // МЕНЮ ПРОГРАММЫ: Файл, Рисование, Слои
            // =====================================================
            menuStrip1 = new MenuStrip();
            menuStrip1.Dock = DockStyle.Top;

            файлToolStripMenuItem = new ToolStripMenuItem("Файл");
            чистыйПроектToolStripMenuItem = new ToolStripMenuItem("Новый проект");
            изФайлаToolStripMenuItem = new ToolStripMenuItem("Из файла");
            сохранитьToolStripMenuItem = new ToolStripMenuItem("Сохранить");
            выходToolStripMenuItem = new ToolStripMenuItem("Выход");
            чистыйПроектToolStripMenuItem.Click += new EventHandler(чистыйПроектToolStripMenuItem_Click);
            изФайлаToolStripMenuItem.Click += new EventHandler(изФайлаToolStripMenuItem_Click);
            сохранитьToolStripMenuItem.Click += new EventHandler(сохранитьToolStripMenuItem_Click);
            выходToolStripMenuItem.Click += new EventHandler(выходToolStripMenuItem_Click);
            файлToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                чистыйПроектToolStripMenuItem,
                изФайлаToolStripMenuItem,
                сохранитьToolStripMenuItem,
                выходToolStripMenuItem
            });

            рисованиеToolStripMenuItem = new ToolStripMenuItem("Рисование");
            карандашToolStripMenuItem = new ToolStripMenuItem("Карандаш");
            кистьToolStripMenuItem = new ToolStripMenuItem("Кисть");
            стеркаToolStripMenuItem = new ToolStripMenuItem("Стерка");
            инициалыToolStripMenuItem = new ToolStripMenuItem("Кисть с инициалами");
            карандашToolStripMenuItem.Click += new EventHandler(карандашToolStripMenuItem_Click);
            кистьToolStripMenuItem.Click += new EventHandler(кистьToolStripMenuItem_Click);
            стеркаToolStripMenuItem.Click += new EventHandler(стеркаToolStripMenuItem_Click);
            инициалыToolStripMenuItem.Click += new EventHandler(инициалыToolStripMenuItem_Click);
            рисованиеToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                карандашToolStripMenuItem,
                кистьToolStripMenuItem,
                стеркаToolStripMenuItem,
                инициалыToolStripMenuItem
            });

            слоиToolStripMenuItem = new ToolStripMenuItem("Слои");
            добавитьСлойToolStripMenuItem = new ToolStripMenuItem("Добавить слой");
            удалитьСлойToolStripMenuItem = new ToolStripMenuItem("Удалить слой");
            добавитьСлойToolStripMenuItem.Click += new EventHandler(добавитьСлойToolStripMenuItem_Click);
            удалитьСлойToolStripMenuItem.Click += new EventHandler(удалитьСлойToolStripMenuItem_Click);
            слоиToolStripMenuItem.DropDownItems.AddRange(new ToolStripItem[]
            {
                добавитьСлойToolStripMenuItem,
                удалитьСлойToolStripMenuItem
            });

            // пункт меню "Фильтры" (лабораторная работа №7)
            filtersMenu = new RasterFiltersMenu(new Func<anEngine>(GetEngine));

            // пункт меню "Сплайны" (лабораторная работа №8)
            splines = new anSplineEditor(new Func<Size>(GetViewSize));
            splinesMenu = new RasterSplinesMenu(splines, new Func<anEngine>(GetEngine));

            // геометрические преобразования
            transform = new anTransform(splines, new Func<Size>(GetViewSize));
            transformPanel = new RasterTransformPanel(transform, AnT);

            // фракталы
            fractal = new anFractal();
            fractalPanel = new RasterFractalPanel(fractal, new Func<Size>(GetViewSize), new Func<anEngine>(GetEngine), AnT);

            menuStrip1.Items.AddRange(new ToolStripItem[]
            {
                файлToolStripMenuItem,
                рисованиеToolStripMenuItem,
                слоиToolStripMenuItem,
                filtersMenu.MenuItem,
                splinesMenu.MenuItem
            });

            // =====================================================
            // ЛЕВАЯ ПАНЕЛЬ ИНСТРУМЕНТОВ (ширина 44 пикселя): кисти
            // =====================================================
            toolStrip1 = new ToolStrip();
            toolStrip1.Dock = DockStyle.Left;
            toolStrip1.LayoutStyle = ToolStripLayoutStyle.VerticalStackWithOverflow;
            toolStrip1.GripStyle = ToolStripGripStyle.Hidden;
            toolStrip1.ImageScalingSize = new Size(32, 32);
            toolStrip1.AutoSize = false;
            toolStrip1.Width = 44;

            toolStripButton1 = CreateToolButton("4x4", "01_pencil.png", "Карандаш (квадратная кисть 4x4)", new EventHandler(toolStripButton1_Click));
            toolStripButton2 = CreateToolButton("Крест", "02_cross.png", "Специальная кисть (перекрестие)", new EventHandler(toolStripButton2_Click));
            toolStripButton3 = CreateToolButton("Файл", "03_brush.png", "Кисть из файла brush-1.bmp", new EventHandler(toolStripButton3_Click));
            toolStripButton6 = CreateToolButton("Ластик", "04_eraser.png", "Ластик", new EventHandler(toolStripButton6_Click));
            toolStripButton7 = CreateToolButton("СОР", "05_initials.png", "Кисть с инициалами и номером группы (Стасюк О. Р., ПРИ-123)", new EventHandler(toolStripButton7_Click));
            toolStripButton8 = CreateToolButton("Контур", "08_contour.png", "Контур по варианту (сплайны)", new EventHandler(toolStripButton8_Click));
            toolStrip1.Items.AddRange(new ToolStripItem[]
            {
                toolStripButton1,
                toolStripButton2,
                toolStripButton3,
                toolStripButton6,
                toolStripButton7,
                toolStripButton8
            });

            // =====================================================
            // ПРАВАЯ ПАНЕЛЬ: слои и выбор цвета
            // =====================================================
            rightPanel = new Panel();
            rightPanel.Dock = DockStyle.Right;
            rightPanel.Width = 200;

            // панель инструментов слоев: добавить / удалить слой
            toolStrip2 = new ToolStrip();
            toolStrip2.Dock = DockStyle.Top;
            toolStrip2.GripStyle = ToolStripGripStyle.Hidden;
            toolStrip2.ImageScalingSize = new Size(32, 32);
            toolStripButton4 = new ToolStripButton();
            toolStripButton4.ToolTipText = "Добавить слой";
            SetButtonIcon(toolStripButton4, "+ Слой", "06_layer_add.png");
            toolStripButton4.Click += new EventHandler(toolStripButton4_Click);
            toolStripButton5 = new ToolStripButton();
            toolStripButton5.ToolTipText = "Удалить слой";
            SetButtonIcon(toolStripButton5, "- Слой", "07_layer_del.png");
            toolStripButton5.Click += new EventHandler(toolStripButton5_Click);
            toolStrip2.Items.AddRange(new ToolStripItem[]
            {
                toolStripButton4,
                toolStripButton5
            });

            // элементы установки текущего цвета: color1, color2, "поменять"
            colorsPanel = new Panel();
            colorsPanel.Dock = DockStyle.Top;
            colorsPanel.Height = 64;

            color1 = new Panel();
            color1.Size = new Size(30, 30);
            color1.Location = new Point(14, 8);
            color1.BackColor = Color.Black;
            color1.BorderStyle = BorderStyle.FixedSingle;
            color1.MouseClick += new MouseEventHandler(color1_MouseClick);

            color2 = new Panel();
            color2.Size = new Size(30, 30);
            color2.Location = new Point(30, 24);
            color2.BackColor = Color.White;
            color2.BorderStyle = BorderStyle.FixedSingle;

            linkLabel1 = new LinkLabel();
            linkLabel1.Text = "поменять";
            linkLabel1.AutoSize = true;
            linkLabel1.Location = new Point(80, 24);
            linkLabel1.LinkClicked += new LinkLabelLinkClickedEventHandler(linkLabel1_LinkClicked);

            // color1 добавляется первым, чтобы находиться поверх color2
            colorsPanel.Controls.Add(color1);
            colorsPanel.Controls.Add(color2);
            colorsPanel.Controls.Add(linkLabel1);

            // список слоев
            LayersControl = new CheckedListBox();
            LayersControl.Dock = DockStyle.Fill;
            LayersControl.SelectedValueChanged += new EventHandler(LayersControl_SelectedValueChanged);

            // порядок добавления определяет порядок стыковки: сначала панель инструментов,
            // затем панель цвета, список слоев занимает остаток
            rightPanel.Controls.Add(LayersControl);
            rightPanel.Controls.Add(fractalPanel.Panel);
            rightPanel.Controls.Add(transformPanel.Panel);
            rightPanel.Controls.Add(colorsPanel);
            rightPanel.Controls.Add(toolStrip2);
            LayersControl.BringToFront();

            // =====================================================
            // ДИАЛОГИ
            // =====================================================
            changeColor = new ColorDialog();

            openFileDialog1 = new OpenFileDialog();
            openFileDialog1.Filter = "Изображения (*.jpg;*.jpeg;*.bmp;*.png)|*.jpg;*.jpeg;*.bmp;*.png|Все файлы (*.*)|*.*";

            saveFileDialog1 = new SaveFileDialog();
            saveFileDialog1.Filter = "JPEG (*.jpg)|*.jpg";
            saveFileDialog1.DefaultExt = "jpg";
        }

        // ---------------------------------------------------------
        // ПРОЕКТ: СОЗДАНИЕ ЧИСТОГО ПРОЕКТА
        // ---------------------------------------------------------

        // возвращает размер области вывода (для построения контура сплайнами)
        private Size GetViewSize()
        {
            return new Size(AnT.Width, AnT.Height);
        }

        // возвращает текущий движок редактора (для меню "Фильтры")
        private anEngine GetEngine()
        {
            return ProgrammDrawingEngine;
        }

        // создание нового движка (старый остается сборщику мусора) и
        // повторная инициализация нулевого слоя в списке слоев
        private void CreateCleanProject()
        {
            // просто создаем чистый проект
            ProgrammDrawingEngine = new anEngine(AnT.Width, AnT.Height, AnT.Width, AnT.Height);
            // очищаем информацию о добавленных ранее слоях
            LayersControl.Items.Clear();
            // вновь инициализируем нулевой слой:
            // текущий активный слой
            ActiveLayer = 0;
            // счетчик слоев
            LayersCount = 1;
            // счетчик всех создаваемых слоев для генерации имен
            AllLayrsCount = 1;
            // добавление элемента, отвечающего за управление главным слоем, в объект LayersControl
            LayersControl.Items.Add("Главный слой", true);
            // передаем в движок цвет, выбранный на панели
            ProgrammDrawingEngine.SetColor(color1.BackColor);
            // удаляем сплайны и фрактал
            splines.Clear();
            fractalPanel.Reset();
        }

        // ---------------------------------------------------------
        // КНОПКИ ЛЕВОЙ ПАНЕЛИ ИНСТРУМЕНТОВ (КИСТИ)
        // ---------------------------------------------------------

        private void toolStripButton1_Click(object sender, EventArgs e)
        {
            // устанавливаем стандартную кисть 4х4
            splines.SetMode(SplineMode.Off);
            ProgrammDrawingEngine.SetStandartBrush(4);
        }

        private void toolStripButton2_Click(object sender, EventArgs e)
        {
            // устанавливаем специальную кисть
            splines.SetMode(SplineMode.Off);
            ProgrammDrawingEngine.SetSpecialBrush(0);
        }

        private void toolStripButton3_Click(object sender, EventArgs e)
        {
            // установить кисть из файла
            // (файл brush-1.bmp должен находиться в папке запуска программы)
            try
            {
                splines.SetMode(SplineMode.Off);
                ProgrammDrawingEngine.SetBrushFromFile("brush-1.bmp");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить кисть из файла brush-1.bmp.\n" + ex.Message,
                    "Внимание!", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // обработка кнопки "ластик" на левой панели инструментов
        private void toolStripButton6_Click(object sender, EventArgs e)
        {
            // установка кисти-ластика
            splines.SetMode(SplineMode.Off);
            ProgrammDrawingEngine.SetSpecialBrush(1);
        }

        // практическое задание: кисть, рисующая инициалы и номер группы
        private void toolStripButton7_Click(object sender, EventArgs e)
        {
            splines.SetMode(SplineMode.Off);
            ProgrammDrawingEngine.SetSpecialBrush(2);
        }

        // индивидуальное задание (лабораторная работа №8): вывод контура с помощью сплайнов
        private void toolStripButton8_Click(object sender, EventArgs e)
        {
            splines.ShowVariantContour();
        }

        // ---------------------------------------------------------
        // КНОПКИ ПРАВОЙ ПАНЕЛИ ИНСТРУМЕНТОВ (СЛОИ)
        // ---------------------------------------------------------

        // дублирование создания слоя
        private void toolStripButton4_Click(object sender, EventArgs e)
        {
            добавитьСлойToolStripMenuItem_Click(sender, e);
        }

        // дублирование удаления слоя
        private void toolStripButton5_Click(object sender, EventArgs e)
        {
            удалитьСлойToolStripMenuItem_Click(sender, e);
        }

        // ---------------------------------------------------------
        // ЭЛЕМЕНТЫ МЕНЮ "РИСОВАНИЕ"
        // ---------------------------------------------------------

        // дублирование установки кисти "карандаш" из меню "рисование"
        private void карандашToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // вызываем уже существующую функцию
            toolStripButton1_Click(sender, e);
        }

        // дублирование установки кисти "кисть" из меню "рисование"
        private void кистьToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // вызываем уже существующую функцию
            toolStripButton3_Click(sender, e);
        }

        // дублирование установки кисти "ластик" из меню "рисование"
        private void стеркаToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // вызываем уже существующую функцию
            toolStripButton6_Click(sender, e);
        }

        // практическое задание: пункт меню для активации кисти с инициалами
        private void инициалыToolStripMenuItem_Click(object sender, EventArgs e)
        {
            toolStripButton7_Click(sender, e);
        }

        // ---------------------------------------------------------
        // СЛОИ
        // ---------------------------------------------------------

        // функция добавления слоя
        private void добавитьСлойToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // счетчик созданных слоев
            LayersCount++;
            // вызываем функцию добавления слоя в движке графического редактора
            ProgrammDrawingEngine.AddLayer();
            // добавляем слой, генерируем имя "Слой N" в объекте LayersControl
            // обязательно после функции ProgrammDrawingEngine.AddLayer();,
            // иначе произойдет попытка установки активного цвета для еще не существующего слоя
            int AddingLayerNom = LayersControl.Items.Add("Слой" + LayersCount.ToString(), false);
            // выделяем его
            LayersControl.SelectedIndex = AddingLayerNom;
            // устанавливаем его как активный
            ActiveLayer = AddingLayerNom;
        }

        // функция удаления слоя
        private void удалитьСлойToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // запрашиваем подтверждение действия с помощью messageBox
            DialogResult res = MessageBox.Show("Будет удален текущий активный слой, действительно продолжить?", "Внимание!", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            // если пользователь нажал кнопку "ДА" в окне подтверждения
            if (res == DialogResult.Yes)
            {
                // если удаляемый слой - начальный
                if (ActiveLayer == 0)
                {
                    // сообщаем о невозможности удаления
                    MessageBox.Show("Вы не можете удалить нулевой слой.", "Внимание!", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                }
                else
                {
                    // уменьшаем значение счетчика слоев
                    LayersCount--;
                    // сохраняем номер удаляемого слоя, т.к. SelectedIndex изменится после операций в LayersControl
                    int LayerNomForDel = LayersControl.SelectedIndex;
                    if (LayerNomForDel < 0)
                        LayerNomForDel = ActiveLayer;
                    // удаляем запись в элементе LayersControl (с индексом LayerNomForDel - текущим выделенным слоем)
                    LayersControl.Items.RemoveAt(LayerNomForDel);
                    // устанавливаем выделенным слоем - нулевой (главный слой)
                    LayersControl.SelectedIndex = 0;
                    // помечаем активный слой - нулевой
                    ActiveLayer = 0;
                    // помечаем галочкой нулевой слой
                    LayersControl.SetItemCheckState(0, CheckState.Checked);
                    // вызываем функцию удаления слоя в движке программы
                    ProgrammDrawingEngine.RemoveLayer(LayerNomForDel);
                }
            }
        }

        // данная функция обрабатывает изменения значения элементов LayersControl
        private void LayersControl_SelectedValueChanged(object sender, EventArgs e)
        {
            // если отметили новый слой, необходимо снять галочку выделения со старого
            if (LayersControl.SelectedIndex != ActiveLayer)
            {
                // если выделенный индекс является корректным (больше либо равен нулю и входит в диапазон элементов)
                if (LayersControl.SelectedIndex != -1 && ActiveLayer < LayersControl.Items.Count)
                {
                    // снимаем галочку с предыдущего активного слоя
                    LayersControl.SetItemCheckState(ActiveLayer, CheckState.Unchecked);
                    // сохраняем новый индекс выделенного элемента
                    ActiveLayer = LayersControl.SelectedIndex;
                    // помечаем галочкой новый активный слой
                    LayersControl.SetItemCheckState(LayersControl.SelectedIndex, CheckState.Checked);
                    // посылаем движку программы сигнал об изменении активного слоя
                    ProgrammDrawingEngine.SetActiveLayerNom(ActiveLayer);
                }
            }
        }

        // ---------------------------------------------------------
        // ВЫБОР ЦВЕТА
        // ---------------------------------------------------------

        // обмен значений цветов
        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // временное хранение цвета элемента color1
            Color tmp = color1.BackColor;
            // замена:
            color1.BackColor = color2.BackColor;
            color2.BackColor = tmp;
            // передача нового цвета в ядро растрового редактора
            ProgrammDrawingEngine.SetColor(color1.BackColor);
        }

        // функция установки нового цвета с помощью диалогового окна выбора цвета
        private void color1_MouseClick(object sender, MouseEventArgs e)
        {
            // если цвет успешно выбран
            if (changeColor.ShowDialog() == DialogResult.OK)
            {
                // установить данный цвет
                color1.BackColor = changeColor.Color;
                // и передать его в класс anEngine для установки активным цветом текущего слоя
                ProgrammDrawingEngine.SetColor(color1.BackColor);
            }
        }

        // ---------------------------------------------------------
        // МЕНЮ "ФАЙЛ"
        // ---------------------------------------------------------

        // сохранение результирующего изображения в jpg-файл
        // возвращает true, если файл был сохранен
        private bool SaveFinalImage()
        {
            // открываем окно сохранения файла и, если имя файла указано и DialogResult вернуло сигнал об успешном нажатии кнопки ОК
            if (saveFileDialog1.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // получаем результирующее изображение слоя
                    Bitmap ToSave = ProgrammDrawingEngine.GetFinalImage();
                    // сохраняем, используя имя файла, указанное в диалоговом окне сохранения файла
                    ToSave.Save(saveFileDialog1.FileName, System.Drawing.Imaging.ImageFormat.Jpeg);
                    ToSave.Dispose();
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Не удалось сохранить изображение.\n" + ex.Message,
                        "Внимание!", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            return false;
        }

        // функция создания нового проекта для рисования
        private void чистыйПроектToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // вызываем диалог подтверждения
            DialogResult reslt = MessageBox.Show("В данный момент проект уже начат, сохранить изменения перед закрытием проекта?", "Внимание!", MessageBoxButtons.YesNoCancel);
            // в зависимости от результата нажатия кнопки пользователем в окне MessageBox
            switch (reslt)
            {
                // если отказ пользователя
                case DialogResult.No:
                {
                    // просто создаем чистый проект
                    CreateCleanProject();
                    break;
                }
                case DialogResult.Cancel:
                {
                    // возвращаемся
                    return;
                }
                case DialogResult.Yes:
                {
                    // сохраняем результат и, если сохранение прошло успешно, начинаем новый проект
                    if (SaveFinalImage())
                    {
                        CreateCleanProject();
                    }
                    else
                    {
                        // если сохранение не завершилось нормально (скорее всего пользователь закрыл окно сохранения файла)
                        // возвращаемся в проект
                        return;
                    }
                    break;
                }
            }
        }

        // загрузка выбранного изображения в новый проект
        private void LoadImageToNewProject()
        {
            // просто создаем проект, подгружая изображение
            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                // проверяем существование файла
                if (System.IO.File.Exists(openFileDialog1.FileName))
                {
                    Bitmap ToLoad;
                    try
                    {
                        // загружаем изображение в экземпляр класса Bitmap
                        ToLoad = new Bitmap(openFileDialog1.FileName);
                    }
                    catch (Exception)
                    {
                        MessageBox.Show("Не удалось открыть файл как изображение.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                        return;
                    }
                    // если размер изображения некорректен
                    if (ToLoad.Width > AnT.Width || ToLoad.Height > AnT.Height)
                    {
                        // сообщаем пользователю об ошибке
                        MessageBox.Show("Извините, но размер изображения превышает размеры области рисования", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                        ToLoad.Dispose();
                        // возвращаемся к функции
                        return;
                    }
                    // если размер был меньше области редактирования программы
                    // создаем новый экземпляр класса anEngine (и сбрасываем список слоев)
                    CreateCleanProject();
                    // копируем изображение в нижний левый угол рабочей области
                    ProgrammDrawingEngine.SetImageToMainLayer(ToLoad);
                    ToLoad.Dispose();
                }
            }
        }

        // загрузка изображения в рабочую область программы
        private void изФайлаToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // вызываем диалог подтверждения
            DialogResult reslt = MessageBox.Show("В данный момент проект уже начат, сохранить изменения перед закрытием проекта?", "Внимание!", MessageBoxButtons.YesNoCancel);
            switch (reslt)
            {
                // если отказ пользователя
                case DialogResult.No:
                {
                    // просто создаем проект, подгружая изображение
                    LoadImageToNewProject();
                    break;
                }
                case DialogResult.Cancel:
                {
                    // возвращаемся
                    return;
                }
                case DialogResult.Yes:
                {
                    // сохраняем результат и, если сохранение прошло успешно,
                    // создаем проект, подгружая изображение
                    if (SaveFinalImage())
                    {
                        LoadImageToNewProject();
                    }
                    else
                    {
                        return;
                    }
                    break;
                }
            }
        }

        // обработка нажатия кнопки "сохранить" в меню "файл"
        private void сохранитьToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveFinalImage();
        }

        private void выходToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}
