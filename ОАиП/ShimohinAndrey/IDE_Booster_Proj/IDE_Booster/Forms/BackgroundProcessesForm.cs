using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace IDE_Booster
{
    public partial class BackgroundProcessesForm : Form
    {
        private readonly ProcessManager _processManager;
        private readonly List<int> _previouslySelectedIds;
        public List<int> SelectedProcessIds { get; private set; } = new();

        public BackgroundProcessesForm(ProcessManager processManager, List<int> previouslySelectedIds)
        {
            InitializeComponent();

            _processManager = processManager;
            _previouslySelectedIds = previouslySelectedIds;

            LoadProcesses();
        }

        private void LoadProcesses()
        {
            backgroundListView.Items.Clear();

            List<BackgroundProcessInfo> processes =
                _processManager.GetRunningProcesses();

            foreach (BackgroundProcessInfo process in processes)
            {
                ListViewItem item = new(process.Name);
                item.Checked = _previouslySelectedIds.Contains(process.ProcessId);

                item.SubItems.Add(process.ProcessId.ToString());
                item.SubItems.Add($"{process.MemoryMb:F0} МБ");
                item.SubItems.Add(process.Priority);

                item.Tag = process.ProcessId;

                backgroundListView.Items.Add(item);
            }
        }

        private void refreshButton_Click(object? sender, EventArgs e)
        {
            LoadProcesses();
        }

        private void saveButton_Click(object? sender, EventArgs e)
        {
            SelectedProcessIds.Clear();

            foreach (ListViewItem item in backgroundListView.Items)
            {
                if (item.Checked && item.Tag is int processId)
                {
                    SelectedProcessIds.Add(processId);
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void cancelButton_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
