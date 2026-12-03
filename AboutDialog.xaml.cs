using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Navigation;

namespace GestionnaireDesTaches98;

public partial class AboutDialog : RetroWindow
{
    private const int FirstWindows11Build = 22000;
    private const int ChromaClicksRequired = 7;

    private int screenIconClicks;

    public AboutDialog(Window owner)
    {
        InitializeComponent();
        Owner = owner;

        Assembly application = typeof(AboutDialog).Assembly;
        Version version = application.GetName().Version!;
        VersionText.Text = $"Version {version.Major}.{version.Minor} (Build {version.Build})";
        CopyrightText.Text = application.GetCustomAttribute<AssemblyCopyrightAttribute>()!.Copyright;

        WindowsText.Text = DescribeWindows(Environment.OSVersion.Version);
    }

    private static string DescribeWindows(Version windows)
    {
        string name = "Windows 10";
        if (windows.Build >= FirstWindows11Build)
        {
            name = "Windows 11";
        }
        return $"{name} (build {windows.Build})";
    }

    private void OpenRepository(object sender, RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true })?.Dispose();
        e.Handled = true;
    }

    private void CloseDialog(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void ClickScreenIcon(object sender, MouseButtonEventArgs e)
    {
        screenIconClicks++;
        if (screenIconClicks == ChromaClicksRequired)
        {
            screenIconClicks = 0;
            ChromaTitleBar.Toggle();
        }
    }
}
