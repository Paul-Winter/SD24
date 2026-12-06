using IDE_Booster.Monitoring;
using System.Xml;

namespace IDE_Booster;

public partial class MainForm : Form
{
    private readonly IdeManager _ideManager = new();
    private readonly SystemMonitor _systemMonitor = new();
    private readonly ProcessMonitor _processMonitor = new();
    private int _sortColumn = 2;
    private bool _sortAscending = false;
    private readonly System.Windows.Forms.Timer _monitorTimer = new()
    {
        Interval = 1000
    };
    private readonly ProcessManager _processManager = new();
    private readonly OptimizationManager _optimizationManager;

    public MainForm()
    {
        InitializeComponent();

        processListView.Columns.Add("Процесс", 180);
        processListView.Columns.Add("CPU", 90);
        processListView.Columns.Add("RAM", 180);
        processListView.Columns.Add("PID", 90);

        processListView.ColumnClick += ProcessListView_ColumnClick;

        _optimizationManager = new OptimizationManager(_processManager);

        _monitorTimer.Tick += (sender, e) =>
        {
            UpdateSystemInfo();
        };

        _monitorTimer.Start();

        FormClosing += (sender, e) =>
        {
            _monitorTimer.Stop();
            _monitorTimer.Dispose();

            _optimizationManager.Stop();
        };
    }

    private void boostButton_Click(object? sender, EventArgs e)
    {
        if (!_ideManager.IsIdeSelected())
        {
            MessageBox.Show("Сначала выберите IDE!");
            return;
        }

        if (_optimizationManager.IsActive)
        {
            MessageBox.Show("Оптимизация уже запущена.");
            return;
        }

        bool result = _optimizationManager.Start(_ideManager.SelectedIdeName, _selectedBackgroundProcessIds);

        if (result)
        {
            statusLabel.Text = "Статус: буст активен";

            MessageBox.Show(
                "Приоритет IDE успешно повышен!",
                "IDE Booster"
            );
        }
        else
        {
            MessageBox.Show(
                "Не удалось найти запущенную IDE или изменить её приоритет. Запустите IDE и попробуйте снова.",
                "Ошибка"
            );
        }
    }

    private void stopButton_Click(object? sender, EventArgs e)
    {
        _optimizationManager.Stop();

        statusLabel.Text = "Статус: оптимизация остановлена";

        MessageBox.Show("Исходные приоритеты восстановлены.");
    }

    private void selectButton_Click(object? sender, EventArgs e)
    {
        if (_ideManager.SelectIde())
        {
            nameLabel.Text = _ideManager.GetIdeStatus();
            pathLabel.Text = $"Путь: {_ideManager.SelectedIdePath}";
        }
    }

    private void launchButton_Click(object? sender, EventArgs e)
    {
        if (!_ideManager.IsIdeSelected())
        {
            MessageBox.Show(
                "Сначала выберите IDE!",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );

            return;
        }

        if (_ideManager.LaunchIde())
        {
            MessageBox.Show("IDE успешно запущена!");
        }
        else
        {
            MessageBox.Show(
                "Не удалось запустить IDE.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }
    private void UpdateSystemInfo()
    {
        _systemMonitor.Update();

        // CPU
        double cpu = _systemMonitor.CpuLoad;

        cpuLabel.Text = $"Процессор: {cpu:F1}%";
        cpuProgressBar.Value = Math.Clamp((int)cpu, 0, 100);

        // RAM
        double ram = _systemMonitor.RamLoad;

        ramLabel.Text =
            $"Оперативная память: {_systemMonitor.RamUsedMb:F0} / " +
            $"{_systemMonitor.RamTotalMb:F0} МБ ({ram:F1}%)";

        ramProgressBar.Value = Math.Clamp((int)ram, 0, 100);

        processCountLabel.Text =
            $"Запущено процессов: {_systemMonitor.ProcessCount}";

        cpuLabel.ForeColor = GetLoadColor(cpu);
        ramLabel.ForeColor = GetLoadColor(ram);

        UpdateProcessList();
    }

    private void findIdeButton_Click(object? sender, EventArgs e)
    {
        findIdeButton.Enabled = false;
        findIdeButton.Text = "Поиск...";

        try
        {
            List<IdeInfo> foundIDEs = _ideManager.FindInstalledIDEs();

            ideComboBox.Items.Clear();

            foreach (IdeInfo ide in foundIDEs)
            {
                ideComboBox.Items.Add(ide);
            }

            if (foundIDEs.Count > 0)
            {
                ideComboBox.SelectedIndex = 0;

                MessageBox.Show(
                    $"Найдено IDE: {foundIDEs.Count}",
                    "IDE Booster",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            else
            {
                MessageBox.Show(
                    "Установленные IDE не найдены. Попробуйте выбрать программу вручную.",
                    "Поиск завершён",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Ошибка поиска IDE: {ex.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
        finally
        {
            findIdeButton.Enabled = true;
            findIdeButton.Text = "Найти IDE";
        }
    }

    private void ideComboBox_SelectedIndexChanged(
        object? sender,
        EventArgs e)
    {
        if (ideComboBox.SelectedItem is not IdeInfo selectedIde)
            return;

        _ideManager.SetSelectedIde(selectedIde.FilePath);

        nameLabel.Text = _ideManager.GetIdeStatus();
        pathLabel.Text = $"Путь: {_ideManager.SelectedIdePath}";
    }
    private void ProcessListView_ColumnClick(
    object? sender,
    ColumnClickEventArgs e)
    {
        if (_sortColumn == e.Column)
        {
            _sortAscending = !_sortAscending;
        }
        else
        {
            _sortColumn = e.Column;
            _sortAscending = true;
        }

        UpdateProcessList();
    }

    private void UpdateProcessList()
    {
        List<ProcessUsageInfo> processes =
            _processMonitor.GetTopProcesses(
                _systemMonitor.RamTotalMb,
                20
            );

        processListView.BeginUpdate();

        try
        {
            processListView.Items.Clear();

            foreach (ProcessUsageInfo process in processes)
            {
                ListViewItem item = new(process.Name);
                item.Tag = process;

                item.SubItems.Add($"{process.CpuPercent:F1}%");

                item.SubItems.Add(
                    $"{process.MemoryMb:F0} МБ ({process.MemoryPercent:F1}%)"
                );

                item.SubItems.Add(process.ProcessId.ToString());

                item.UseItemStyleForSubItems = false;

                item.SubItems[1].BackColor =
                    GetUsageBackground(process.CpuPercent);

                item.SubItems[1].ForeColor =
                    GetUsageForeground(process.CpuPercent);

                item.SubItems[2].BackColor =
                    GetUsageBackground(process.MemoryPercent);

                item.SubItems[2].ForeColor =
                    GetUsageForeground(process.MemoryPercent);

                processListView.Items.Add(item);
            }

            processListView.ListViewItemSorter =
                new ProcessListViewComparer(_sortColumn, _sortAscending);

            processListView.Sort();
        }
        finally
        {
            processListView.EndUpdate();
        }
    }
    private Color GetUsageBackground(double usage)
    {
        if (usage < 5)
            return Color.Honeydew;

        if (usage < 15)
            return Color.LemonChiffon;

        return Color.MistyRose;
    }

    private Color GetUsageForeground(double usage)
    {
        if (usage < 5)
            return Color.DarkGreen;

        if (usage < 15)
            return Color.DarkOrange;

        return Color.DarkRed;
    }


    private Color GetLoadColor(double load)
    {
        if (load < 70)
            return Color.ForestGreen;

        if (load < 90)
            return Color.DarkOrange;

        return Color.Firebrick;
    }

    private List<int> _selectedBackgroundProcessIds = new();

    private void backgroundProcessesButton_Click(
        object? sender,
        EventArgs e)
    {
        using BackgroundProcessesForm form =
    new(_processManager, _selectedBackgroundProcessIds);

        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _selectedBackgroundProcessIds =
                form.SelectedProcessIds;

            MessageBox.Show(
                $"Выбрано процессов: {_selectedBackgroundProcessIds.Count}",
                "IDE Booster",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }
    }
}

public class ProcessListViewComparer : System.Collections.IComparer
{
    private readonly int _column;
    private readonly bool _ascending;

    public ProcessListViewComparer(int column, bool ascending)
    {
        _column = column;
        _ascending = ascending;
    }

    public int Compare(object? x, object? y)
    {
        if (x is not ListViewItem itemX ||
            y is not ListViewItem itemY)
        {
            return 0;
        }

        if (itemX.Tag is not ProcessUsageInfo processX ||
            itemY.Tag is not ProcessUsageInfo processY)
        {
            return 0;
        }

        int result = _column switch
        {
            0 => string.Compare(
                processX.Name,
                processY.Name,
                StringComparison.OrdinalIgnoreCase),

            1 => processX.CpuPercent.CompareTo(
                processY.CpuPercent),

            2 => processX.MemoryMb.CompareTo(
                processY.MemoryMb),

            3 => processX.ProcessId.CompareTo(
                processY.ProcessId),

            _ => 0
        };

        return _ascending ? result : -result;
    }
}