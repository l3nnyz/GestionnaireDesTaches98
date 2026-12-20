using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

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

    private const double TreeIndentWidth = 12;

    private bool hasCpuSample;
    private TimeSpan lastCpuTime;
    private long lastCpuSampleTimestamp;

    public ProcessRow(Process process)
    {
        Id = process.Id;
        Name = DisplayName(process.ProcessName);
        Icon = ProcessIcons.ForProcess(process.Id);
        Update(process);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Id { get; }

    public string Name { get; }

    public ImageSource Icon { get; }

    public double CpuPercent { get; private set; }

    public string CpuText => $"{CpuPercent:0} %";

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

    public int TreeOrder { get; private set; }

    private int TreeDepth { get; set; }

    public Thickness TreeIndent => new(TreeDepth * TreeIndentWidth, 0, 0, 0);

    internal void Place(int depth, int order)
    {
        TreeOrder = order;
        if (depth != TreeDepth)
        {
            TreeDepth = depth;
            Notify(nameof(TreeIndent));
        }
    }

    public void Update(Process process)
    {
        if (TryReadCpuTime(process, out TimeSpan cpuTime))
        {
            long sampleTimestamp = Stopwatch.GetTimestamp();
            if (hasCpuSample)
            {
                double elapsedSeconds = Stopwatch.GetElapsedTime(lastCpuSampleTimestamp, sampleTimestamp).TotalSeconds;
                CpuPercent = (cpuTime - lastCpuTime).TotalSeconds / elapsedSeconds / Environment.ProcessorCount * 100;
                Notify(nameof(CpuPercent));
                Notify(nameof(CpuText));
            }
            lastCpuTime = cpuTime;
            lastCpuSampleTimestamp = sampleTimestamp;
            hasCpuSample = true;
        }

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

    private static bool TryReadCpuTime(Process process, out TimeSpan cpuTime)
    {
        try
        {
            cpuTime = process.TotalProcessorTime;
            return true;
        }
        catch (Win32Exception)
        {
            cpuTime = TimeSpan.Zero;
            return false;
        }
    }

    private void Notify(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
