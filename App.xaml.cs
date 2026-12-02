using System.Windows;

namespace GestionnaireDesTaches98;

public partial class App : Application
{
    public const string ElevatedRestartArgument = "--elevated-restart";

    private const string InstanceMutexName = @"Local\taskmanager98simulation-mutex";

    private Mutex? instanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instanceMutex = new Mutex(false, InstanceMutexName, out bool isFirstInstance);
        if (!isFirstInstance && !e.Args.Contains(ElevatedRestartArgument))
        {
            RunningInstance.BringToFront();
            Shutdown();
            return;
        }
        new MainWindow().Show();
    }
}
