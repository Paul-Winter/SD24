using System.Diagnostics;

namespace IDE_Booster;

public class OptimizationManager
{
    private readonly ProcessManager _processManager;

    private readonly Dictionary<int, ProcessPriorityClass>
        _originalPriorities = new();

    public bool IsActive { get; private set; }

    public OptimizationManager(ProcessManager processManager)
    {
        _processManager = processManager;
    }

    public bool Start(
        string processName,
        IEnumerable<int> backgroundProcessIds)
    {
        if (IsActive)
            return false;

        Process[] ideProcesses =
            _processManager.FindProcessesByName(processName);

        if (ideProcesses.Length == 0)
            return false;

        bool ideBoosted = false;

        foreach (Process process in ideProcesses)
        {
            using (process)
            {
                try
                {
                    int processId = process.Id;

                    ProcessPriorityClass originalPriority =
                        _processManager.GetPriority(process);

                    _processManager.ChangePriority(
                        process,
                        ProcessPriorityClass.AboveNormal
                    );

                    _originalPriorities.TryAdd(
                        processId,
                        originalPriority
                    );

                    ideBoosted = true;
                }
                catch
                {
                }
            }
        }

        if (!ideBoosted)
        {
            Stop();
            return false;
        }

        // Запоминаем PID процессов самой IDE,
        // чтобы случайно не понизить их приоритет.
        HashSet<int> ideProcessIds = ideProcesses
            .Select(p => p.Id)
            .ToHashSet();

        // Понижаем приоритет выбранных фоновых процессов.
        foreach (int processId in backgroundProcessIds.Distinct())
        {
            if (processId == Environment.ProcessId ||
                ideProcessIds.Contains(processId))
            {
                continue;
            }

            try
            {
                using Process process =
                    Process.GetProcessById(processId);

                ProcessPriorityClass originalPriority =
                    _processManager.GetPriority(process);

                _processManager.ChangePriority(
                    process,
                    ProcessPriorityClass.BelowNormal
                );

                _originalPriorities.TryAdd(
                    processId,
                    originalPriority
                );
            }
            catch
            {
            }
        }

        IsActive = true;
        return true;
    }

    public void Stop()
    {
        foreach (var item in _originalPriorities)
        {
            try
            {
                using Process process =
                    Process.GetProcessById(item.Key);

                _processManager.ChangePriority(
                    process,
                    item.Value
                );
            }
            catch
            {
            }
        }

        _originalPriorities.Clear();
        IsActive = false;
    }
}