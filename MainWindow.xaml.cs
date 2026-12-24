using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.ServiceProcess;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace GestionnaireDesTaches98;

public partial class MainWindow : RetroWindow
{
    private readonly ObservableCollection<ProcessRow> processRows = [];
    private readonly DispatcherTimer refreshTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly ObservableCollection<ServiceRow> serviceRows = [];
    private readonly ObservableCollection<ApplicationWindow> applicationWindows = [];
    private readonly ListCollectionView sortedRows;
    private ProcessRow? menuTarget;
    private ApplicationWindow? applicationTarget;
    private ServiceRow? serviceTarget;
    private StartupProgram? startupTarget;
    private GridViewColumnHeader? sortedHeader;
    private string sortedHeaderLabel = "";
    private ListSortDirection sortDirection;
    private bool refreshSuspended;
    private const int CancelledByUser = 1223;
    private static readonly TimeSpan ServiceStopTimeout = TimeSpan.FromSeconds(30);
    private readonly string processorModel = CpuModel.Read();

    public MainWindow()
    {
        InitializeComponent();
        RestartAsAdminItem.IsEnabled = !IsRunningAsAdministrator();

        sortedRows = (ListCollectionView)CollectionViewSource.GetDefaultView(processRows);
        sortedRows.IsLiveSorting = true;
        sortedRows.Filter = MatchesSearch;
        ProcessList.ItemsSource = processRows;
        SortBy(NameHeader, ListSortDirection.Ascending);

        ApplicationList.ItemsSource = applicationWindows;
        ServiceList.ItemsSource = serviceRows;
        CollectionViewSource.GetDefaultView(serviceRows).SortDescriptions.Add(new SortDescription(nameof(ServiceRow.DisplayName), ListSortDirection.Ascending));

        foreach (ProcessPriorityClass priority in ProcessPriorities.Ordered)
        {
            MenuItem option = new() { Header = ProcessPriorities.Describe(priority), Tag = priority };
            option.Click += ChangeTargetPriority;
            PriorityMenu.Items.Add(option);
        }

        RefreshProcesses();
        RefreshApplications();
        refreshTimer.Tick += RefreshOnTimer;
        refreshTimer.Start();
        StateChanged += PauseRefreshWhenMinimized;
    }

    private void PauseRefreshWhenMinimized(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            refreshTimer.Stop();
            return;
        }
        if (refreshSuspended)
        {
            return;
        }
        RefreshProcesses();
        refreshTimer.Start();
    }

    private void RefreshProcesses()
    {
        Process[] running = Process.GetProcesses();
        Dictionary<int, Process> runningById = running.ToDictionary(process => process.Id);

        for (int index = processRows.Count - 1; index >= 0; index--)
        {
            if (!runningById.ContainsKey(processRows[index].Id))
            {
                processRows.RemoveAt(index);
            }
        }

        Dictionary<int, ProcessRow> rowsById = processRows.ToDictionary(row => row.Id);
        foreach (Process process in running)
        {
            if (rowsById.TryGetValue(process.Id, out ProcessRow? row))
            {
                row.Update(process);
            }
            else
            {
                processRows.Add(new ProcessRow(process));
            }
            process.Dispose();
        }

        if (ProcessTreeItem.IsChecked)
        {
            ProcessTree.Arrange(processRows, NativeProcess.ReadParentIds());
            sortedRows.Refresh();
        }
        else
        {
            ProcessTree.Arrange(processRows, new Dictionary<int, int>());
        }

        double totalCpuPercent = processRows.Sum(row => row.CpuPercent);
        StatusText.Text = $"Processus : {processRows.Count}   CPU : {totalCpuPercent:0} %   Mémoire : {NativeProcess.ReadMemoryLoadPercent()} %   -   {processorModel}";
    }

    private bool MatchesSearch(object row)
    {
        return ((ProcessRow)row).Name.Contains(SearchBox.Text, StringComparison.OrdinalIgnoreCase);
    }

    private void FilterProcesses(object sender, TextChangedEventArgs e)
    {
        sortedRows.Refresh();
    }

    private void SortByColumn(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not GridViewColumnHeader { Tag: string } header)
        {
            return;
        }

        if (ProcessTreeItem.IsChecked)
        {
            SetProcessTree(false);
        }

        ListSortDirection direction = ListSortDirection.Ascending;
        if (header == sortedHeader && sortDirection == ListSortDirection.Ascending)
        {
            direction = ListSortDirection.Descending;
        }
        SortBy(header, direction);
    }

    private void SortBy(GridViewColumnHeader header, ListSortDirection direction)
    {
        if (sortedHeader is not null)
        {
            sortedHeader.Content = sortedHeaderLabel;
        }
        sortedHeader = header;
        sortedHeaderLabel = (string)header.Content;
        sortDirection = direction;

        string arrow = " ▲";
        if (direction == ListSortDirection.Descending)
        {
            arrow = " ▼";
        }
        header.Content = sortedHeaderLabel + arrow;

        string property = (string)header.Tag;
        using (sortedRows.DeferRefresh())
        {
            sortedRows.SortDescriptions.Clear();
            sortedRows.SortDescriptions.Add(new SortDescription(property, direction));
            sortedRows.LiveSortingProperties.Clear();
            sortedRows.LiveSortingProperties.Add(property);
            if (property != nameof(ProcessRow.Id))
            {
                sortedRows.SortDescriptions.Add(new SortDescription(nameof(ProcessRow.Id), ListSortDirection.Ascending));
            }
        }
    }

    private void ShowRunDialog(object sender, RoutedEventArgs e)
    {
        RunDialog dialog = new(this);
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        RunCommand command = RunCommand.Parse(dialog.Command);
        try
        {
            Process.Start(new ProcessStartInfo(command.FileName) { Arguments = command.Arguments, UseShellExecute = true })?.Dispose();
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException)
        {
            MessageDialog.ShowError(this, "Exécuter", $"Impossible d'ouvrir « {dialog.Command} » : {error.Message}");
        }
    }

    private void QuitApplication(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void RestartAsAdministrator(object sender, RoutedEventArgs e)
    {
        ProcessStartInfo elevatedStart = new(Environment.ProcessPath!)
        {
            Arguments = App.ElevatedRestartArgument,
            UseShellExecute = true,
            Verb = "runas",
        };
        try
        {
            Process.Start(elevatedStart)?.Dispose();
        }
        catch (Win32Exception error)
        {
            if (error.NativeErrorCode != CancelledByUser)
            {
                MessageDialog.ShowError(this, "Relancer en administrateur", $"Impossible de relancer l'application : {error.Message}");
            }
            return;
        }
        Close();
    }

    private static bool IsRunningAsAdministrator()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private void ChangeRefreshSpeed(object sender, RoutedEventArgs e)
    {
        MenuItem chosen = (MenuItem)sender;
        int seconds = int.Parse((string)chosen.Tag);

        foreach (MenuItem speed in RefreshSpeedMenu.Items.OfType<MenuItem>())
        {
            speed.IsChecked = speed == chosen;
        }

        refreshSuspended = seconds == 0;
        if (refreshSuspended)
        {
            refreshTimer.Stop();
            return;
        }

        refreshTimer.Interval = TimeSpan.FromSeconds(seconds);
        refreshTimer.Start();
    }

    private void RefreshOnTimer(object? sender, EventArgs e)
    {
        RefreshProcesses();
        if (Tabs.SelectedItem == ApplicationsTab)
        {
            RefreshApplications();
        }
        else if (Tabs.SelectedItem == ServicesTab)
        {
            RefreshServices();
        }
    }

    private void RefreshNow(object sender, RoutedEventArgs e)
    {
        RefreshProcesses();
        RefreshSelectedTabList();
    }

    private void RefreshOnF5(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5)
        {
            RefreshProcesses();
            RefreshSelectedTabList();
        }
    }

    private void ToggleAlwaysOnTop(object sender, RoutedEventArgs e)
    {
        Topmost = AlwaysOnTopItem.IsChecked;
    }

    private void ToggleProcessTree(object sender, RoutedEventArgs e)
    {
        SetProcessTree(ProcessTreeItem.IsChecked);
    }

    private void SetProcessTree(bool enabled)
    {
        ProcessTreeItem.IsChecked = enabled;
        if (enabled)
        {
            sortedRows.CustomSort = ProcessTree.ByTreeOrder;
        }
        else
        {
            sortedRows.CustomSort = null;
        }
        RefreshProcesses();
    }

    private void ShowAbout(object sender, RoutedEventArgs e)
    {
        new AboutDialog(this).ShowDialog();
    }

    private void RememberMenuTarget(object sender, ContextMenuEventArgs e)
    {
        if (ProcessList.SelectedItem is ProcessRow selected)
        {
            menuTarget = selected;
        }
        else
        {
            e.Handled = true;
        }
    }

    private void KillSelectedProcessOnDelete(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && ProcessList.SelectedItem is ProcessRow selected)
        {
            menuTarget = selected;
            KillTargetProcess(sender, e);
        }
    }

    private void KillTargetProcess(object sender, RoutedEventArgs e)
    {
        ProcessRow target = menuTarget!;
        string question = $"Voulez-vous vraiment terminer « {target.Name} » (PID {target.Id}) ?";
        if (!MessageDialog.Confirm(this, "Terminer le processus", question))
        {
            return;
        }

        try
        {
            using Process process = Process.GetProcessById(target.Id);
            process.Kill();
        }
        catch (Exception error) when (error is Win32Exception or ArgumentException or InvalidOperationException)
        {
            MessageDialog.ShowError(this, "Terminer le processus", $"Impossible de terminer « {target.Name} » : {error.Message}");
        }
        RefreshProcesses();
    }

    private void ShowTargetPath(object sender, RoutedEventArgs e)
    {
        ProcessRow target = menuTarget!;
        string path;
        try
        {
            path = NativeProcess.ReadImagePath(target.Id);
        }
        catch (Win32Exception error)
        {
            MessageDialog.ShowError(this, "Chemin d'accès", $"Impossible de lire le chemin de « {target.Name} » : {error.Message}");
            return;
        }
        MessageDialog.ShowDetail(this, $"Chemin d'accès - {target.Name}", path);
    }

    private void OpenTargetLocation(object sender, RoutedEventArgs e)
    {
        ProcessRow target = menuTarget!;
        string path;
        try
        {
            path = NativeProcess.ReadImagePath(target.Id);
        }
        catch (Win32Exception error)
        {
            MessageDialog.ShowError(this, "Ouvrir l'emplacement", $"Impossible de lire le chemin de « {target.Name} » : {error.Message}");
            return;
        }
        Process.Start("explorer.exe", $"/select,\"{path}\"")?.Dispose();
    }

    private void ShowTargetCommandLine(object sender, RoutedEventArgs e)
    {
        ProcessRow target = menuTarget!;
        string commandLine;
        try
        {
            commandLine = NativeProcess.ReadCommandLine(target.Id);
        }
        catch (Win32Exception error)
        {
            MessageDialog.ShowError(this, "Arguments", $"Impossible de lire les arguments de « {target.Name} » : {error.Message}");
            return;
        }
        MessageDialog.ShowDetail(this, $"Arguments - {target.Name}", commandLine);
    }

    private void CheckTargetPriority(object sender, RoutedEventArgs e)
    {
        foreach (MenuItem option in PriorityMenu.Items)
        {
            option.IsChecked = (ProcessPriorityClass)option.Tag == menuTarget!.PriorityClass;
        }
    }

    private void ChangeTargetPriority(object sender, RoutedEventArgs e)
    {
        ProcessRow target = menuTarget!;
        ProcessPriorityClass priority = (ProcessPriorityClass)((MenuItem)sender).Tag;
        try
        {
            using Process process = Process.GetProcessById(target.Id);
            process.PriorityClass = priority;
        }
        catch (Exception error) when (error is Win32Exception or ArgumentException or InvalidOperationException)
        {
            MessageDialog.ShowError(this, "Priorité", $"Impossible de changer la priorité de « {target.Name} » : {error.Message}");
        }
        RefreshProcesses();
    }

    private void RefreshSelectedTab(object sender, SelectionChangedEventArgs e)
    {
        if (e.OriginalSource == Tabs)
        {
            RefreshSelectedTabList();
        }
    }

    private void RefreshSelectedTabList()
    {
        if (Tabs.SelectedItem == ApplicationsTab)
        {
            RefreshApplications();
        }
        else if (Tabs.SelectedItem == ServicesTab)
        {
            RefreshServices();
        }
        else if (Tabs.SelectedItem == StartupTab)
        {
            RefreshStartupPrograms();
        }
    }

    private void RefreshApplications()
    {
        Dictionary<IntPtr, ApplicationWindow> knownWindows = applicationWindows.ToDictionary(window => window.Handle);
        List<ApplicationWindow> openWindows = ApplicationWindow.ReadOpenWindows(knownWindows);
        HashSet<IntPtr> openHandles = openWindows.Select(window => window.Handle).ToHashSet();

        for (int index = applicationWindows.Count - 1; index >= 0; index--)
        {
            if (!openHandles.Contains(applicationWindows[index].Handle))
            {
                applicationWindows.RemoveAt(index);
            }
        }

        foreach (ApplicationWindow window in openWindows)
        {
            if (!knownWindows.ContainsKey(window.Handle))
            {
                applicationWindows.Add(window);
            }
        }
    }

    private void RememberApplicationTarget(object sender, ContextMenuEventArgs e)
    {
        if (ApplicationList.SelectedItem is ApplicationWindow selected)
        {
            applicationTarget = selected;
        }
        else
        {
            e.Handled = true;
        }
    }

    private void SwitchToSelectedApplication(object sender, MouseButtonEventArgs e)
    {
        if (ApplicationList.SelectedItem is ApplicationWindow selected)
        {
            selected.SwitchTo();
        }
    }

    private void SwitchToTargetApplication(object sender, RoutedEventArgs e)
    {
        applicationTarget!.SwitchTo();
    }

    private void CloseTargetApplication(object sender, RoutedEventArgs e)
    {
        applicationTarget!.RequestClose();
    }

    private void GoToTargetProcess(object sender, RoutedEventArgs e)
    {
        ProcessRow? process = processRows.FirstOrDefault(row => row.Id == applicationTarget!.ProcessId);
        if (process is null)
        {
            MessageDialog.ShowError(this, "Aller au processus", $"Le processus de « {applicationTarget!.Title} » n'existe plus.");
            return;
        }

        SearchBox.Clear();
        Tabs.SelectedItem = ProcessesTab;
        ProcessList.SelectedItem = process;
        ProcessList.ScrollIntoView(process);
        ProcessList.Focus();
    }

    private void RefreshServices()
    {
        ServiceController[] services = ServiceController.GetServices();
        HashSet<string> installedNames = services.Select(service => service.ServiceName).ToHashSet();

        for (int index = serviceRows.Count - 1; index >= 0; index--)
        {
            if (!installedNames.Contains(serviceRows[index].Name))
            {
                serviceRows.RemoveAt(index);
            }
        }

        Dictionary<string, ServiceRow> rowsByName = serviceRows.ToDictionary(row => row.Name);
        foreach (ServiceController service in services)
        {
            try
            {
                if (rowsByName.TryGetValue(service.ServiceName, out ServiceRow? row))
                {
                    row.Update(service);
                }
                else
                {
                    serviceRows.Add(new ServiceRow(service));
                }
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                service.Dispose();
            }
        }
    }

    private void PrepareServiceMenu(object sender, ContextMenuEventArgs e)
    {
        if (ServiceList.SelectedItem is not ServiceRow selected)
        {
            e.Handled = true;
            return;
        }

        serviceTarget = selected;
        bool isStoppable = selected.Status == ServiceControllerStatus.Running && selected.CanStop;
        StartServiceItem.IsEnabled = selected.Status == ServiceControllerStatus.Stopped;
        StopServiceItem.IsEnabled = isStoppable;
        RestartServiceItem.IsEnabled = isStoppable;
    }

    private async void StartTargetService(object sender, RoutedEventArgs e)
    {
        await ControlTargetService("démarrer", service => service.Start());
    }

    private async void StopTargetService(object sender, RoutedEventArgs e)
    {
        await ControlTargetService("arrêter", service => service.Stop());
    }

    private async void RestartTargetService(object sender, RoutedEventArgs e)
    {
        await ControlTargetService("redémarrer", service =>
        {
            service.Stop();
            service.WaitForStatus(ServiceControllerStatus.Stopped, ServiceStopTimeout);
            service.Start();
        });
    }

    private async Task ControlTargetService(string verb, Action<ServiceController> control)
    {
        ServiceRow target = serviceTarget!;
        try
        {
            await Task.Run(() =>
            {
                using ServiceController service = new(target.Name);
                control(service);
            });
        }
        catch (Exception error) when (error is InvalidOperationException or System.ServiceProcess.TimeoutException)
        {
            string reason = error.Message;
            if (error.InnerException is Win32Exception windowsError)
            {
                reason = windowsError.Message;
            }
            MessageDialog.ShowError(this, "Services", $"Impossible de {verb} le service « {target.DisplayName} » : {reason}");
        }
        RefreshServices();
    }

    private void RefreshStartupPrograms()
    {
        StartupList.ItemsSource = StartupProgram.ReadAll().OrderBy(program => program.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private void RememberStartupTarget(object sender, ContextMenuEventArgs e)
    {
        if (StartupList.SelectedItem is not StartupProgram selected)
        {
            e.Handled = true;
            return;
        }

        startupTarget = selected;
        if (selected.IsEnabled)
        {
            ToggleStartupItem.Header = "_Désactiver";
        }
        else
        {
            ToggleStartupItem.Header = "_Activer";
        }
    }

    private void ToggleTargetStartup(object sender, RoutedEventArgs e)
    {
        StartupProgram target = startupTarget!;
        try
        {
            target.SetEnabled(!target.IsEnabled);
        }
        catch (UnauthorizedAccessException)
        {
            MessageDialog.ShowError(this, "Démarrage", $"Impossible de modifier « {target.Name} » : les droits administrateur sont nécessaires.");
            return;
        }
        RefreshStartupPrograms();
    }

    private void OpenStartupLocation(object sender, RoutedEventArgs e)
    {
        StartupProgram target = startupTarget!;
        if (!File.Exists(target.FilePath))
        {
            MessageDialog.ShowError(this, "Ouvrir l'emplacement", $"Fichier introuvable : « {target.FilePath} »");
            return;
        }
        Process.Start("explorer.exe", $"/select,\"{target.FilePath}\"")?.Dispose();
    }

    private void ShowStartupCommand(object sender, RoutedEventArgs e)
    {
        StartupProgram target = startupTarget!;
        MessageDialog.ShowDetail(this, $"Commande - {target.Name}", target.Command);
    }
}
