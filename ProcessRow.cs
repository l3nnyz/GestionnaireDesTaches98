using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace GestionnaireDesTaches98;

public sealed class ProcessRow : INotifyPropertyChanged
{
    private static readonly HashSet<string> KernelProcessNames =
    [
        "Idle",
        "System",
        "Registry",
        "Memory Compression",
        "Secure System",
        "vmmem",
        "vmmem.minimal",
        "vmmemWSL",
    ];

    private static readonly NumberFormatInfo MemoryFormat = new() { NumberGroupSeparator = " " };

    public ProcessRow(Process process)
    {
        Id = process.Id;
        Name = DisplayName(process.ProcessName);
        Update(process);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Id { get; }

    public string Name { get; }

    public long MemoryKilobytes { get; private set; } = -1;

    public string MemoryText => $"{MemoryKilobytes.ToString("N0", MemoryFormat)} Ko";

    public ProcessPriorityClass? PriorityClass { get; private set; }

    public int PriorityRank
    {
        get
        {
            if (PriorityClass is ProcessPriorityClass priority)
            {
                return ProcessPriorities.Rank(priority);
            }
            return 0;
        }
    }

    public string PriorityText
    {
        get
        {
            if (PriorityClass is ProcessPriorityClass priority)
            {
                return ProcessPriorities.Describe(priority);
            }
            return "—";
        }
    }

    public void Update(Process process)
    {
        long memoryKilobytes = process.WorkingSet64 / 1024;
        if (memoryKilobytes != MemoryKilobytes)
        {
            MemoryKilobytes = memoryKilobytes;
            Notify(nameof(MemoryKilobytes));
            Notify(nameof(MemoryText));
        }

        ProcessPriorityClass? priorityClass = NativeProcess.ReadPriorityClass(process.Id);
        if (priorityClass is null)
        {
            priorityClass = ProcessPriorities.FromBasePriority(process.BasePriority);
        }
        if (priorityClass != PriorityClass)
        {
            PriorityClass = priorityClass;
            Notify(nameof(PriorityRank));
            Notify(nameof(PriorityText));
        }
    }

    private static string DisplayName(string processName)
    {
        if (KernelProcessNames.Contains(processName))
        {
            return processName;
        }
        return processName + ".exe";
    }

    private void Notify(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
