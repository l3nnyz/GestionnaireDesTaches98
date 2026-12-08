using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace GestionnaireDesTaches98;

public sealed class ApplicationWindow : INotifyPropertyChanged
{
    private const int OwnerRelation = 4;
    private const int ExtendedStyleIndex = -20;
    private const long ToolWindowStyle = 0x80;
    private const int CloakedAttribute = 14;
    private const int RestoreWindow = 9;
    private const uint CloseMessage = 0x0010;
    private const string DesktopClassName = "Progman";

    private delegate bool WindowVisitor(IntPtr window, IntPtr context);

    private ApplicationWindow(IntPtr handle, string title)
    {
        Handle = handle;
        Title = title;
        GetWindowThreadProcessId(handle, out uint processId);
        ProcessId = (int)processId;
        Icon = ProcessIcons.ForProcess(ProcessId);
        IsResponding = !IsHungAppWindow(handle);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public IntPtr Handle { get; }

    public int ProcessId { get; }

    public ImageSource Icon { get; }

    public string Title { get; private set; }

    public bool IsResponding { get; private set; }

    public string StatusText
    {
        get
        {
            if (IsResponding)
            {
                return "En cours d'exécution";
            }
            return "Pas de réponse";
        }
    }

    public static List<ApplicationWindow> ReadOpenWindows(IReadOnlyDictionary<IntPtr, ApplicationWindow> knownWindows)
    {
        List<ApplicationWindow> openWindows = [];
        EnumWindows((handle, _) =>
        {
            string title = ReadTitle(handle);
            if (!IsTaskWindow(handle, title))
            {
                return true;
            }
            if (knownWindows.TryGetValue(handle, out ApplicationWindow? known))
            {
                known.Update(title);
                openWindows.Add(known);
            }
            else
            {
                openWindows.Add(new ApplicationWindow(handle, title));
            }
            return true;
        }, IntPtr.Zero);
        return openWindows;
    }

    public void SwitchTo()
    {
        if (IsIconic(Handle))
        {
            ShowWindow(Handle, RestoreWindow);
        }
        SetForegroundWindow(Handle);
    }

    public void RequestClose()
    {
        PostMessage(Handle, CloseMessage, IntPtr.Zero, IntPtr.Zero);
    }

    private void Update(string title)
    {
        if (title != Title)
        {
            Title = title;
            Notify(nameof(Title));
        }

        bool isResponding = !IsHungAppWindow(Handle);
        if (isResponding != IsResponding)
        {
            IsResponding = isResponding;
            Notify(nameof(StatusText));
        }
    }

    private static bool IsTaskWindow(IntPtr handle, string title)
    {
        if (title.Length == 0 || !IsWindowVisible(handle))
        {
            return false;
        }
        if (GetWindow(handle, OwnerRelation) != IntPtr.Zero)
        {
            return false;
        }
        if ((GetWindowLongPtr(handle, ExtendedStyleIndex).ToInt64() & ToolWindowStyle) != 0)
        {
            return false;
        }
        if (DwmGetWindowAttribute(handle, CloakedAttribute, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
        {
            return false;
        }
        return ReadClassName(handle) != DesktopClassName;
    }

    private static string ReadTitle(IntPtr handle)
    {
        int length = GetWindowTextLength(handle);
        if (length == 0)
        {
            return "";
        }
        char[] title = new char[length + 1];
        int copied = GetWindowText(handle, title, title.Length);
        return new string(title, 0, copied);
    }

    private static string ReadClassName(IntPtr handle)
    {
        char[] className = new char[256];
        int copied = GetClassName(handle, className, className.Length);
        return new string(className, 0, copied);
    }

    private void Notify(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(WindowVisitor visitor, IntPtr context);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, int relation);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetWindowTextLengthW")]
    private static extern int GetWindowTextLength(IntPtr window);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetWindowTextW")]
    private static extern int GetWindowText(IntPtr window, [Out] char[] text, int maxLength);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetClassNameW")]
    private static extern int GetClassName(IntPtr window, [Out] char[] className, int maxLength);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsHungAppWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int showCommand);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
}
