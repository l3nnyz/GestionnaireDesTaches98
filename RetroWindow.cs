using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace GestionnaireDesTaches98;

public class RetroWindow : Window
{
    private const int CornerPreferenceAttribute = 33;
    private const int DoNotRoundCorners = 1;

    public RetroWindow()
    {
        SetResourceReference(StyleProperty, "RetroWindowStyle");
        CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand, (_, _) => Close()));
        CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand, (_, _) => SystemCommands.MinimizeWindow(this)));
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        IntPtr handle = new WindowInteropHelper(this).Handle;
        int cornerPreference = DoNotRoundCorners;
        DwmSetWindowAttribute(handle, CornerPreferenceAttribute, ref cornerPreference, sizeof(int));
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        InvalidateMeasure();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
