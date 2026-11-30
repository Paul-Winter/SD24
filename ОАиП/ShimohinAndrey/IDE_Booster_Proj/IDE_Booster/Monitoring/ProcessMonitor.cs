using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace IDE_Booster.Monitoring
{
    public class ProcessMonitor
    {
        private class ProcessSample
        {
            public TimeSpan CpuTime { get; set; }
            public DateTime SampleTime { get; set; }
        }

        private readonly Dictionary<int, ProcessSample> _previousSamples = new();

        public List<ProcessUsageInfo> GetTopProcesses(
            double totalRamMb,
            int limit = 20)
        {
            List<ProcessUsageInfo> result = new();
            HashSet<int> activeIds = new();

            DateTime now = DateTime.UtcNow;

            Process[] processes;

            try
            {
                processes = Process.GetProcesses();
            }
            catch
            {
                return result;
            }

            foreach (Process process in processes)
            {
                using (process)
                {
                    try
                    {
                        int id = process.Id;
                        activeIds.Add(id);

                        string name = process.ProcessName;
                        double memoryMb =
                            process.WorkingSet64 / 1024.0 / 1024.0;

                        TimeSpan cpuTime = process.TotalProcessorTime;

                        double cpuPercent = 0;

                        if (_previousSamples.TryGetValue(
                            id, out ProcessSample? previous))
                        {
                            double elapsed =
                                (now - previous.SampleTime).TotalMilliseconds;

                            double cpuDelta =
                                (cpuTime - previous.CpuTime).TotalMilliseconds;

                            if (elapsed > 0 && cpuDelta >= 0)
                            {
                                cpuPercent = Math.Clamp(
                                    cpuDelta / elapsed /
                                    Environment.ProcessorCount * 100.0,
                                    0,
                                    100
                                );
                            }
                        }

                        _previousSamples[id] = new ProcessSample
                        {
                            CpuTime = cpuTime,
                            SampleTime = now
                        };

                        double memoryPercent = totalRamMb > 0
                            ? memoryMb / totalRamMb * 100.0
                            : 0;

                        result.Add(new ProcessUsageInfo
                        {
                            ProcessId = id,
                            Name = name,
                            CpuPercent = cpuPercent,
                            MemoryMb = memoryMb,
                            MemoryPercent = memoryPercent
                        });
                    }
                    catch
                    {
                    }
                }
            }

            foreach (int id in _previousSamples.Keys.ToList())
            {
                if (!activeIds.Contains(id))
                    _previousSamples.Remove(id);
            }

            return result
                .OrderByDescending(p => p.MemoryMb)
                .Take(limit)
                .ToList();
        }
    }
}