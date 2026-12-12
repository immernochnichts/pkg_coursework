using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace StalkerOutOfPrimitives
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        private Tao.Platform.Windows.SimpleOpenGlControl AnT;

        private System.Windows.Forms.MenuStrip menuStrip;
        private System.Windows.Forms.Panel mainPanel;
        private System.Windows.Forms.Panel pausePanel;

        private System.Windows.Forms.Label labelPause;

        private System.Windows.Forms.Button buttonContinue;
        private System.Windows.Forms.Button buttonScenes;
        private System.Windows.Forms.Button buttonSettings;
        private System.Windows.Forms.Button buttonControls;
        private System.Windows.Forms.Button buttonAbout;
        private System.Windows.Forms.Button buttonExit;

        private System.Windows.Forms.ToolStripMenuItem menuScene;
        private System.Windows.Forms.ToolStripMenuItem menuSceneCurrent;
        private System.Windows.Forms.ToolStripMenuItem menuSceneRestart;

        private System.Windows.Forms.ToolStripMenuItem menuObjects;
        private System.Windows.Forms.ToolStripMenuItem menuView;
        private System.Windows.Forms.ToolStripMenuItem menuPerspective;
        private System.Windows.Forms.ToolStripMenuItem menuOrthographic;

        private System.Windows.Forms.ToolStripMenuItem menuLighting;
        private System.Windows.Forms.ToolStripMenuItem menuEffects;
        private System.Windows.Forms.ToolStripMenuItem menuAnimation;
        private System.Windows.Forms.ToolStripMenuItem menuParticles;

        private System.Windows.Forms.ToolStripMenuItem menuHelp;
        private System.Windows.Forms.ToolStripMenuItem menuAbout;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();

            // =====================================================
            // MAIN PANEL
            // =====================================================

            this.mainPanel = new System.Windows.Forms.Panel();

            // =====================================================
            // OPENGL CONTROL
            // =====================================================

            this.AnT = new Tao.Platform.Windows.SimpleOpenGlControl();

            // =====================================================
            // MENU STRIP
            // =====================================================

            this.menuStrip = new System.Windows.Forms.MenuStrip();

            this.menuScene = new System.Windows.Forms.ToolStripMenuItem();
            this.menuSceneCurrent = new System.Windows.Forms.ToolStripMenuItem();
            this.menuSceneRestart = new System.Windows.Forms.ToolStripMenuItem();

            this.menuObjects = new System.Windows.Forms.ToolStripMenuItem();

            this.menuView = new System.Windows.Forms.ToolStripMenuItem();
            this.menuPerspective = new System.Windows.Forms.ToolStripMenuItem();
            this.menuOrthographic = new System.Windows.Forms.ToolStripMenuItem();

            this.menuLighting = new System.Windows.Forms.ToolStripMenuItem();

            this.menuEffects = new System.Windows.Forms.ToolStripMenuItem();
            this.menuAnimation = new System.Windows.Forms.ToolStripMenuItem();
            this.menuParticles = new System.Windows.Forms.ToolStripMenuItem();

            this.menuHelp = new System.Windows.Forms.ToolStripMenuItem();
            this.menuAbout = new System.Windows.Forms.ToolStripMenuItem();

            // =====================================================
            // PAUSE PANEL
            // =====================================================

            this.pausePanel = new System.Windows.Forms.Panel();

            this.labelPause = new System.Windows.Forms.Label();

            this.buttonContinue = new System.Windows.Forms.Button();
            this.buttonScenes = new System.Windows.Forms.Button();
            this.buttonSettings = new System.Windows.Forms.Button();
            this.buttonControls = new System.Windows.Forms.Button();
            this.buttonAbout = new System.Windows.Forms.Button();
            this.buttonExit = new System.Windows.Forms.Button();

            this.SuspendLayout();
            this.mainPanel.SuspendLayout();
            this.menuStrip.SuspendLayout();
            this.pausePanel.SuspendLayout();

            // =====================================================
            // FORM
            // =====================================================

            this.AutoScaleDimensions =
                new System.Drawing.SizeF(6F, 13F);

            this.AutoScaleMode =
                System.Windows.Forms.AutoScaleMode.Font;

            this.ClientSize =
                new System.Drawing.Size(1280, 720);

            this.MinimumSize =
                new System.Drawing.Size(800, 600);

            this.Name = "Form1";
            this.Text =
                "S.T.A.L.K.E.R. out of primitives";

            this.StartPosition =
                System.Windows.Forms.FormStartPosition.CenterScreen;

            this.FormBorderStyle =
                System.Windows.Forms.FormBorderStyle.Sizable;

            this.KeyPreview = true;

            this.Load +=
                new System.EventHandler(this.Form1_Load);

            // =====================================================
            // MENU STRIP
            // =====================================================

            this.menuStrip.Items.AddRange(
                new System.Windows.Forms.ToolStripItem[]
                {
                    this.menuScene,
                    this.menuObjects,
                    this.menuView,
                    this.menuLighting,
                    this.menuEffects,
                    this.menuHelp
                });

            this.menuStrip.Location =
                new System.Drawing.Point(0, 0);

            this.menuStrip.Name =
                "menuStrip";

            this.menuStrip.Size =
                new System.Drawing.Size(1280, 24);

            this.menuStrip.TabIndex = 0;

            // -----------------------------------------------------
            // СЦЕНА
            // -----------------------------------------------------

            this.menuScene.Text = "Сцена";

            this.menuScene.DropDownItems.AddRange(
                new System.Windows.Forms.ToolStripItem[]
                {
                    this.menuSceneCurrent,
                    this.menuSceneRestart
                });

            this.menuSceneCurrent.Text =
                "Текущая сцена";

            this.menuSceneCurrent.Click +=
                new System.EventHandler(
                    this.menuSceneCurrent_Click);

            this.menuSceneRestart.Text =
                "Перезапустить";

            this.menuSceneRestart.Click +=
                new System.EventHandler(
                    this.menuSceneRestart_Click);

            // -----------------------------------------------------
            // ОБЪЕКТЫ
            // -----------------------------------------------------

            this.menuObjects.Text =
                "Объекты";

            // -----------------------------------------------------
            // ВИД
            // -----------------------------------------------------

            this.menuView.Text =
                "Вид";

            this.menuView.DropDownItems.AddRange(
                new System.Windows.Forms.ToolStripItem[]
                {
                    this.menuPerspective,
                    this.menuOrthographic
                });

            this.menuPerspective.Text =
                "Перспективная проекция";

            this.menuPerspective.Click +=
                new System.EventHandler(
                    this.menuPerspective_Click);

            this.menuOrthographic.Text =
                "Ортогональная проекция";

            this.menuOrthographic.Click +=
                new System.EventHandler(
                    this.menuOrthographic_Click);

            // -----------------------------------------------------
            // ОСВЕЩЕНИЕ
            // -----------------------------------------------------

            this.menuLighting.Text =
                "Освещение";

            this.menuLighting.Click +=
                new System.EventHandler(
                    this.menuLighting_Click);

            // -----------------------------------------------------
            // ЭФФЕКТЫ
            // -----------------------------------------------------

            this.menuEffects.Text =
                "Эффекты";

            this.menuEffects.DropDownItems.AddRange(
                new System.Windows.Forms.ToolStripItem[]
                {
                    this.menuAnimation,
                    this.menuParticles
                });

            this.menuAnimation.Text =
                "Анимация";

            this.menuAnimation.Click +=
                new System.EventHandler(
                    this.menuAnimation_Click);

            this.menuParticles.Text =
                "Система частиц";

            this.menuParticles.Click +=
                new System.EventHandler(
                    this.menuParticles_Click);

            // -----------------------------------------------------
            // СПРАВКА
            // -----------------------------------------------------

            this.menuHelp.Text =
                "Справка";

            this.menuHelp.DropDownItems.Add(
                this.menuAbout);

            this.menuAbout.Text =
                "О программе";

            this.menuAbout.Click +=
                new System.EventHandler(
                    this.menuAbout_Click);

            // =====================================================
            // MAIN PANEL
            // =====================================================

            this.mainPanel.Dock =
                System.Windows.Forms.DockStyle.Fill;

            this.mainPanel.Location =
                new System.Drawing.Point(0, 24);

            this.mainPanel.Name =
                "mainPanel";

            this.mainPanel.Size =
                new System.Drawing.Size(1280, 696);

            this.mainPanel.TabIndex = 1;

            // =====================================================
            // OPENGL CONTROL
            // =====================================================

            this.AnT.AccumBits = ((byte)(0));
            this.AnT.AutoCheckErrors = false;
            this.AnT.AutoFinish = false;
            this.AnT.AutoMakeCurrent = true;
            this.AnT.AutoSwapBuffers = true;

            this.AnT.BackColor =
                System.Drawing.Color.Black;

            this.AnT.ColorBits = ((byte)(32));
            this.AnT.DepthBits = ((byte)(24));

            this.AnT.Dock =
                System.Windows.Forms.DockStyle.Fill;

            this.AnT.Name =
                "AnT";

            this.AnT.StencilBits = ((byte)(0));

            this.AnT.TabIndex = 0;

            this.mainPanel.Controls.Add(this.AnT);

            // =====================================================
            // PAUSE PANEL
            // =====================================================

            this.pausePanel.BackColor =
                System.Drawing.Color.FromArgb(18, 20, 18);

            this.pausePanel.BorderStyle =
                System.Windows.Forms.BorderStyle.FixedSingle;

            this.pausePanel.Size =
                new System.Drawing.Size(360, 430);

            this.pausePanel.Name =
                "pausePanel";

            this.pausePanel.TabIndex = 1;

            // =====================================================
            // PAUSE LABEL
            // =====================================================

            this.labelPause.AutoSize = false;

            this.labelPause.BackColor =
                System.Drawing.Color.Transparent;

            this.labelPause.Font =
                new System.Drawing.Font(
                    "Arial",
                    24F,
                    System.Drawing.FontStyle.Bold);

            this.labelPause.ForeColor =
                System.Drawing.Color.FromArgb(150, 180, 120);

            this.labelPause.Location =
                new System.Drawing.Point(20, 25);

            this.labelPause.Size =
                new System.Drawing.Size(318, 45);

            this.labelPause.Text =
                "М Е Н Ю";

            this.labelPause.TextAlign =
                System.Drawing.ContentAlignment.MiddleCenter;

            // =====================================================
            // BUTTON CONTINUE
            // =====================================================

            this.buttonContinue.BackColor =
                System.Drawing.Color.FromArgb(45, 50, 45);

            this.buttonContinue.FlatAppearance.BorderColor =
                System.Drawing.Color.FromArgb(100, 120, 90);

            this.buttonContinue.FlatAppearance.BorderSize =
                1;

            this.buttonContinue.FlatAppearance.MouseDownBackColor =
                System.Drawing.Color.FromArgb(80, 95, 70);

            this.buttonContinue.FlatAppearance.MouseOverBackColor =
                System.Drawing.Color.FromArgb(65, 75, 60);

            this.buttonContinue.FlatStyle =
                System.Windows.Forms.FlatStyle.Flat;

            this.buttonContinue.Font =
                new System.Drawing.Font(
                    "Arial",
                    11F,
                    System.Drawing.FontStyle.Regular);

            this.buttonContinue.ForeColor =
                System.Drawing.Color.FromArgb(220, 225, 215);

            this.buttonContinue.Location =
                new System.Drawing.Point(45, 95);

            this.buttonContinue.Size =
                new System.Drawing.Size(270, 42);

            this.buttonContinue.Text =
                "ПРОДОЛЖИТЬ";

            this.buttonContinue.UseVisualStyleBackColor =
                false;

            this.buttonContinue.Click +=
                new System.EventHandler(
                    this.buttonContinue_Click);

            // =====================================================
            // BUTTON SCENES
            // =====================================================

            this.buttonScenes.BackColor =
                System.Drawing.Color.FromArgb(45, 50, 45);

            this.buttonScenes.FlatAppearance.BorderColor =
                System.Drawing.Color.FromArgb(80, 90, 75);

            this.buttonScenes.FlatAppearance.BorderSize =
                1;

            this.buttonScenes.FlatAppearance.MouseDownBackColor =
                System.Drawing.Color.FromArgb(80, 95, 70);

            this.buttonScenes.FlatAppearance.MouseOverBackColor =
                System.Drawing.Color.FromArgb(65, 75, 60);

            this.buttonScenes.FlatStyle =
                System.Windows.Forms.FlatStyle.Flat;

            this.buttonScenes.Font =
                new System.Drawing.Font(
                    "Arial",
                    11F);

            this.buttonScenes.ForeColor =
                System.Drawing.Color.FromArgb(200, 205, 195);

            this.buttonScenes.Location =
                new System.Drawing.Point(45, 145);

            this.buttonScenes.Size =
                new System.Drawing.Size(270, 42);

            this.buttonScenes.Text =
                "СЦЕНЫ";

            this.buttonScenes.UseVisualStyleBackColor =
                false;

            this.buttonScenes.Click +=
                new System.EventHandler(
                    this.buttonScenes_Click);

            // =====================================================
            // BUTTON SETTINGS
            // =====================================================

            this.buttonSettings.BackColor =
                System.Drawing.Color.FromArgb(45, 50, 45);

            this.buttonSettings.FlatAppearance.BorderColor =
                System.Drawing.Color.FromArgb(80, 90, 75);

            this.buttonSettings.FlatAppearance.BorderSize =
                1;

            this.buttonSettings.FlatAppearance.MouseDownBackColor =
                System.Drawing.Color.FromArgb(80, 95, 70);

            this.buttonSettings.FlatAppearance.MouseOverBackColor =
                System.Drawing.Color.FromArgb(65, 75, 60);

            this.buttonSettings.FlatStyle =
                System.Windows.Forms.FlatStyle.Flat;

            this.buttonSettings.Font =
                new System.Drawing.Font(
                    "Arial",
                    11F);

            this.buttonSettings.ForeColor =
                System.Drawing.Color.FromArgb(200, 205, 195);

            this.buttonSettings.Location =
                new System.Drawing.Point(45, 195);

            this.buttonSettings.Size =
                new System.Drawing.Size(270, 42);

            this.buttonSettings.Text =
                "НАСТРОЙКИ";

            this.buttonSettings.UseVisualStyleBackColor =
                false;

            this.buttonSettings.Click +=
                new System.EventHandler(
                    this.buttonSettings_Click);

            // =====================================================
            // BUTTON CONTROLS
            // =====================================================

            this.buttonControls.BackColor =
                System.Drawing.Color.FromArgb(45, 50, 45);

            this.buttonControls.FlatAppearance.BorderColor =
                System.Drawing.Color.FromArgb(80, 90, 75);

            this.buttonControls.FlatAppearance.BorderSize =
                1;

            this.buttonControls.FlatAppearance.MouseDownBackColor =
                System.Drawing.Color.FromArgb(80, 95, 70);

            this.buttonControls.FlatAppearance.MouseOverBackColor =
                System.Drawing.Color.FromArgb(65, 75, 60);

            this.buttonControls.FlatStyle =
                System.Windows.Forms.FlatStyle.Flat;

            this.buttonControls.Font =
                new System.Drawing.Font(
                    "Arial",
                    11F);

            this.buttonControls.ForeColor =
                System.Drawing.Color.FromArgb(200, 205, 195);

            this.buttonControls.Location =
                new System.Drawing.Point(45, 245);

            this.buttonControls.Size =
                new System.Drawing.Size(270, 42);

            this.buttonControls.Text =
                "УПРАВЛЕНИЕ";

            this.buttonControls.UseVisualStyleBackColor =
                false;

            this.buttonControls.Click +=
                new System.EventHandler(
                    this.buttonControls_Click);

            // =====================================================
            // BUTTON ABOUT
            // =====================================================

            this.buttonAbout.BackColor =
                System.Drawing.Color.FromArgb(45, 50, 45);

            this.buttonAbout.FlatAppearance.BorderColor =
                System.Drawing.Color.FromArgb(80, 90, 75);

            this.buttonAbout.FlatAppearance.BorderSize =
                1;

            this.buttonAbout.FlatAppearance.MouseDownBackColor =
                System.Drawing.Color.FromArgb(80, 95, 70);

            this.buttonAbout.FlatAppearance.MouseOverBackColor =
                System.Drawing.Color.FromArgb(65, 75, 60);

            this.buttonAbout.FlatStyle =
                System.Windows.Forms.FlatStyle.Flat;

            this.buttonAbout.Font =
                new System.Drawing.Font(
                    "Arial",
                    11F);

            this.buttonAbout.ForeColor =
                System.Drawing.Color.FromArgb(200, 205, 195);

            this.buttonAbout.Location =
                new System.Drawing.Point(45, 295);

            this.buttonAbout.Size =
                new System.Drawing.Size(270, 42);

            this.buttonAbout.Text =
                "О ПРОГРАММЕ";

            this.buttonAbout.UseVisualStyleBackColor =
                false;

            this.buttonAbout.Click +=
                new System.EventHandler(
                    this.buttonAbout_Click);

            // =====================================================
            // BUTTON EXIT
            // =====================================================

            this.buttonExit.BackColor =
                System.Drawing.Color.FromArgb(55, 42, 40);

            this.buttonExit.FlatAppearance.BorderColor =
                System.Drawing.Color.FromArgb(110, 75, 65);

            this.buttonExit.FlatAppearance.BorderSize =
                1;

            this.buttonExit.FlatAppearance.MouseDownBackColor =
                System.Drawing.Color.FromArgb(100, 60, 50);

            this.buttonExit.FlatAppearance.MouseOverBackColor =
                System.Drawing.Color.FromArgb(80, 55, 50);

            this.buttonExit.FlatStyle =
                System.Windows.Forms.FlatStyle.Flat;

            this.buttonExit.Font =
                new System.Drawing.Font(
                    "Arial",
                    11F);

            this.buttonExit.ForeColor =
                System.Drawing.Color.FromArgb(210, 195, 190);

            this.buttonExit.Location =
                new System.Drawing.Point(45, 345);

            this.buttonExit.Size =
                new System.Drawing.Size(270, 42);

            this.buttonExit.Text =
                "ВЫХОД";

            this.buttonExit.UseVisualStyleBackColor =
                false;

            this.buttonExit.Click +=
                new System.EventHandler(
                    this.buttonExit_Click);

            // =====================================================
            // ADD CONTROLS TO PAUSE PANEL
            // =====================================================

            this.pausePanel.Controls.Add(
                this.labelPause);

            this.pausePanel.Controls.Add(
                this.buttonContinue);

            this.pausePanel.Controls.Add(
                this.buttonScenes);

            this.pausePanel.Controls.Add(
                this.buttonSettings);

            this.pausePanel.Controls.Add(
                this.buttonControls);

            this.pausePanel.Controls.Add(
                this.buttonAbout);

            this.pausePanel.Controls.Add(
                this.buttonExit);

            // =====================================================
            // ADD PAUSE PANEL TO MAIN PANEL
            // =====================================================

            // ВАЖНО:
            // pausePanel добавляется ПОСЛЕ AnT.
            // Поэтому он находится поверх OpenGL-контрола.

            //this.mainPanel.Controls.Add(
            //    this.pausePanel);

            // =====================================================
            // ADD CONTROLS TO FORM
            // =====================================================

            this.Controls.Add(this.mainPanel);
            //this.Controls.Add(this.menuStrip);
            this.Controls.Add(this.pausePanel);

            // =====================================================
            // RESUME LAYOUT
            // =====================================================

            this.pausePanel.ResumeLayout(false);

            this.menuStrip.ResumeLayout(false);
            this.menuStrip.PerformLayout();

            this.mainPanel.ResumeLayout(false);

            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}

