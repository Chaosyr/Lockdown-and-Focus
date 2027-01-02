using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lockdown_and_Focus.Presentation;

/// <summary>Reads associated file icons without launching an executable.</summary>
/// <remarks>Original icon extraction in MainWindow was credited to https://stackoverflow.com/a/6008639 (CC BY-SA 3.0). This uses the Windows shell API instead.</remarks>
internal static class ToolIcons
{
    /// <summary>Returns a frozen icon image, or null if the file has no accessible icon.</summary>
    /// <param name="path">Optional executable or icon path.</param>
    /// <returns>WPF image independent of the native icon handle.</returns>
    internal static ImageSource? Read(string? path)
    {
        path = path?.Trim().Trim('"');
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
            return null;
        IntPtr icon = IntPtr.Zero;
        try
        {
            const uint iconFlag = 0x100;
            if (SHGetFileInfo(path, 0, out FileInfoNative info, (uint)Marshal.SizeOf<FileInfoNative>(), iconFlag) == IntPtr.Zero)
                return null;
            icon = info.Icon;
            if (icon == IntPtr.Zero)
                return null;
            var image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine("Tool icon unavailable: " + exception.Message);
            return null;
        }
        finally
        {
            if (icon != IntPtr.Zero)
                DestroyIcon(icon);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FileInfoNative
    {
        internal IntPtr Icon;
        internal int IconIndex;
        internal uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] internal string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] internal string TypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string path, uint attributes, out FileInfoNative info, uint size, uint flags);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);
}
