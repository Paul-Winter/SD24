using System;
using System.Collections.Generic;
using System.Text;

namespace IDE_Booster;

public class BackgroundProcessInfo
{
    public int ProcessId { get; set; }

    public string Name { get; set; } = "";

    public double MemoryMb { get; set; }

    public string Priority { get; set; } = "";

    public override string ToString()
    {
        return Name;
    }
}
