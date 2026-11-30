
using IDE_Booster;
using System.Diagnostics;
using System.IO;

namespace IDE_Booster;

public class IdeManager
{
    public string SelectedIdePath { get; private set; } = "";
    public string SelectedIdeName { get; private set; } = "";

    public List<IdeInfo> FindInstalledIDEs()
    {
        List<IdeInfo> foundIDEs = new();

        FindVisualStudio(foundIDEs);

        FindVisualStudioCode(foundIDEs);

        FindJetBrainsIDEs(foundIDEs);

        return foundIDEs
            .GroupBy(x => x.FilePath, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.First())
            .ToList();
    }

    private void AddIde(
        List<IdeInfo> list,
        string name,
        string path)
    {
        if (!File.Exists(path))
            return;

        list.Add(new IdeInfo
        {
            Name = name,
            ExecutableName = Path.GetFileNameWithoutExtension(path),
            FilePath = path
        });
    }

    private void FindVisualStudio(List<IdeInfo> list)
    {
        string installerPath = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFilesX86),
            "Microsoft Visual Studio",
            "Installer",
            "vswhere.exe"
        );

        if (!File.Exists(installerPath))
            return;

        try
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = installerPath,
                Arguments = "-products * -find Common7\\IDE\\devenv.exe",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using Process? process = Process.Start(startInfo);

            if (process == null)
                return;

            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            foreach (string path in output.Split(
                new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries))
            {
                AddIde(list, "Visual Studio", path.Trim());
            }
        }
        catch
        {
        }
    }

    private void FindVisualStudioCode(List<IdeInfo> list)
    {
        string localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);

        string programFiles = Environment.GetFolderPath(
            Environment.SpecialFolder.ProgramFiles);

        string programFilesX86 = Environment.GetFolderPath(
            Environment.SpecialFolder.ProgramFilesX86);

        string[] paths =
        {
            Path.Combine(localAppData, "Programs",
                "Microsoft VS Code", "Code.exe"),

            Path.Combine(programFiles,
                "Microsoft VS Code", "Code.exe"),

            Path.Combine(programFilesX86,
                "Microsoft VS Code", "Code.exe")
        };

        foreach (string path in paths)
            AddIde(list, "Visual Studio Code", path);
    }

    private void FindJetBrainsIDEs(List<IdeInfo> list)
    {
        string programFiles = Environment.GetFolderPath(
            Environment.SpecialFolder.ProgramFiles);

        string jetBrainsFolder = Path.Combine(
            programFiles, "JetBrains");

        if (!Directory.Exists(jetBrainsFolder))
            return;

        try
        {
            string[] executables =
            {
                "idea64.exe",
                "pycharm64.exe",
                "webstorm64.exe",
                "rider64.exe"
            };

            foreach (string folder in Directory.GetDirectories(
                jetBrainsFolder))
            {
                foreach (string executable in executables)
                {
                    string path = Path.Combine(folder, "bin", executable);

                    string name = executable switch
                    {
                        "idea64.exe" => "IntelliJ IDEA",
                        "pycharm64.exe" => "PyCharm",
                        "webstorm64.exe" => "WebStorm",
                        "rider64.exe" => "JetBrains Rider",
                        _ => "JetBrains IDE"
                    };

                    AddIde(list, name, path);
                }
            }
        }
        catch
        {
        }
    }

    public bool SelectIde()
    {
        using OpenFileDialog dialog = new();

        dialog.Title = "Выберите IDE";
        dialog.Filter = "Исполняемые файлы (*.exe)|*.exe";
        dialog.Multiselect = false;

        if (dialog.ShowDialog() != DialogResult.OK)
            return false;

        SetSelectedIde(dialog.FileName);
        return true;
    }

    public void SetSelectedIde(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("Файл IDE не найден.", path);

        SelectedIdePath = path;
        SelectedIdeName = Path.GetFileNameWithoutExtension(path);
    }

    public bool IsIdeSelected()
    {
        return !string.IsNullOrWhiteSpace(SelectedIdePath)
            && File.Exists(SelectedIdePath);
    }

    public bool LaunchIde()
    {
        if (!IsIdeSelected())
            return false;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = SelectedIdePath,
                UseShellExecute = true
            });

            return true;
        }
        catch
        {
            return false;
        }
    }

    public string GetIdeStatus()
    {
        if (!IsIdeSelected())
            return "IDE не выбрана";

        return $"Выбрана IDE: {SelectedIdeName}";
    }
}
