using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace GestionnaireDesTaches98;

internal static class NativeProcess
{
    private const uint QueryLimitedInformation = 0x1000;
    private const int CommandLineInformationClass = 60;
    private const int MaxPathLength = 32768;
    private const uint TakeProcessSnapshot = 0x2;

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoadPercent;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Length;
        public uint UsageCount;
        public int ProcessId;
        public IntPtr DefaultHeapId;
        public uint ModuleId;
        public uint ThreadCount;
        public int ParentProcessId;
        public int PriorityClassBase;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string ExecutableFile;
    }

    public static string ReadImagePath(int processId)
    {
        using SafeProcessHandle process = Open(processId);
        char[] path = new char[MaxPathLength];
        int length = path.Length;
        if (!QueryFullProcessImageName(process, 0, path, ref length))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        return new string(path, 0, length);
    }

    public static ProcessPriorityClass? ReadPriorityClass(int processId)
    {
        using SafeProcessHandle process = OpenProcess(QueryLimitedInformation, false, processId);
        if (process.IsInvalid)
        {
            return null;
        }
        uint priorityClass = GetPriorityClass(process);
        if (priorityClass == 0)
        {
            return null;
        }
        return (ProcessPriorityClass)priorityClass;
    }

    public static int ReadMemoryLoadPercent()
    {
        MemoryStatus status = new() { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        GlobalMemoryStatusEx(ref status);
        return (int)status.MemoryLoadPercent;
    }

    public static Dictionary<int, int> ReadParentIds()
    {
        Dictionary<int, int> parentIds = [];
        using SafeFileHandle snapshot = CreateToolhelp32Snapshot(TakeProcessSnapshot, 0);
        if (snapshot.IsInvalid)
        {
            return parentIds;
        }

        ProcessEntry entry = new() { Length = (uint)Marshal.SizeOf<ProcessEntry>() };
        bool hasEntry = Process32FirstW(snapshot, ref entry);
        while (hasEntry)
        {
            parentIds[entry.ProcessId] = entry.ParentProcessId;
            hasEntry = Process32NextW(snapshot, ref entry);
        }
        return parentIds;
    }

    public static string ReadCommandLine(int processId)
    {
        using SafeProcessHandle process = Open(processId);
        NtQueryInformationProcess(process, CommandLineInformationClass, IntPtr.Zero, 0, out int requiredLength);
        IntPtr buffer = Marshal.AllocHGlobal(requiredLength);
        try
        {
            int status = NtQueryInformationProcess(process, CommandLineInformationClass, buffer, requiredLength, out _);
            if (status < 0)
            {
                throw new Win32Exception(RtlNtStatusToDosError(status));
            }
            int lengthInBytes = (ushort)Marshal.ReadInt16(buffer);
            IntPtr text = Marshal.ReadIntPtr(buffer, IntPtr.Size);
            return Marshal.PtrToStringUni(text, lengthInBytes / sizeof(char));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static SafeProcessHandle Open(int processId)
    {
        SafeProcessHandle process = OpenProcess(QueryLimitedInformation, false, processId);
        if (process.IsInvalid)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        return process;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint desiredAccess, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "QueryFullProcessImageNameW")]
    private static extern bool QueryFullProcessImageName(SafeProcessHandle process, int flags, [Out] char[] path, ref int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    [DllImport("kernel32.dll")]
    private static extern uint GetPriorityClass(SafeProcessHandle process);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool Process32FirstW(SafeFileHandle snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool Process32NextW(SafeFileHandle snapshot, ref ProcessEntry entry);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(SafeProcessHandle process, int informationClass, IntPtr information, int informationLength, out int returnLength);

    [DllImport("ntdll.dll")]
    private static extern int RtlNtStatusToDosError(int status);
}
