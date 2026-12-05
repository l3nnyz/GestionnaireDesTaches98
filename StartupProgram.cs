using System.IO;
using System.Windows.Media;
using Microsoft.Win32;

namespace GestionnaireDesTaches98;

public sealed record StartupProgram(string Name, string Command, string Location, string FilePath, bool IsEnabled)
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

    public ImageSource Icon => ProcessIcons.ForFile(FilePath);

    public string StateText
    {
        get
        {
            if (IsEnabled)
            {
                return "Activé";
            }
            return "Désactivé";
        }
    }

    public static List<StartupProgram> ReadAll()
    {
        List<StartupProgram> programs = [];
        ReadRunKey(programs, RegistryHive.CurrentUser, RegistryView.Registry64, "HKCU\\Run", "Run");
        ReadRunKey(programs, RegistryHive.LocalMachine, RegistryView.Registry64, "HKLM\\Run", "Run");
        ReadRunKey(programs, RegistryHive.LocalMachine, RegistryView.Registry32, "HKLM\\Run (32 bits)", "Run32");
        ReadStartupFolder(programs, Environment.SpecialFolder.Startup, RegistryHive.CurrentUser, "Dossier Démarrage (utilisateur)");
        ReadStartupFolder(programs, Environment.SpecialFolder.CommonStartup, RegistryHive.LocalMachine, "Dossier Démarrage (tous)");
        return programs;
    }

    private static void ReadRunKey(List<StartupProgram> programs, RegistryHive hive, RegistryView view, string location, string approvedListName)
    {
        using RegistryKey root = RegistryKey.OpenBaseKey(hive, view);
        using RegistryKey? runKey = root.OpenSubKey(RunKey);
        if (runKey is null)
        {
            return;
        }

        foreach (string name in runKey.GetValueNames())
        {
            string command = runKey.GetValue(name)?.ToString() ?? "";
            string filePath = RunCommand.Parse(Environment.ExpandEnvironmentVariables(command)).FileName;
            bool isEnabled = IsApproved(hive, approvedListName, name);
            programs.Add(new StartupProgram(name, command, location, filePath, isEnabled));
        }
    }

    private static void ReadStartupFolder(List<StartupProgram> programs, Environment.SpecialFolder folder, RegistryHive hive, string location)
    {
        string folderPath = Environment.GetFolderPath(folder);
        if (!Directory.Exists(folderPath))
        {
            return;
        }

        foreach (string filePath in Directory.EnumerateFiles(folderPath))
        {
            string fileName = Path.GetFileName(filePath);
            if (fileName.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            bool isEnabled = IsApproved(hive, "StartupFolder", fileName);
            programs.Add(new StartupProgram(Path.GetFileNameWithoutExtension(fileName), filePath, location, filePath, isEnabled));
        }
    }

    private static bool IsApproved(RegistryHive hive, string approvedListName, string entryName)
    {
        using RegistryKey root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using RegistryKey? approvedList = root.OpenSubKey(ApprovedKey + approvedListName);
        if (approvedList?.GetValue(entryName) is not byte[] { Length: > 0 } approval)
        {
            return true;
        }
        return (approval[0] & 1) == 0;
    }
}
