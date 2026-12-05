using System.ComponentModel;
using System.ServiceProcess;

namespace GestionnaireDesTaches98;

public sealed class ServiceRow : INotifyPropertyChanged
{
    public ServiceRow(ServiceController service)
    {
        Name = service.ServiceName;
        DisplayName = service.DisplayName;
        Update(service);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name { get; }

    public string DisplayName { get; }

    public string StartupText { get; private set; } = "";

    public ServiceControllerStatus Status { get; private set; }

    public bool CanStop { get; private set; }

    public string StatusText
    {
        get
        {
            switch (Status)
            {
                case ServiceControllerStatus.Running:
                    return "En cours d'exécution";
                case ServiceControllerStatus.Stopped:
                    return "Arrêté";
                case ServiceControllerStatus.StartPending:
                    return "Démarrage...";
                case ServiceControllerStatus.StopPending:
                    return "Arrêt...";
                case ServiceControllerStatus.Paused:
                    return "Suspendu";
                case ServiceControllerStatus.PausePending:
                    return "Suspension...";
                default:
                    return "Reprise...";
            }
        }
    }

    public void Update(ServiceController service)
    {
        ServiceControllerStatus status = service.Status;
        if (status != Status)
        {
            Status = status;
            CanStop = service.CanStop;
            StartupText = DescribeStartType(service);
            Notify(nameof(StatusText));
            Notify(nameof(StartupText));
        }
    }

    private static string DescribeStartType(ServiceController service)
    {
        switch (service.StartType)
        {
            case ServiceStartMode.Automatic:
                return "Automatique";
            case ServiceStartMode.Manual:
                return "Manuel";
            case ServiceStartMode.Disabled:
                return "Désactivé";
            default:
                return "Système";
        }
    }

    private void Notify(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
