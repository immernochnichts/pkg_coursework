using System;
using System.Drawing;
using System.Windows.Forms;
using lab6_stasyuk;
using Stalker3D;
using Laboratory3D;
using PdaGame;
using lab14_stasyuk;

namespace StalkerOutOfPrimitives
{
    /// <summary>
    /// Часть главной формы, отвечающая за список сцен, открытие сцен
    /// и таймер визуализации.
    /// </summary>
    public partial class Form1
    {
        // меню выбора сцены (в стиле игрового меню)
        private Panel scenesPanel;
        private Label labelScenes;
        private System.Windows.Forms.Button buttonScene2D;
        private System.Windows.Forms.Button buttonScene3D;
        private System.Windows.Forms.Button buttonSceneLab;
        private System.Windows.Forms.Button buttonScenesBack;

        // таймер визуализации, интервал 30 миллисекунд
        private System.Windows.Forms.Timer RenderTimer;

        // 2D сцена: мини-игра в КПК; растровый редактор открывается по кнопке "Снимок" поверх снимка кадра игры
        private PdaGameScene pdaScene;
        private RasterEditorScene scene2D;

        // раздел меню "Управление"
        private Panel controlsPanel;
        private Label labelControls;
        private Label labelControlsHelp;
        private System.Windows.Forms.Button buttonSnapshot;
        private System.Windows.Forms.Button buttonBackToGame;
        private System.Windows.Forms.Button buttonControlsBack;

        // раздел меню "Настройки"
        private Panel settingsPanel;
        private Label labelSettings;
        private Label labelSettingsHelp;
        private System.Windows.Forms.Button buttonImportedModels;
        private System.Windows.Forms.Button buttonSettingsBack;

        // FPS-управление и 3D сцена "Зона"
        private FpsController fps;
        private ZoneScene scene3D;

        // 3D сцена "Лаборатория" с орбитальной камерой
        private LaboratoryScene sceneLab;

        private void InitializeScenes()
        {
            // ---------------------------------------------------------
            // ТАЙМЕР ВИЗУАЛИЗАЦИИ
            // ---------------------------------------------------------
            RenderTimer = new System.Windows.Forms.Timer();
            RenderTimer.Interval = 30;
            RenderTimer.Tick += new EventHandler(RenderTimer_Tick);

            // FPS-управление камерой для 3D сцен
            fps = new FpsController(this, AnT);

            // ---------------------------------------------------------
            // МЕНЮ ВЫБОРА СЦЕНЫ
            // ---------------------------------------------------------
            scenesPanel = new Panel();
            scenesPanel.BackColor = Color.FromArgb(18, 20, 18);
            scenesPanel.BorderStyle = BorderStyle.FixedSingle;
            scenesPanel.Size = new Size(360, 340);
            scenesPanel.Name = "scenesPanel";

            labelScenes = new Label();
            labelScenes.AutoSize = false;
            labelScenes.BackColor = Color.Transparent;
            labelScenes.Font = new Font("Arial", 24F, FontStyle.Bold);
            labelScenes.ForeColor = Color.FromArgb(150, 180, 120);
            labelScenes.Location = new Point(20, 25);
            labelScenes.Size = new Size(318, 45);
            labelScenes.Text = "С Ц Е Н Ы";
            labelScenes.TextAlign = ContentAlignment.MiddleCenter;

            buttonScene2D = CreateMenuButton("2D: КПК", 95, false);
            buttonScene2D.Click += new EventHandler(buttonScene2D_Click);

            buttonScene3D = CreateMenuButton("3D: ЗОНА", 145, false);
            buttonScene3D.Click += new EventHandler(buttonScene3D_Click);

            buttonSceneLab = CreateMenuButton("3D: ЛАБОРАТОРИЯ", 195, false);
            buttonSceneLab.Click += new EventHandler(buttonSceneLab_Click);

            buttonScenesBack = CreateMenuButton("НАЗАД", 245, true);
            buttonScenesBack.Click += new EventHandler(buttonScenesBack_Click);

            scenesPanel.Controls.Add(labelScenes);
            scenesPanel.Controls.Add(buttonScene2D);
            scenesPanel.Controls.Add(buttonScene3D);
            scenesPanel.Controls.Add(buttonSceneLab);
            scenesPanel.Controls.Add(buttonScenesBack);

            scenesPanel.Visible = false;
            this.Controls.Add(scenesPanel);

            // ---------------------------------------------------------
            // МЕНЮ "УПРАВЛЕНИЕ"
            // ---------------------------------------------------------
            controlsPanel = new Panel();
            controlsPanel.BackColor = Color.FromArgb(18, 20, 18);
            controlsPanel.BorderStyle = BorderStyle.FixedSingle;
            controlsPanel.Size = new Size(520, 520);
            controlsPanel.Name = "controlsPanel";

            labelControls = new Label();
            labelControls.AutoSize = false;
            labelControls.BackColor = Color.Transparent;
            labelControls.Font = new Font("Arial", 24F, FontStyle.Bold);
            labelControls.ForeColor = Color.FromArgb(150, 180, 120);
            labelControls.Location = new Point(20, 25);
            labelControls.Size = new Size(478, 45);
            labelControls.Text = "У П Р А В Л Е Н И Е";
            labelControls.TextAlign = ContentAlignment.MiddleCenter;

            buttonSnapshot = CreateMenuButton("СНИМОК (ОТКРЫТЬ В РЕДАКТОРЕ)", 90, false);
            buttonSnapshot.Size = new Size(430, 42);
            buttonSnapshot.Click += new EventHandler(buttonSnapshot_Click);

            buttonBackToGame = CreateMenuButton("ВЕРНУТЬСЯ В ИГРУ КПК", 140, false);
            buttonBackToGame.Size = new Size(430, 42);
            buttonBackToGame.Click += new EventHandler(buttonBackToGame_Click);

            labelControlsHelp = new Label();
            labelControlsHelp.AutoSize = false;
            labelControlsHelp.BackColor = Color.Transparent;
            labelControlsHelp.Font = new Font("Arial", 10F);
            labelControlsHelp.ForeColor = Color.FromArgb(170, 180, 165);
            labelControlsHelp.Location = new Point(45, 200);
            labelControlsHelp.Size = new Size(430, 235);
            labelControlsHelp.Text =
                "Снимок доступен, пока открыта игра в КПК: текущий кадр открывается в растровом редакторе.\n" +
                "Вернуться из редактора к игре можно кнопкой выше или в списке сцен.\n\n" +
                "Игра в КПК: WASD - движение, ЛКМ - стрельба, R - перезарядка (после гибели - новая игра), " +
                "ПКМ + перетаскивание - сдвиг карты, колесо мыши - масштаб, C - вернуть камеру к игроку.\n\n" +
                "Зона: WASD - ходьба, Shift - бег, мышь - обзор, E - взрыв канистры, R - вернуть канистру и коробки.\n\n" +
                "Esc - меню и пауза.";

            buttonControlsBack = CreateMenuButton("НАЗАД", 450, true);
            buttonControlsBack.Size = new Size(430, 42);
            buttonControlsBack.Click += new EventHandler(buttonControlsBack_Click);

            controlsPanel.Controls.Add(labelControls);
            controlsPanel.Controls.Add(buttonSnapshot);
            controlsPanel.Controls.Add(buttonBackToGame);
            controlsPanel.Controls.Add(labelControlsHelp);
            controlsPanel.Controls.Add(buttonControlsBack);

            controlsPanel.Visible = false;
            this.Controls.Add(controlsPanel);

            // ---------------------------------------------------------
            // МЕНЮ "НАСТРОЙКИ"
            // ---------------------------------------------------------
            settingsPanel = new Panel();
            settingsPanel.BackColor = Color.FromArgb(18, 20, 18);
            settingsPanel.BorderStyle = BorderStyle.FixedSingle;
            settingsPanel.Size = new Size(420, 300);
            settingsPanel.Name = "settingsPanel";

            labelSettings = new Label();
            labelSettings.AutoSize = false;
            labelSettings.BackColor = Color.Transparent;
            labelSettings.Font = new Font("Arial", 24F, FontStyle.Bold);
            labelSettings.ForeColor = Color.FromArgb(150, 180, 120);
            labelSettings.Location = new Point(20, 25);
            labelSettings.Size = new Size(378, 45);
            labelSettings.Text = "Н А С Т Р О Й К И";
            labelSettings.TextAlign = ContentAlignment.MiddleCenter;

            buttonImportedModels = CreateMenuButton("", 95, false);
            buttonImportedModels.Size = new Size(330, 42);
            buttonImportedModels.Click += new EventHandler(buttonImportedModels_Click);

            labelSettingsHelp = new Label();
            labelSettingsHelp.AutoSize = false;
            labelSettingsHelp.BackColor = Color.Transparent;
            labelSettingsHelp.Font = new Font("Arial", 10F);
            labelSettingsHelp.ForeColor = Color.FromArgb(170, 180, 165);
            labelSettingsHelp.Location = new Point(45, 150);
            labelSettingsHelp.Size = new Size(330, 70);
            labelSettingsHelp.Text =
                "Импортированные модели (загруженные из файлов OBJ) относятся к сцене \"Зона\". " +
                "Скрытые модели не отображаются, и на их месте можно ходить.";

            buttonSettingsBack = CreateMenuButton("НАЗАД", 235, true);
            buttonSettingsBack.Size = new Size(330, 42);
            buttonSettingsBack.Click += new EventHandler(buttonSettingsBack_Click);

            settingsPanel.Controls.Add(labelSettings);
            settingsPanel.Controls.Add(buttonImportedModels);
            settingsPanel.Controls.Add(labelSettingsHelp);
            settingsPanel.Controls.Add(buttonSettingsBack);

            settingsPanel.Visible = false;
            this.Controls.Add(settingsPanel);
            UpdateImportedModelsButton();
        }

        /// <summary>
        /// Создание кнопки в стиле игрового меню (как кнопки меню паузы).
        /// </summary>
        private System.Windows.Forms.Button CreateMenuButton(string text, int y, bool warm)
        {
            System.Windows.Forms.Button b = new System.Windows.Forms.Button();

            if (warm)
            {
                b.BackColor = Color.FromArgb(55, 42, 40);
                b.FlatAppearance.BorderColor = Color.FromArgb(110, 75, 65);
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(100, 60, 50);
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 55, 50);
                b.ForeColor = Color.FromArgb(210, 195, 190);
            }
            else
            {
                b.BackColor = Color.FromArgb(45, 50, 45);
                b.FlatAppearance.BorderColor = Color.FromArgb(80, 90, 75);
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(80, 95, 70);
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(65, 75, 60);
                b.ForeColor = Color.FromArgb(200, 205, 195);
            }

            b.FlatAppearance.BorderSize = 1;
            b.FlatStyle = FlatStyle.Flat;
            b.Font = new Font("Arial", 11F);
            b.Location = new Point(45, y);
            b.Size = new Size(270, 42);
            b.Text = text;
            b.UseVisualStyleBackColor = false;

            return b;
        }

        // ---------------------------------------------------------
        // СПИСОК СЦЕН
        // ---------------------------------------------------------

        /// <summary>
        /// Показывает список сцен вместо главного меню паузы.
        /// </summary>
        private void ShowScenesPanel()
        {
            pausePanel.Visible = false;

            CenterPausePanel();

            scenesPanel.Visible = true;
            scenesPanel.BringToFront();
            buttonScene2D.Focus();
        }

        // ---------------------------------------------------------
        // РАЗДЕЛ МЕНЮ "НАСТРОЙКИ"
        // ---------------------------------------------------------

        /// <summary>
        /// Показывает раздел "Настройки" вместо главного меню паузы.
        /// </summary>
        private void ShowSettingsPanel()
        {
            pausePanel.Visible = false;
            scenesPanel.Visible = false;
            controlsPanel.Visible = false;

            UpdateImportedModelsButton();

            CenterPausePanel();
            settingsPanel.Visible = true;
            settingsPanel.BringToFront();
            buttonImportedModels.Focus();
        }

        // подпись кнопки зависит от текущего состояния
        private void UpdateImportedModelsButton()
        {
            buttonImportedModels.Text = ImportedModels.Visible
                ? "СКРЫТЬ ИМПОРТИРОВАННЫЕ МОДЕЛИ"
                : "ПОКАЗАТЬ ИМПОРТИРОВАННЫЕ МОДЕЛИ";
        }

        private void buttonImportedModels_Click(object sender, EventArgs e)
        {
            ImportedModels.Visible = !ImportedModels.Visible;
            UpdateImportedModelsButton();
        }

        private void buttonSettingsBack_Click(object sender, EventArgs e)
        {
            settingsPanel.Visible = false;
            pausePanel.Visible = true;
            pausePanel.BringToFront();
            buttonContinue.Focus();
        }

        // ---------------------------------------------------------
        // РАЗДЕЛ МЕНЮ "УПРАВЛЕНИЕ"
        // ---------------------------------------------------------

        /// <summary>
        /// Показывает раздел "Управление". Кнопка "Снимок" доступна только пока открыта игра в КПК.
        /// </summary>
        private void ShowControlsPanel()
        {
            pausePanel.Visible = false;
            scenesPanel.Visible = false;

            buttonSnapshot.Enabled = pdaScene != null && pdaScene.IsOpen;
            buttonBackToGame.Enabled = scene2D != null && scene2D.IsOpen;

            CenterPausePanel();
            controlsPanel.Visible = true;
            controlsPanel.BringToFront();
        }

        private void buttonControlsBack_Click(object sender, EventArgs e)
        {
            controlsPanel.Visible = false;
            pausePanel.Visible = true;
            pausePanel.BringToFront();
            buttonContinue.Focus();
        }

        // снимок будет сделан при ближайшей отрисовке кадра (см. RenderTimer_Tick)
        private void buttonSnapshot_Click(object sender, EventArgs e)
        {
            if (pdaScene == null || !pdaScene.IsOpen)
                return;
            buttonSnapshot.Enabled = false;
            pdaScene.RequestSnapshot();
        }

        private void buttonBackToGame_Click(object sender, EventArgs e)
        {
            OpenScene2D();
        }

        // игра закрывается, растровый редактор открывается со снимком кадра в главном слое
        private void FinishSnapshot()
        {
            byte[] rgb = pdaScene.SnapshotData;
            int width = pdaScene.SnapshotWidth;
            int height = pdaScene.SnapshotHeight;
            pdaScene.ClearSnapshot();
            pdaScene.Close();

            if (scene2D == null)
                scene2D = new RasterEditorScene(mainPanel, AnT);
            scene2D.OpenWithImage(rgb, width, height);

            menuVisible = false;
            pausePanel.Visible = false;
            scenesPanel.Visible = false;
            controlsPanel.Visible = false;
            scene2D.InputEnabled = true;

            AnT.Focus();
        }

        private void buttonScenesBack_Click(object sender, EventArgs e)
        {
            // возврат из списка сцен в главное меню
            scenesPanel.Visible = false;
            pausePanel.Visible = true;
            pausePanel.BringToFront();
            buttonContinue.Focus();
        }

        private void buttonScene2D_Click(object sender, EventArgs e)
        {
            OpenScene2D();
        }

        /// <summary>
        /// Открывает 2D сцену: игру в КПК (растровый редактор, открытый ранее, закрывается; его проект сохраняется).
        /// </summary>
        private void OpenScene2D()
        {
            // 3D сцена закрывается, пока открыта 2D сцена
            if (scene3D != null && scene3D.IsOpen)
                scene3D.Close();
            if (sceneLab != null && sceneLab.IsOpen)
                sceneLab.Close();
            if (scene2D != null && scene2D.IsOpen)
                scene2D.Close();

            if (pdaScene == null)
                pdaScene = new PdaGameScene(AnT, this);

            pdaScene.Open();

            // закрываем игровое меню и возвращаемся к сцене
            menuVisible = false;
            pausePanel.Visible = false;
            scenesPanel.Visible = false;
            controlsPanel.Visible = false;
            pdaScene.InputEnabled = true;

            AnT.Focus();
        }

        private void buttonScene3D_Click(object sender, EventArgs e)
        {
            OpenScene3D();
        }

        /// <summary>
        /// Открывает 3D сцену "Зона" с FPS-управлением.
        /// </summary>
        private void OpenScene3D()
        {
            // 2D сцена закрывается (проект редактора сохраняется)
            if (scene2D != null && scene2D.IsOpen)
                scene2D.Close();
            if (pdaScene != null && pdaScene.IsOpen)
                pdaScene.Close();
            if (sceneLab != null && sceneLab.IsOpen)
                sceneLab.Close();

            if (scene3D == null)
                scene3D = new ZoneScene(AnT, fps);

            scene3D.Open();

            // закрываем игровое меню и возвращаемся к сцене
            menuVisible = false;
            pausePanel.Visible = false;
            scenesPanel.Visible = false;
            scene3D.InputEnabled = true;

            AnT.Focus();
        }

        private void buttonSceneLab_Click(object sender, EventArgs e)
        {
            OpenSceneLab();
        }

        /// <summary>
        /// Открывает 3D сцену "Лаборатория".
        /// </summary>
        private void OpenSceneLab()
        {
            // остальные сцены закрываются
            if (scene2D != null && scene2D.IsOpen)
                scene2D.Close();
            if (pdaScene != null && pdaScene.IsOpen)
                pdaScene.Close();
            if (scene3D != null && scene3D.IsOpen)
                scene3D.Close();

            if (sceneLab == null)
                sceneLab = new LaboratoryScene(AnT, this);

            sceneLab.Open();

            // закрываем игровое меню и возвращаемся к сцене
            menuVisible = false;
            pausePanel.Visible = false;
            scenesPanel.Visible = false;
            sceneLab.InputEnabled = true;

            AnT.Focus();
        }

        /// <summary>
        /// Windows Forms перехватывает клавишу Tab для переключения фокуса, поэтому в событие KeyDown она не попадает.
        /// Здесь она передается сцене "Лаборатория" (выбор активного шара на стендах со столкновениями).
        /// </summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Tab && sceneLab != null && sceneLab.IsOpen && sceneLab.HandleTab())
                return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ---------------------------------------------------------
        // ВИЗУАЛИЗАЦИЯ
        // ---------------------------------------------------------

        // событие Tick таймера
        private void RenderTimer_Tick(object sender, EventArgs e)
        {
            // вызываем функцию рисования активной сцены
            if (pdaScene != null && pdaScene.IsOpen)
            {
                pdaScene.Render();
                // снимок кадра готов: открываем растровый редактор
                if (pdaScene.SnapshotReady)
                    FinishSnapshot();
            }
            else if (scene2D != null && scene2D.IsOpen)
                scene2D.Drawing();
            else if (scene3D != null && scene3D.IsOpen)
                scene3D.Render();
            else if (sceneLab != null && sceneLab.IsOpen)
                sceneLab.Render();
        }
    }
}
