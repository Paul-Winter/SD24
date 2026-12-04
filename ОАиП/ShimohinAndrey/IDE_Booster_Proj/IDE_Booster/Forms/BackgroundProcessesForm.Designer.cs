
using static System.Net.Mime.MediaTypeNames;

namespace IDE_Booster
{
    partial class BackgroundProcessesForm
    {
        private System.ComponentModel.IContainer? components = null;

        private Label titleLabel = null!;
        private Label descriptionLabel = null!;
        private ListView backgroundListView = null!;
        private Button refreshButton = null!;
        private Button saveButton = null!;
        private Button cancelButton = null!;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            titleLabel = new Label();
            descriptionLabel = new Label();
            backgroundListView = new ListView();
            refreshButton = new Button();
            saveButton = new Button();
            cancelButton = new Button();

            SuspendLayout();

            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(20, 15);
            titleLabel.Text = "Фоновые приложения";

            descriptionLabel.AutoSize = true;
            descriptionLabel.Location = new Point(20, 45);
            descriptionLabel.Text =
                "Выберите приложения, приоритет которых разрешено понижать.";

            // Таблица
            backgroundListView.Location = new Point(20, 80);
            backgroundListView.Size = new Size(660, 350);
            backgroundListView.View = View.Details;
            backgroundListView.CheckBoxes = true;
            backgroundListView.FullRowSelect = true;
            backgroundListView.GridLines = true;
            backgroundListView.MultiSelect = false;
            backgroundListView.HideSelection = false;

            backgroundListView.Columns.Add("Процесс", 220);
            backgroundListView.Columns.Add("PID", 80);
            backgroundListView.Columns.Add("RAM", 130);
            backgroundListView.Columns.Add("Приоритет", 150);

            // Обновить
            refreshButton.Location = new Point(20, 450);
            refreshButton.Size = new Size(150, 35);
            refreshButton.Text = "Обновить список";
            refreshButton.UseVisualStyleBackColor = true;
            refreshButton.Click += refreshButton_Click;

            // Сохранить
            saveButton.Location = new Point(370, 450);
            saveButton.Size = new Size(150, 35);
            saveButton.Text = "Сохранить выбор";
            saveButton.UseVisualStyleBackColor = true;
            saveButton.Click += saveButton_Click;

            // Отмена
            cancelButton.Location = new Point(530, 450);
            cancelButton.Size = new Size(150, 35);
            cancelButton.Text = "Отмена";
            cancelButton.UseVisualStyleBackColor = true;
            cancelButton.Click += cancelButton_Click;

            // Окно
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(700, 510);
            Controls.Add(titleLabel);
            Controls.Add(descriptionLabel);
            Controls.Add(backgroundListView);
            Controls.Add(refreshButton);
            Controls.Add(saveButton);
            Controls.Add(cancelButton);

            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Управление фоновыми приложениями";

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
