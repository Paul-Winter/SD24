using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PCResourceManager.Services;
namespace PCResourceManager.Forms
{
    public partial class MainForm : Form
    {
        private readonly SettingsRepository _repo;
        private readonly IDiskScanner _scanner;
        private readonly ProtectionService _protection;
        private readonly ICleanupService _cleanup;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 5000 };
        private readonly ListView _diskList = new() { Dock = DockStyle.Fill, View = View.Details };
        private readonly Button _openDiskBtn = new() { Text = "Анализ дисков", Width = 150, Height = 40 };
        private readonly Button _openSettingsBtn = new() { Text = "Белый список", Width = 150, Height = 40 };
        public MainForm(SettingsRepository repo, IDiskScanner scanner, ProtectionService protection, ICleanupService cleanup)
        {
            _repo = repo;
            _scanner = scanner;
            _protection = protection;
            _cleanup = cleanup;
            Text = "PC Resource Manager";
            Width = 900; Height = 500;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.WhiteSmoke;
            _timer.Tick += (_, _) => RefreshDisks();
            FormClosed += (_, _) =>
            {
                _timer.Stop();
                _protection.UnlockAll();
            };
            var buttonPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(10) };
            BackColor = Color.WhiteSmoke;
            _openDiskBtn.BackColor = Color.LightSkyBlue;
            _openDiskBtn.FlatStyle = FlatStyle.Flat;
            _openDiskBtn.FlatAppearance.BorderSize = 0;
            _openSettingsBtn.BackColor = Color.Gainsboro;
            _openSettingsBtn.FlatStyle = FlatStyle.Flat;
            _openSettingsBtn.FlatAppearance.BorderSize = 0;
            _openDiskBtn.BackColor = Color.LightSteelBlue;
            _openSettingsBtn.BackColor = Color.LightSteelBlue;
            buttonPanel.Controls.Add(_openDiskBtn);
            buttonPanel.Controls.Add(_openSettingsBtn);
            var listContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            _diskList.Columns.Add("Диск", 100);
            _diskList.Columns.Add("Всего, ГБ", 120);
            _diskList.Columns.Add("Свободно, ГБ", 120);
            _diskList.Columns.Add("Занято, %", 100);
            listContainer.Controls.Add(_diskList);
            Controls.Add(listContainer);
            Controls.Add(buttonPanel);
            Load += (_, _) => { RefreshDisks(); _timer.Start(); };
            FormClosed += (_, _) => _timer.Stop();
            _openDiskBtn.Click += (_, _) => OpenDiskForm();
            _openSettingsBtn.Click += (_, _) => OpenSettingsForm();
        }
        private void RefreshDisks()
        {
            try
            {
                _diskList.BeginUpdate();
                _diskList.Items.Clear();
                foreach (var d in DriveInfo.GetDrives().Where(d => d.IsReady))
                {
                    double totalGb = d.TotalSize / 1024.0 / 1024.0 / 1024.0;
                    double freeGb = d.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0;
                    double usedPct = totalGb > 0 ? (1 - freeGb / totalGb) * 100 : 0;
                    var item = new ListViewItem(d.Name);
                    item.SubItems.Add(totalGb.ToString("0.0"));
                    item.SubItems.Add(freeGb.ToString("0.0"));
                    item.SubItems.Add(usedPct.ToString("0.0") + " %");
                    if (usedPct >= 90)
                    {
                        item.ForeColor = Color.Red;
                        item.Font = new Font(_diskList.Font, FontStyle.Bold);
                    }
                    else if (usedPct >= 70)
                    {
                        item.ForeColor = Color.DarkOrange;
                    }
                    else
                    {
                        item.ForeColor = Color.DarkGreen;
                    }
                    _diskList.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке дисков: {ex.Message}");
            }
            finally
            {
                _diskList.EndUpdate();
            }
        }
        private void OpenDiskForm()
        {
            var diskForm = new DiskForm(_scanner, _protection, _cleanup);
            diskForm.ShowDialog(this);
            RefreshDisks();
        }
        private void OpenSettingsForm()
        {
            var settingsForm = new SettingsForm(_repo, _protection);
            settingsForm.ShowDialog(this);
        }
    }
}