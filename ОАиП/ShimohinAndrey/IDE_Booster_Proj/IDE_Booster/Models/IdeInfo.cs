using System;
using System.Collections.Generic;
using System.Text;


namespace IDE_Booster;

public class IdeInfo
{
    public string Name { get; set; } = "";
    public string ExecutableName { get; set; } = "";
    public string FilePath { get; set; } = "";

    public override string ToString()
    {
        return Name;
    }
}

