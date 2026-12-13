using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Tao.OpenGl;
using Tao.FreeGlut;
using Tao.Platform.Windows;
using lab14_stasyuk;

namespace StalkerOutOfPrimitives
{
    public partial class Form1 : Form
    {
        private bool menuVisible = false;

        public Form1()
        {
            InitializeComponent();

            this.KeyPreview = true;
            this.KeyDown += new KeyEventHandler(Form1_KeyDown);

            this.Resize += new EventHandler(Form1_Resize);

            // Меню скрыто при запуске
            pausePanel.Visible = false;

            // Меню выбора сцен и таймер визуализации (см. Form1.Scenes.cs)
            InitializeScenes();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // инициализация элемента SimpleOpenGLControl (AnT)
            AnT.InitializeContexts();
            CenterPausePanel();

            // инициализация библиотеки GLUT
            Glut.glutInit();
            // инициализация режима окна
            Glut.glutInitDisplayMode(Glut.GLUT_RGB | Glut.GLUT_DOUBLE | Glut.GLUT_DEPTH);
            // цвет очистки окна (пока сцена не выбрана - черный)
            Gl.glClearColor(0, 0, 0, 1);
            // устанавливаем порт вывода, основываясь на размерах элемента управления AnT
            Gl.glViewport(0, 0, AnT.Width, AnT.Height);
            // устанавливаем проекционную матрицу
            Gl.glMatrixMode(Gl.GL_PROJECTION);
            // очищаем ее
            Gl.glLoadIdentity();
            Glu.gluOrtho2D(0.0, AnT.Width, 0.0, AnT.Height);
            // переходим к объектно-видовой матрице
            Gl.glMatrixMode(Gl.GL_MODELVIEW);

            // запуск таймера визуализации
            RenderTimer.Start();
        }

        /// <summary>
        /// Обработка клавиатуры.
        /// ESC открывает/закрывает игровое меню.
        /// </summary>
        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                TogglePauseMenu();
                e.Handled = true;
            }
        }

        /// <summary>
        /// Открытие/закрытие меню.
        /// </summary>
        private void TogglePauseMenu()
        {
            menuVisible = !menuVisible;

            if (menuVisible)
            {
                scenesPanel.Visible = false;
                controlsPanel.Visible = false;
                settingsPanel.Visible = false;
                pausePanel.Visible = true;

                pausePanel.BringToFront();

                buttonContinue.Focus();

                // Пока открыто меню, рисование в сцене отключено.
            }
            else
            {
                pausePanel.Visible = false;
                scenesPanel.Visible = false;
                controlsPanel.Visible = false;
                settingsPanel.Visible = false;

                AnT.Focus();
            }

            if (scene2D != null)
                scene2D.InputEnabled = !menuVisible;
            if (pdaScene != null)
                pdaScene.InputEnabled = !menuVisible;

            // на время показа меню FPS-управление отключается, курсор возвращается на экран
            if (scene3D != null)
                scene3D.InputEnabled = !menuVisible;
            if (sceneLab != null)
                sceneLab.InputEnabled = !menuVisible;
        }

        /// <summary>
        /// Изменение размера окна.
        /// </summary>
        private void Form1_Resize(object sender, EventArgs e)
        {
            CenterPausePanel();

            // Здесь позднее будет изменение OpenGL viewport
            // и пересчёт проекционной матрицы.
        }

        /// <summary>
        /// Размещение меню по центру окна.
        /// </summary>
        private void CenterPausePanel()
        {
            CenterPanel(pausePanel);
            CenterPanel(scenesPanel);
            CenterPanel(controlsPanel);
            CenterPanel(settingsPanel);
        }

        private void CenterPanel(Panel panel)
        {
            if (panel == null)
                return;

            int x = (mainPanel.ClientSize.Width - panel.Width) / 2;
            int y = (mainPanel.ClientSize.Height - panel.Height) / 2;

            if (x < 0)
                x = 0;

            if (y < 0)
                y = 0;

            panel.Location = new Point(x, y);
        }

        // ---------------------------------------------------------
        // КНОПКИ МЕНЮ
        // ---------------------------------------------------------

        private void buttonContinue_Click(object sender, EventArgs e)
        {
            TogglePauseMenu();
        }

        private void buttonScenes_Click(object sender, EventArgs e)
        {
            // открываем список сцен (см. Form1.Scenes.cs)
            ShowScenesPanel();
        }

        private void buttonSettings_Click(object sender, EventArgs e)
        {
            // раздел "Настройки" (см. Form1.Scenes.cs)
            ShowSettingsPanel();
        }

        private void buttonControls_Click(object sender, EventArgs e)
        {
            // раздел "Управление" (см. Form1.Scenes.cs)
            ShowControlsPanel();
        }

        private void buttonAbout_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "S.T.A.L.K.E.R.: Interactive Zone\n\n" +
                "Курсовой проект по дисциплине\n" +
                "\"Программирование компьютерной графики\".",
                "О программе",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void buttonExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        // ---------------------------------------------------------
        // ВЕРХНЕЕ МЕНЮ
        // ---------------------------------------------------------

        private void menuSceneCurrent_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Текущая сцена.",
                "Сцена",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void menuSceneRestart_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Перезапуск сцены.",
                "Сцена",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void menuPerspective_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Перспективная проекция.",
                "Вид",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void menuOrthographic_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Ортогональная проекция.",
                "Вид",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void menuLighting_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Настройки освещения.",
                "Освещение",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void menuAnimation_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Управление анимацией.",
                "Анимация",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void menuParticles_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Настройки системы частиц.",
                "Эффекты",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void menuAbout_Click(object sender, EventArgs e)
        {
            buttonAbout_Click(sender, e);
        }
    }
}
