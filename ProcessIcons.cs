using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GestionnaireDesTaches98;

internal static class ProcessIcons
{
    private const uint LargeToSmallIcon = 0x100 | 0x1;
    private const uint UseFileAttributes = 0x10;
    private const uint NormalFileAttribute = 0x80;

    private static readonly Dictionary<string, ImageSource> IconsByPath = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Lazy<ImageSource> GenericProgramIcon = new(() => Load("program.exe", NormalFileAttribute, LargeToSmallIcon | UseFileAttributes));

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileDescription
    {
        public IntPtr IconHandle;
        public int IconIndex;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string TypeName;
    }

    public static ImageSource ForProcess(int processId)
    {
        string path;
        try
        {
            path = NativeProcess.ReadImagePath(processId);
        }
        catch (Win32Exception)
        {
            return GenericProgramIcon.Value;
        }
        return ForFile(path);
    }

    public static ImageSource ForFile(string path)
    {
        if (!IconsByPath.TryGetValue(path, out ImageSource? icon))
        {
            try
            {
                icon = Load(path, 0, LargeToSmallIcon);
            }
            catch (Win32Exception)
            {
                icon = GenericProgramIcon.Value;
            }
            IconsByPath[path] = icon;
        }
        return icon;
    }

    private static ImageSource Load(string path, uint attributes, uint flags)
    {
        FileDescription description = new();
        SHGetFileInfo(path, attributes, ref description, (uint)Marshal.SizeOf<FileDescription>(), flags);
        if (description.IconHandle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            BitmapSource icon = Imaging.CreateBitmapSourceFromHIcon(description.IconHandle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            icon.Freeze();
            return icon;
        }
        finally
        {
            DestroyIcon(description.IconHandle);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string path, uint fileAttributes, ref FileDescription description, uint descriptionSize, uint flags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr iconHandle);
}
