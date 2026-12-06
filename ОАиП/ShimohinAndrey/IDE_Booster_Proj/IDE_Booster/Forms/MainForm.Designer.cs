using System.Xml;

namespace IDE_Booster
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer? components = null;

        private Button selectButton = null!;
        private Button launchButton = null!;
        private Label nameLabel = null!;
        private Label pathLabel = null!;
        private Button boostButton = null!;
        private Button stopButton = null!;
        private Label statusLabel = null!;
        private Label cpuLabel = null!;
        private Label ramLabel = null!;
        private Label processCountLabel = null!;
        private Button findIdeButton = null!;
        private ComboBox ideComboBox = null!;
        private ProgressBar cpuProgressBar = null!;
        private ProgressBar ramProgressBar = null!;
        private Label processMonitorLabel = null!;
        private ListView processListView = null!;
        private Button backgroundProcessesButton = null!;
        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            selectButton = new Button();
            launchButton = new Button();
            nameLabel = new Label();
            pathLabel = new Label();
            boostButton = new Button();
            stopButton = new Button();
            statusLabel = new Label();
            cpuLabel = new Label();
            ramLabel = new Label();
            processCountLabel = new Label();
            cpuProgressBar = new ProgressBar();
            ramProgressBar = new ProgressBar();
            findIdeButton = new Button();
            ideComboBox = new ComboBox();
            processMonitorLabel = new Label();
            processListView = new ListView();
            backgroundProcessesButton = new Button();
            SuspendLayout();
            // 
            // selectButton
            // 
            selectButton.Location = new Point(26, 26);
            selectButton.Name = "selectButton";
            selectButton.Size = new Size(131, 34);
            selectButton.TabIndex = 0;
            selectButton.Text = "Выбрать IDE";
            selectButton.UseVisualStyleBackColor = true;
            selectButton.Click += selectButton_Click;
            // 
            // launchButton
            // 
            launchButton.Location = new Point(175, 26);
            launchButton.Name = "launchButton";
            launchButton.Size = new Size(131, 34);
            launchButton.TabIndex = 1;
            launchButton.Text = "Запустить IDE";
            launchButton.UseVisualStyleBackColor = true;
            launchButton.Click += launchButton_Click;
            // 
            // nameLabel
            // 
            nameLabel.AutoSize = true;
            nameLabel.Location = new Point(26, 85);
            nameLabel.Name = "nameLabel";
            nameLabel.Size = new Size(99, 17);
            nameLabel.TabIndex = 2;
            nameLabel.Text = "IDE не выбрана";
            // 
            // pathLabel
            // 
            pathLabel.AutoSize = true;
            pathLabel.Location = new Point(26, 110);
            pathLabel.Name = "pathLabel";
            pathLabel.Size = new Size(112, 17);
            pathLabel.TabIndex = 3;
            pathLabel.Text = "Путь: отсутствует";
            // 
            // boostButton
            // 
            boostButton.Location = new Point(26, 162);
            boostButton.Name = "boostButton";
            boostButton.Size = new Size(131, 34);
            boostButton.TabIndex = 4;
            boostButton.Text = "Запустить буст";
            boostButton.UseVisualStyleBackColor = true;
            boostButton.Click += boostButton_Click;
            // 
            // stopButton
            // 
            stopButton.Location = new Point(175, 162);
            stopButton.Name = "stopButton";
            stopButton.Size = new Size(131, 34);
            stopButton.TabIndex = 5;
            stopButton.Text = "Остановить буст";
            stopButton.UseVisualStyleBackColor = true;
            stopButton.Click += stopButton_Click;
            // 
            // statusLabel
            // 
            statusLabel.AutoSize = true;
            statusLabel.Location = new Point(26, 212);
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new Size(110, 17);
            statusLabel.TabIndex = 6;
            statusLabel.Text = "Статус: ожидание";
            // 
            // cpuLabel
            // 
            cpuLabel.AutoSize = true;
            cpuLabel.Location = new Point(26, 264);
            cpuLabel.Name = "cpuLabel";
            cpuLabel.Size = new Size(135, 17);
            cpuLabel.TabIndex = 7;
            cpuLabel.Text = "Процессор: ожидание";
            // 
            // ramLabel
            // 
            ramLabel.AutoSize = true;
            ramLabel.Location = new Point(26, 314);
            ramLabel.Name = "ramLabel";
            ramLabel.Size = new Size(193, 17);
            ramLabel.TabIndex = 9;
            ramLabel.Text = "Оперативная память: ожидание";
            // 
            // processCountLabel
            // 
            processCountLabel.AutoSize = true;
            processCountLabel.Location = new Point(26, 366);
            processCountLabel.Name = "processCountLabel";
            processCountLabel.Size = new Size(131, 17);
            processCountLabel.TabIndex = 11;
            processCountLabel.Text = "Процессы: ожидание";
            // 
            // cpuProgressBar
            // 
            cpuProgressBar.Location = new Point(26, 285);
            cpuProgressBar.Name = "cpuProgressBar";
            cpuProgressBar.Size = new Size(306, 17);
            cpuProgressBar.TabIndex = 8;
            // 
            // ramProgressBar
            // 
            ramProgressBar.Location = new Point(26, 336);
            ramProgressBar.Name = "ramProgressBar";
            ramProgressBar.Size = new Size(306, 17);
            ramProgressBar.TabIndex = 10;
            // 
            // findIdeButton
            // 
            findIdeButton.Location = new Point(400, 155);
            findIdeButton.Name = "findIdeButton";
            findIdeButton.Size = new Size(150, 35);
            findIdeButton.TabIndex = 0;
            findIdeButton.Text = "Найти IDE";
            findIdeButton.UseVisualStyleBackColor = true;
            findIdeButton.Click += findIdeButton_Click;
            // 
            // ideComboBox
            // 
            ideComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            ideComboBox.Location = new Point(26, 131);
            ideComboBox.Name = "ideComboBox";
            ideComboBox.Size = new Size(350, 25);
            ideComboBox.TabIndex = 1;
            ideComboBox.SelectedIndexChanged += ideComboBox_SelectedIndexChanged;
            // 
            // processMonitorLabel
            // 
            processMonitorLabel.AutoSize = true;
            processMonitorLabel.Location = new Point(620, 20);
            processMonitorLabel.Name = "processMonitorLabel";
            processMonitorLabel.Size = new Size(122, 17);
            processMonitorLabel.TabIndex = 1;
            processMonitorLabel.Text = "Монитор процессов";
            // 
            // processListView
            // 
            processListView.FullRowSelect = true;
            processListView.GridLines = true;
            processListView.Location = new Point(620, 50);
            processListView.MultiSelect = false;
            processListView.Name = "processListView";
            processListView.Size = new Size(570, 470);
            processListView.TabIndex = 2;
            processListView.UseCompatibleStateImageBehavior = false;
            processListView.View = View.Details;
            // 
            // backgroundProcessesButton
            // 
            backgroundProcessesButton.Location = new Point(400, 205);
            backgroundProcessesButton.Name = "backgroundProcessesButton";
            backgroundProcessesButton.Size = new Size(180, 35);
            backgroundProcessesButton.TabIndex = 0;
            backgroundProcessesButton.Text = "Фоновые приложения";
            backgroundProcessesButton.UseVisualStyleBackColor = true;
            backgroundProcessesButton.Click += backgroundProcessesButton_Click;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1220, 560);
            Controls.Add(backgroundProcessesButton);
            Controls.Add(processMonitorLabel);
            Controls.Add(processListView);
            Controls.Add(findIdeButton);
            Controls.Add(ideComboBox);
            Controls.Add(selectButton);
            Controls.Add(launchButton);
            Controls.Add(nameLabel);
            Controls.Add(pathLabel);
            Controls.Add(boostButton);
            Controls.Add(stopButton);
            Controls.Add(statusLabel);
            Controls.Add(cpuLabel);
            Controls.Add(cpuProgressBar);
            Controls.Add(ramLabel);
            Controls.Add(ramProgressBar);
            Controls.Add(processCountLabel);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "IDE Booster";
            ResumeLayout(false);
            PerformLayout();
        }
    }

        #endregion
}
