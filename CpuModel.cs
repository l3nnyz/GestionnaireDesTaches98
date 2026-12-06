using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GestionnaireDesTaches98;

public static partial class CpuModel
{
    public static string Read()
    {
        using RegistryKey? processorKey = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        if (processorKey?.GetValue("ProcessorNameString") is not string processorName)
        {
            return "Inconnu";
        }

        string shortName = processorName.Split(" @ ")[0]
            .Replace("(R)", "")
            .Replace("(TM)", "")
            .Replace(" CPU", "")
            .Replace(" Processor", "");
        return RepeatedSpaces().Replace(shortName, " ").Trim();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex RepeatedSpaces();
}
