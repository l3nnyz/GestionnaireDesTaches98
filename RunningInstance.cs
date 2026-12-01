using System.Runtime.InteropServices;

namespace GestionnaireDesTaches98;

internal static class RunningInstance
{
    private const string MainWindowTitle = "Gestionnaire des tâches";

    public static void BringToFront()
    {
        IntPtr window = FindWindow(null, MainWindowTitle);
        SetForegroundWindow(window);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? className, string windowTitle);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);
}
