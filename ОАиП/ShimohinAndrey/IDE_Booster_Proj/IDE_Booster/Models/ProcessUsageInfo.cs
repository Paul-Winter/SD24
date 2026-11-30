using System;
using System.Collections.Generic;
using System.Text;

namespace IDE_Booster
{
    public class ProcessUsageInfo
    {
        public int ProcessId { get; set; }

        public string Name { get; set; } = "";

        public double CpuPercent { get; set; }

        public double MemoryMb { get; set; }

        public double MemoryPercent { get; set; }
    }
}
