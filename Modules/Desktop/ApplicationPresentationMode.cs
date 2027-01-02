namespace Lockdown_and_Focus.Desktop;

/// <summary>Presentation strategy for one explicitly configured desktop executable.</summary>
internal enum ApplicationPresentationMode
{
    /// <summary>Hosts the actual foreign HWND for ordinary native interaction.</summary>
    NativeEmbedding,
    /// <summary>Displays a read-only live capture of the selected independent window.</summary>
    GraphicsCapture,
    /// <summary>Leaves the application as an ordinary independent desktop window.</summary>
    DesktopCompatibility,
    /// <summary>Aligns an independent desktop window with a workspace opening.</summary>
    VirtualEmbedding
}
