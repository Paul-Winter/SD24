using System.Linq;
using System.Diagnostics;

namespace IDE_Booster;

public class ProcessManager
{
    public Process[] FindProcessesByName(string processName)
    {
        return Process.GetProcessesByName(processName);
    }

    public ProcessPriorityClass GetPriority(Process process)
    {
        return process.PriorityClass;
    }

    public void ChangePriority(
        Process process,
        ProcessPriorityClass priority)
    {
        process.PriorityClass = priority;
    }


    public List<BackgroundProcessInfo> GetRunningProcesses()
    {
        List<BackgroundProcessInfo> result = new();

        Process[] processes = Process.GetProcesses();

        foreach (Process process in processes)
        {
            using (process)
            {
                try
                {
                    if (process.Id == Environment.ProcessId)
                        continue;

                    result.Add(new BackgroundProcessInfo
                    {
                        ProcessId = process.Id,
                        Name = process.ProcessName,
                        MemoryMb = process.WorkingSet64 / 1024.0 / 1024.0,
                        Priority = process.PriorityClass.ToString()
                    });
                }
                catch
                {

                }
            }
        }

        return result
            .OrderByDescending(p => p.MemoryMb)
            .ToList();
    }

}
