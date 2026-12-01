using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GestionnaireDesTaches98;

internal static class RunningInstance
{
    private const int RestoreWindow = 9;

    public static void BringToFront()
    {
        using Process currentProcess = Process.GetCurrentProcess();
        foreach (Process process in Process.GetProcessesByName(currentProcess.ProcessName))
        {
            using (process)
            {
                if (process.Id == currentProcess.Id || process.SessionId != currentProcess.SessionId)
                {
                    continue;
                }
                IntPtr window = process.MainWindowHandle;
                if (window == IntPtr.Zero)
                {
                    continue;
                }
                if (IsIconic(window))
                {
                    ShowWindow(window, RestoreWindow);
                }
                SetForegroundWindow(window);
            }
        }
    }

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int showCommand);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);
}
