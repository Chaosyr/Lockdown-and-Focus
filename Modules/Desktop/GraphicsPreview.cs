using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.Graphics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using WinRT;

namespace Lockdown_and_Focus.Desktop;

/// <summary>
/// Presents a bounded, read-only preview of one verified top-level window using Windows Graphics Capture.
/// </summary>
/// <remarks>Frames remain in memory. No input is forwarded, no audio is captured, and the OS capture indicator is not disabled.</remarks>
internal sealed class GraphicsPreview : IDisposable
{
    private const int MaximumPixels = 4096 * 2160;
    private const DirectXPixelFormat Format = DirectXPixelFormat.B8G8R8A8UIntNormalized;
    private readonly IntPtr window;
    private readonly int processId;
    private readonly Dispatcher dispatcher;
    private readonly Action<GraphicsPreview, BitmapSource?, string> publish;
    private readonly DispatcherTimer timer;
    private GraphicsCaptureItem? item;
    private IDirect3DDevice? device;
    private Direct3D11CaptureFramePool? pool;
    private GraphicsCaptureSession? session;
    private SizeInt32 size;
    private WriteableBitmap? image;
    private byte[]? pixels;
    private Windows.Storage.Streams.Buffer? buffer;
    private bool busy;
    private bool stopped;
    private DateTimeOffset? lastFrame;
    /// <summary>Whether this capture has stopped or failed.</summary>
    internal bool IsStopped => stopped;

    /// <summary>Creates a capture for an explicitly selected, currently valid window.</summary>
    /// <param name="window">Verified independent HWND.</param>
    /// <param name="processId">Expected process identifier.</param>
    /// <param name="dispatcher">Owning WPF dispatcher.</param>
    /// <param name="publish">UI-only frame and status sink.</param>
    internal GraphicsPreview(IntPtr window, int processId, Dispatcher dispatcher,
        Action<GraphicsPreview, BitmapSource?, string> publish)
    {
        this.window = window;
        this.processId = processId;
        this.dispatcher = dispatcher;
        this.publish = publish;
        timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(125) };
        timer.Tick += ReadFrame;
        try
        {
            if (!GraphicsCaptureSession.IsSupported())
                throw new NotSupportedException("Windows Graphics Capture is unavailable.");
            if (!RunningApplications.IsCandidate(window, processId))
                throw new InvalidOperationException("The selected window is no longer an independent desktop window.");
            item = CaptureInterop.CreateItem(window);
            size = item.Size;
            ValidateSize(size);
            device = CaptureInterop.CreateDevice();
            pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device, Format, 2, size);
            session = pool.CreateCaptureSession(item);
            item.Closed += ItemClosed;
            session.StartCapture();
            timer.Start();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Rejects oversized surfaces before allocating frame buffers.</summary>
    private static void ValidateSize(SizeInt32 value)
    {
        if (value.Width <= 0 || value.Height <= 0 || (long)value.Width * value.Height > MaximumPixels)
            throw new NotSupportedException("Preview requires a visible window of at most 8,847,360 pixels.");
    }

    /// <summary>Stops the preview on the owning dispatcher when the capture target closes.</summary>
    private void ItemClosed(GraphicsCaptureItem sender, object args)
    {
        if (!dispatcher.HasShutdownStarted)
            _ = dispatcher.BeginInvoke(new Action(() => End("Capture target closed. Select another window.")));
    }

    /// <summary>Polls the free-threaded frame pool at a bounded rate; at most one copy is in flight.</summary>
    private async void ReadFrame(object? sender, EventArgs args)
    {
        if (stopped || busy || pool is null || device is null)
            return;
        busy = true;
        try
        {
            if (!RunningApplications.IsCandidate(window, processId))
            {
                End("Capture target is no longer available. Select the window again.");
                return;
            }
            if (CaptureInterop.IsIconic(window))
            {
                image = null;
                publish(this, null, "Preview paused while the application is minimized. Restore it using Windows.");
                return;
            }

            SizeInt32 nextSize;
            using (var frame = pool.TryGetNextFrame())
            {
                if (frame is null)
                {
                    string status = lastFrame is null ? "Waiting for captured frames. Protected or minimized content may be unavailable." :
                        $"Preview only. Last frame {lastFrame.Value.ToLocalTime():HH:mm:ss}; use the original window to interact.";
                    publish(this, image, status);
                    return;
                }
                nextSize = frame.ContentSize;
                if (nextSize.Width <= 0 || nextSize.Height <= 0)
                    return;
                ValidateSize(nextSize);
                if (nextSize.Width == size.Width && nextSize.Height == size.Height)
                {
                    using var bitmap = await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface, BitmapAlphaMode.Ignore);
                    if (stopped)
                        return;
                    // Do not render undefined padding when a surface and content rectangle differ.
                    if (bitmap.PixelWidth != size.Width || bitmap.PixelHeight != size.Height ||
                        bitmap.BitmapPixelFormat != BitmapPixelFormat.Bgra8)
                        throw new InvalidOperationException("The captured surface format or size is unsupported.");
                    int stride = checked(size.Width * 4);
                    int bytes = checked(stride * size.Height);
                    if (pixels is null || pixels.Length != bytes)
                    {
                        pixels = new byte[bytes];
                        buffer = new Windows.Storage.Streams.Buffer((uint)bytes);
                    }
                    buffer!.Length = (uint)bytes;
                    bitmap.CopyToBuffer(buffer);
                    using var reader = DataReader.FromBuffer(buffer);
                    reader.ReadBytes(pixels);
                    image ??= new WriteableBitmap(size.Width, size.Height, 96, 96, PixelFormats.Bgr32, null);
                    image.WritePixels(new Int32Rect(0, 0, size.Width, size.Height), pixels, stride, 0);
                    lastFrame = DateTimeOffset.Now;
                    publish(this, image, $"Live preview only · {size.Width} × {size.Height} · {lastFrame.Value:HH:mm:ss}");
                    return;
                }
            }
            if (!stopped)
            {
                // Release the old frame before rebuilding the pool at the new content size.
                pool.Recreate(device, Format, 2, nextSize);
                size = nextSize;
                image = null;
                pixels = null;
                buffer = null;
                lastFrame = null;
                publish(this, null, "Preview resizing…");
            }
        }
        catch (Exception exception)
        {
            if (!stopped)
                End("Capture stopped: " + exception.Message);
        }
        finally
        {
            busy = false;
            if (stopped)
                ReleaseResources();
        }
    }

    /// <summary>Stops capture and reports a terminal state to the tab.</summary>
    private void End(string message)
    {
        if (stopped)
            return;
        Dispose();
        publish(this, null, message);
    }

    /// <summary>Stops new frames immediately and releases resources after any in-flight copy returns.</summary>
    public void Dispose()
    {
        if (stopped)
            return;
        stopped = true;
        timer.Stop();
        timer.Tick -= ReadFrame;
        if (item is not null)
            item.Closed -= ItemClosed;
        CloseResource(session);
        session = null;
        image = null;
        if (!busy)
            ReleaseResources();
    }

    /// <summary>Releases capture resources independently, including on partial initialization failure.</summary>
    private void ReleaseResources()
    {
        CloseResource(pool);
        CloseResource(device);
        pool = null;
        device = null;
        item = null;
        image = null;
        pixels = null;
        buffer = null;
    }

    /// <summary>Disposes one resource without preventing cleanup of the others.</summary>
    private static void CloseResource(IDisposable? resource)
    {
        try { resource?.Dispose(); }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine("Capture cleanup: " + exception.Message); }
    }
}

/// <summary>Minimal native WinRT/Direct3D bridge for the selected-window capture API.</summary>
internal static class CaptureInterop
{
    private static readonly Guid ItemInterface = new("79C3F95B-31F7-4EC2-A464-632EF5D30760");
    private static readonly Guid ItemInterop = new("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356");
    private static readonly Guid DxgiDevice = new("54EC77FA-1377-44E6-8C32-88FD5F44C84C");

    /// <summary>Creates a WinRT capture item for the exact verified HWND, never for an entire display.</summary>
    internal static GraphicsCaptureItem CreateItem(IntPtr window)
    {
        const string className = "Windows.Graphics.Capture.GraphicsCaptureItem";
        IntPtr name = IntPtr.Zero, factory = IntPtr.Zero, item = IntPtr.Zero;
        try
        {
            Marshal.ThrowExceptionForHR(WindowsCreateString(className, (uint)className.Length, out name));
            Guid iid = ItemInterop;
            Marshal.ThrowExceptionForHR(RoGetActivationFactory(name, ref iid, out factory));
            IntPtr vtable = Marshal.ReadIntPtr(factory);
            var create = Marshal.GetDelegateForFunctionPointer<CreateForWindow>(Marshal.ReadIntPtr(vtable, 3 * IntPtr.Size));
            iid = ItemInterface;
            Marshal.ThrowExceptionForHR(create(factory, window, ref iid, out item));
            return GraphicsCaptureItem.FromAbi(item) ?? throw new InvalidOperationException("No capture item was returned.");
        }
        finally
        {
            if (item != IntPtr.Zero) Marshal.Release(item);
            if (factory != IntPtr.Zero) Marshal.Release(factory);
            if (name != IntPtr.Zero) WindowsDeleteString(name);
        }
    }

    /// <summary>Creates a BGRA-capable Direct3D 11 device, with software WARP fallback.</summary>
    internal static IDirect3DDevice CreateDevice()
    {
        IntPtr device = IntPtr.Zero, context = IntPtr.Zero, dxgi = IntPtr.Zero, projected = IntPtr.Zero;
        try
        {
            int hr = D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out device, out _, out context);
            if (hr < 0)
            {
                if (context != IntPtr.Zero) Marshal.Release(context);
                if (device != IntPtr.Zero) Marshal.Release(device);
                context = device = IntPtr.Zero;
                hr = D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out device, out _, out context);
            }
            Marshal.ThrowExceptionForHR(hr);
            Guid iid = DxgiDevice;
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(device, in iid, out dxgi));
            Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out projected));
            return MarshalInterface<IDirect3DDevice>.FromAbi(projected) ?? throw new InvalidOperationException("No Direct3D device was returned.");
        }
        finally
        {
            if (projected != IntPtr.Zero) Marshal.Release(projected);
            if (dxgi != IntPtr.Zero) Marshal.Release(dxgi);
            if (context != IntPtr.Zero) Marshal.Release(context);
            if (device != IntPtr.Zero) Marshal.Release(device);
        }
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CreateForWindow(IntPtr self, IntPtr window, ref Guid iid, out IntPtr item);

    [DllImport("combase.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int WindowsCreateString(string source, uint length, out IntPtr value);
    [DllImport("combase.dll", ExactSpelling = true)]
    private static extern int WindowsDeleteString(IntPtr value);
    [DllImport("combase.dll", ExactSpelling = true)]
    private static extern int RoGetActivationFactory(IntPtr className, ref Guid iid, out IntPtr factory);
    [DllImport("d3d11.dll", ExactSpelling = true)]
    private static extern int D3D11CreateDevice(IntPtr adapter, uint driver, IntPtr software, uint flags, IntPtr levels,
        uint levelCount, uint sdk, out IntPtr device, out uint featureLevel, out IntPtr context);
    [DllImport("d3d11.dll", ExactSpelling = true)]
    private static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgiDevice, out IntPtr device);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool IsIconic(IntPtr window);
}
