using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Lockdown_and_Focus;

/// <summary>
/// Hosts a compatible directly launched desktop window in a dedicated native WPF child host.
/// </summary>
/// <remarks>Existing processes require explicit selection and exact executable-path verification. Incompatible programs remain normal desktop applications.</remarks>
public partial class Apps : UserControl, IDisposable
{
    /// <summary>Whether this session-local tab represents an explicitly selected additional document.</summary>
    internal bool IsAdditionalWindow { get; private set; }
    /// <summary>Exact configured executable path.</summary>
    private readonly string path;
    /// <summary>Original configured tool label, independent of additional document captions.</summary>
    private string resourceTitle;
    /// <summary>Dedicated native surface for the current tab.</summary>
    private readonly EmbeddedWindowHost host = new();
    /// <summary>Local preference store; no presentation choices are written until requested.</summary>
    private readonly FocusLocalStore presentationStore = new();
    /// <summary>Presentation backend selected for this tab.</summary>
    private ApplicationPresentationMode mode;
    /// <summary>Current read-only capture, when explicitly started.</summary>
    private GraphicsPreview? preview;
    /// <summary>Current explicitly started independent-window alignment.</summary>
    private VirtualWindowPresentation? virtualView;
    /// <summary>Recent virtual alignment events, kept in memory and copied only by request.</summary>
    private readonly Queue<string> virtualDiagnostics = new();

    /// <summary>Adds a bounded event to the current alignment report without persisting window data.</summary>
    private void TraceVirtual(string message)
    {
        if (virtualDiagnostics.Count >= 32)
            virtualDiagnostics.Dequeue();
        virtualDiagnostics.Enqueue($"{DateTime.Now:HH:mm:ss.fff} {message}");
    }
    /// <summary>Guards programmatic selector changes.</summary>
    private bool changingMode;
    /// <summary>Cancellation of the graceful close wait, never of the external process.</summary>
    private CancellationTokenSource? restartCancellation;
    /// <summary>Process directly launched or explicitly selected for this tab.</summary>
    private Process? process;
    /// <summary>Creation time of the chosen process.</summary>
    private DateTime processStarted;
    /// <summary>Specific selected window, retained across tab changes.</summary>
    private IntPtr preferredWindow;
    /// <summary>Periodic health check while the tab is visible.</summary>
    private readonly DispatcherTimer healthTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    /// <summary>Whether a user-requested graceful restart is pending.</summary>
    private bool restarting;
    /// <summary>Cancellation for pending window discovery.</summary>
    private CancellationTokenSource? discovery;
    /// <summary>Whether the view has been released.</summary>
    private bool disposed;
    /// <summary>Prevents queued attachment or relaunch during permanent tab cleanup.</summary>
    private bool releasingPermanently;
    /// <summary>Whether this tab is the selected workspace view.</summary>
    private bool selected;
    /// <summary>Whether the operator explicitly released the window while keeping this tab selected.</summary>
    private bool manuallyReleased;
    /// <summary>Whether this direct Office launch requires frame-specific discovery rather than generic window selection.</summary>
    private bool officeLaunch;
    /// <summary>Monotonic startup discovery deadline, zero when stopped.</summary>
    private long officeLaunchDeadline;
    /// <summary>Startup document HWNDs already accounted for, including subsequently closed tabs.</summary>
    private readonly HashSet<IntPtr> officeLaunchSeen = new();

    /// <summary>Creates an embedded desktop application view.</summary>
    /// <param name="path">Configured executable path.</param>
    /// <param name="title">Visible tool name.</param>
    public Apps(string path, string title)
    {
        InitializeComponent();
        this.path = path;
        resourceTitle = title;
        Title.Text = title;
        ApplicationIcon.Content = WorkspaceIcons.Resource(ToolIcons.Read(path), false);
        Target.Text = path;
        HostSlot.Content = host;
        try { mode = presentationStore.LoadApplicationPresentation(path); }
        catch (Exception exception) { Debug.WriteLine("Presentation preference: " + exception.Message); }
        ModeBox.SelectedIndex = (int)mode;
        ModeBox.SelectionChanged += ModeChanged;
        UpdateModeControls();
        LaunchButton.IsEnabled = File.Exists(path);
        AttachButton.IsEnabled = LaunchButton.IsEnabled;
        OtherWindowsButton.IsEnabled = LaunchButton.IsEnabled;
        AllWindowsButton.IsEnabled = LaunchButton.IsEnabled;
        Status.Text = LaunchButton.IsEnabled ? (JetBrainsInstallations.IsLauncher(path) ?
            "Launch the IDE, open a project, then select its project window using Select application window." :
            "Launch the configured application to embed its compatible main window.") :
            "Executable not found. Edit the task configuration to update its path.";
        Loaded += (_, _) =>
        {
            if (selected && !disposed && process is not null && discovery is null)
                Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
        };
        healthTimer.Tick += (_, _) => CheckHost();
        Unloaded += (_, _) => Deactivate();
    }

    /// <summary>Marks the view selected before WPF creates its native host.</summary>
    internal void ActivateView()
    {
        if (disposed || releasingPermanently)
            return;
        selected = true;
        // A saved capture preference is not permission to resume capture automatically.
        manuallyReleased = mode != ApplicationPresentationMode.NativeEmbedding;
        healthTimer.Start();
        if (manuallyReleased)
        {
            string message = mode == ApplicationPresentationMode.GraphicsCapture ? "Preview stopped. Choose Launch / start preview to capture again." :
                mode == ApplicationPresentationMode.VirtualEmbedding ? "Virtual embedding stopped. Choose Realign window to resume." : "Use the application normally on the desktop.";
            if (mode == ApplicationPresentationMode.VirtualEmbedding && !HasLiveSelection())
                message = "Select an existing application window or launch the application to begin virtual embedding.";
            ShowPlaceholder(message);
            Status.Text = message;
        }
        UpdateRealignActions();
        if (IsLoaded && !disposed && process is not null && discovery is null)
            Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
    }

    /// <summary>Updates the presentation controls without changing the task or external window.</summary>
    private void UpdateModeControls()
    {
        LaunchButton.Content = mode switch
        {
            ApplicationPresentationMode.GraphicsCapture => "Launch / start preview",
            ApplicationPresentationMode.VirtualEmbedding => "Launch / align window",
            ApplicationPresentationMode.DesktopCompatibility => "Launch on desktop",
            _ => "Launch and embed"
        };
        ModeHint.Text = mode switch
        {
            ApplicationPresentationMode.GraphicsCapture => "Read-only live preview. Interact with the real application through Windows. Capture stops when you leave this tab.",
            ApplicationPresentationMode.DesktopCompatibility => "The application remains independent. No window parenting, capture or input forwarding.",
            ApplicationPresentationMode.VirtualEmbedding => "Experimental: real input through a workspace opening. An initially maximized window is restored for alignment. Realign after moving or minimizing it. Workspace layout changes realign while the target stays in place. Other foreground windows temporarily suspend the opening without restoring or moving the target.",
            _ => RunningApplications.OfficeFrameClass(path) is not null ? "Office native hosting may interfere with custom ribbon and title-bar input. Virtual embedding is recommended if controls do not respond." : "Interact with a compatible native window inside the workspace. Release restores its desktop window."
        };
        RefreshButton.Content = mode switch
        {
            ApplicationPresentationMode.GraphicsCapture => "Restart preview",
            ApplicationPresentationMode.VirtualEmbedding => "Realign window",
            _ => "Refresh presentation"
        };
        DetachButton.Content = mode == ApplicationPresentationMode.GraphicsCapture ? "Stop preview" : "Release to desktop";
        UpdateRealignActions();
    }

    /// <summary>Checks the exact retained process and window identity without changing native state.</summary>
    private bool HasLiveSelection() =>
        process is not null && preferredWindow != IntPtr.Zero &&
        RunningApplications.Matches(process, path, processStarted) &&
        RunningApplications.WindowExists(preferredWindow, process.Id);

    /// <summary>Synchronizes both direct realignment buttons with the selected view's live presentation state.</summary>
    /// <remarks>Realignment is always explicit. A missing or closed document must be selected again.</remarks>
    private void UpdateRealignActions()
    {
        bool available = selected && !disposed && !releasingPermanently && !restarting &&
            discovery is null && mode == ApplicationPresentationMode.VirtualEmbedding &&
            virtualView is null && !host.IsAttached && preview is null && HasLiveSelection();
        QuickRealignButton.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
        PlaceholderRealignButton.Visibility = available ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Waits for the collapsed controls and presentation rectangle to settle before changing a foreign window.</summary>
    /// <param name="cancellation">Cancellation tied to the selected view.</param>
    /// <remarks>The wait is bounded and does not issue any native positioning requests.</remarks>
    private async Task WaitForVirtualLayoutAsync(CancellationToken cancellation)
    {
        // Allow the Fluent expander transition to complete, even when the target is already normal.
        await Task.Delay(350, cancellation);
        (Point TopLeft, Point BottomRight)? previous = null;
        int stable = 0;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            cancellation.ThrowIfCancellationRequested();
            if (disposed || !selected || !IsLoaded || releasingPermanently)
                throw new OperationCanceledException("The selected application view changed.");
            if (ApplicationControls.IsExpanded)
                throw new InvalidOperationException("Application controls were expanded during alignment. Collapse them and choose Realign window.");
            UpdateLayout();
            await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Render);
            cancellation.ThrowIfCancellationRequested();
            if (!PresentationArea.IsLoaded || !PresentationArea.IsVisible ||
                PresentationArea.ActualWidth <= 0 || PresentationArea.ActualHeight <= 0)
                throw new InvalidOperationException("The presentation area is unavailable.");
            var current = (PresentationArea.PointToScreen(new Point(0, 0)),
                PresentationArea.PointToScreen(new Point(PresentationArea.ActualWidth, PresentationArea.ActualHeight)));
            stable = previous.HasValue && previous.Value == current ? stable + 1 : 0;
            previous = current;
            if (stable >= 2)
            {
                TraceVirtual($"Collapsed layout settled: {current.Item1} to {current.Item2}.");
                return;
            }
            await Task.Delay(75, cancellation);
        }
        throw new InvalidOperationException("The workspace layout did not settle. Choose Realign window after layout changes finish.");
    }

    /// <summary>Releases the current backend before changing the selected presentation strategy.</summary>
    private void ModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (changingMode || ModeBox.SelectedIndex < 0 || !Enum.IsDefined((ApplicationPresentationMode)ModeBox.SelectedIndex))
            return;
        var requested = (ApplicationPresentationMode)ModeBox.SelectedIndex;
        if (requested == mode)
            return;
        if (disposed || restarting || discovery is not null || !Deactivate())
        {
            changingMode = true;
            ModeBox.SelectedIndex = (int)mode;
            changingMode = false;
            return;
        }
        mode = requested;
        selected = true;
        manuallyReleased = true;
        healthTimer.Start();
        UpdateModeControls();
        ShowPlaceholder("Presentation changed. Launch, select an application window or refresh to start.");
        Status.Text = "Presentation changed for this tab. Remember it explicitly to reuse it later.";
    }

    /// <summary>Switches the existing selected document to virtual embedding on explicit request.</summary>
    private async void TryVirtual_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || releasingPermanently || restarting || discovery is not null || !host.IsAttached ||
            process is null || !RunningApplications.Matches(process, path, processStarted))
            return;
        if (!Deactivate(keepBehind: false))
            return;
        mode = ApplicationPresentationMode.VirtualEmbedding;
        changingMode = true;
        try { ModeBox.SelectedIndex = (int)mode; }
        finally { changingMode = false; }
        selected = true;
        manuallyReleased = false;
        UpdateModeControls();
        healthTimer.Start();
        await AttachAsync();
    }

    /// <summary>Updates the read-only input warning and quick compatibility controls.</summary>
    private void UpdateNativeInputNotice()
    {
        bool attached = host.IsAttached && host.HasLiveChild;
        TryVirtualButton.Visibility = attached ? Visibility.Visible : Visibility.Collapsed;
        QuickReleaseButton.Visibility = attached || virtualView is not null ? Visibility.Visible : Visibility.Collapsed;
        bool disabled = attached && process is not null && NativeWindowDiagnostics.IsDisabled(preferredWindow, process.Id);
        InputNotice.Visibility = disabled ? Visibility.Visible : Visibility.Collapsed;
        InputNotice.Text = disabled
            ? "The hosted document is currently disabled, possibly by a modal dialog. Finish the application's own dialog or release it to desktop. Lockdown does not force-enable foreign windows."
            : "";
    }

    /// <summary>Persists the selected backend for this exact executable without granting capture consent.</summary>
    private void SaveMode_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            presentationStore.SaveApplicationPresentation(path, mode);
            Status.Text = "Presentation preference saved for this executable.";
        }
        catch (Exception exception) { Status.Text = "Could not save preference: " + exception.Message; }
    }

    /// <summary>Shows an ordinary WPF status surface instead of an empty native child.</summary>
    /// <param name="message">Explanation of the current presentation state.</param>
    private void ShowPlaceholder(string message)
    {
        HostSlot.Visibility = Visibility.Collapsed;
        PreviewImage.Visibility = Visibility.Collapsed;
        PreviewImage.Source = null;
        PresentationPlaceholder.Text = message;
        PresentationPlaceholderPanel.Visibility = Visibility.Visible;
        UpdateRealignActions();
    }

    /// <summary>Stops only the preview and clears the last captured frame immediately.</summary>
    private void StopPreview()
    {
        var previous = preview;
        preview = null;
        previous?.Dispose();
        PreviewImage.Source = null;
        PreviewImage.Visibility = Visibility.Collapsed;
    }

    /// <summary>Closes the workspace opening before restoring the independent application.</summary>
    private void StopVirtual(IntPtr behind = default)
    {
        if (virtualView is null)
            return;
        // Retain the instance if clearing the region fails, allowing a release retry.
        virtualView.Release(behind);
        virtualView = null;
        QuickReleaseButton.Visibility = Visibility.Collapsed;
        RefreshVisibilityButton.Visibility = Visibility.Collapsed;
    }

    /// <summary>Retries rendering at the current verified geometry without releasing or restarting the application.</summary>
    private void RefreshVisibility_Click(object sender, RoutedEventArgs e)
    {
        try { virtualView?.RefreshVisibility(); }
        catch (Exception exception) { Status.Text = "Visibility refresh unavailable: " + exception.Message; }
    }

    /// <summary>Updates the selection controls during bounded discovery or graceful close.</summary>
    /// <param name="busy">Whether a presentation operation is pending.</param>
    private void SetModeBusy(bool busy)
    {
        ModeBox.IsEnabled = !busy;
        SaveModeButton.IsEnabled = !busy;
        OtherWindowsButton.IsEnabled = !busy && File.Exists(path);
        AllWindowsButton.IsEnabled = !busy && File.Exists(path);
        TryVirtualButton.IsEnabled = !busy;
        UpdateRealignActions();
        if (busy)
            OwnedDialogButton.IsEnabled = false;
    }

    /// <summary>Starts or reattaches the selected directly launched program.</summary>
    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || releasingPermanently || discovery is not null || restarting)
            return;
        manuallyReleased = false;
        try
        {
            if (process is not null && !process.HasExited)
            {
                if (JetBrainsInstallations.IsLauncher(path) && preferredWindow == IntPtr.Zero)
                {
                    Status.Text = "Open the desired IDE project, then use Select application window to choose its window.";
                    return;
                }
                await AttachAsync();
                return;
            }
            if (!Path.IsPathFullyQualified(path) || !File.Exists(path) ||
                !Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose an existing absolute executable path.");
            bool office = RunningApplications.OfficeFrameClass(path) is not null;
            if (!FocusDialog.Confirm(Window.GetWindow(this), "Launch this application using the selected presentation mode?\n\n" + path +
                (office ? "\n\nNew document windows in the directly launched Office process will be added as separate session tabs." : "") +
                "\n\nUnsupported windows remain on the desktop. Save your work before closing the host.",
                "Launch application"))
                return;
            StopPreview();
            StopVirtual();
            host.Detach();
            process?.Dispose();
            process = null;
            preferredWindow = IntPtr.Zero;
            StopOfficeDiscovery();
            officeLaunch = office;
            var priorProcesses = office ? RunningApplications.ExistingProcessIds(path) : null;
            process = Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(path)!
            });
            if (process is null)
                throw new InvalidOperationException("The application did not return a process.");
            processStarted = process.StartTime;
            if (office && priorProcesses is not null && !priorProcesses.Contains(process.Id) &&
                RunningApplications.Matches(process, path, processStarted))
                officeLaunchDeadline = Environment.TickCount64 + 15000;
            if (JetBrainsInstallations.IsLauncher(path))
            {
                Status.Text = "IDE launch requested. Wait for the project to open, then use Select application window. Splash screens and launcher handoffs are not attached automatically.";
                return;
            }
            await AttachAsync();
        }
        catch (Exception exception)
        {
            Status.Text = "Unable to launch: " + exception.Message;
        }
    }

    /// <summary>Accepts an explicitly supplied hyperlink from a native application without intercepting system browser requests.</summary>
    private void OpenWebLink_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || releasingPermanently || restarting || discovery is not null || Window.GetWindow(this) is not MainWindow workspace)
            return;
        var dialog = new Window { Owner = workspace, Title = "Open web link", Width = 560, Height = 300, MinWidth = 320 };
        var panel = WorkspaceDialog.Heading("Open web link", "Web", "Copy the hyperlink from your application, then paste it here. The link opens in a temporary workspace browser tab.");
        var input = new TextBox { Margin = new Thickness(0, 12, 0, 8) };
        System.Windows.Automation.AutomationProperties.SetName(input, "HTTP or HTTPS hyperlink");
        panel.Children.Add(input);
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(message);
        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var open = new Button { Content = "Open in workspace", IsDefault = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
        WorkspaceIcons.SetGlyph(open, "Web");
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
        WorkspaceIcons.SetGlyph(cancel, "Close");
        actions.Children.Add(open);
        actions.Children.Add(cancel);
        panel.Children.Add(actions);
        Uri? address = null;
        open.Click += (_, _) =>
        {
            if (!FocusTasks.TryWebUri(input.Text.Trim(), out address) || address is null)
            {
                message.Text = "Enter a valid HTTP or HTTPS website address.";
                return;
            }
            dialog.DialogResult = true;
        };
        dialog.Content = new ScrollViewer { Content = WorkspaceDialog.Surface(panel), Margin = new Thickness(WorkspaceDialog.Outer), VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        dialog.Loaded += (_, _) => input.Focus();
        if (WorkspaceDialog.Show(dialog, workspace) != true || address is null)
            return;
        try { workspace.OpenApplicationLink(this, address); }
        catch (Exception exception) { Status.Text = "Could not open web link: " + exception.Message; }
    }

    /// <summary>Allows explicit selection of a running instance of the exact configured executable.</summary>
    private async void Attach_Click(object sender, RoutedEventArgs e) => await SelectWindowAsync(false);

    /// <summary>Opens a distinct document or application instance without replacing this tab.</summary>
    private async void OtherWindows_Click(object sender, RoutedEventArgs e) => await SelectWindowAsync(true);

    /// <summary>Offers explicit bulk registration of matching windows, including windows that appeared after startup.</summary>
    private void AllWindows_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || releasingPermanently || restarting || discovery is not null ||
            Window.GetWindow(this) is not MainWindow workspace)
            return;
        try
        {
            var candidates = RunningApplications.Find(path).Where(entry => !workspace.HasTrackedApplication(entry)).ToList();
            if (candidates.Count == 0)
            {
                Status.Text = "No additional independent document windows were found.";
                return;
            }
            var dialog = new Window { Owner = workspace, Title = "Add open windows", Width = 620, Height = 440, MinWidth = 320 };
            var root = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
            root.Children.Add(WorkspaceDialog.Band(WorkspaceDialog.Heading("Add open windows", "App",
                "Choose the documents to add as inactive session tabs. No windows are launched, moved or embedded until selected."), Dock.Top));
            var choices = new ListBox { ItemsSource = candidates, SelectionMode = SelectionMode.Extended };
            WorkspaceDialog.WrapList(choices, "Label");
            System.Windows.Automation.AutomationProperties.SetName(choices, "Document windows to add");
            choices.SelectAll();
            var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            var add = new Button { Content = "Add selected", IsDefault = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 0, 8, 0) };
            WorkspaceIcons.SetGlyph(add, "Add");
            var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding };
            WorkspaceIcons.SetGlyph(cancel, "Close");
            actions.Children.Add(add);
            actions.Children.Add(cancel);
            add.IsEnabled = choices.SelectedItems.Count > 0;
            choices.SelectionChanged += (_, _) => add.IsEnabled = choices.SelectedItems.Count > 0;
            add.Click += (_, _) => dialog.DialogResult = true;
            root.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
            root.Children.Add(WorkspaceDialog.Surface(choices, 4));
            dialog.Content = root;
            if (WorkspaceDialog.Show(dialog, workspace) != true)
                return;
            int added = 0, skipped = 0;
            string? lastError = null;
            foreach (var entry in choices.SelectedItems.Cast<RunningApplications.Entry>().ToArray())
            {
                if (workspace.HasTrackedApplication(entry))
                    continue;
                try
                {
                    workspace.OpenAdditionalApplication(this, path, resourceTitle, entry, activate: false);
                    added++;
                }
                catch (Exception exception)
                {
                    skipped++;
                    lastError = exception.Message;
                }
            }
            Status.Text = $"{added} window(s) added as separate tabs." +
                (skipped == 0 ? "" : $" {skipped} left on the desktop: {lastError}");
        }
        catch (Exception exception) { Status.Text = "Could not add open windows: " + exception.Message; }
    }

    /// <summary>Shows the existing exact-executable picker for replacement or a separate session tab.</summary>
    /// <param name="additional">Whether to open a new tab rather than replace this tab.</param>
    private async Task SelectWindowAsync(bool additional)
    {
        if (disposed || releasingPermanently || discovery is not null || restarting)
            return;
        try
        {
            var candidates = RunningApplications.Find(path);
            if (additional)
                candidates.RemoveAll(entry => TracksWindow(entry));
            if (candidates.Count == 0)
            {
                Status.Text = host.IsAttached ? "No other accessible matching window was found. The current window remains embedded." :
                    "No visible independent window of this executable was found. Restore it from the desktop or tray, or quit and reopen it normally.";
                return;
            }
            var list = new ListBox { ItemsSource = candidates, SelectedIndex = 0 };
            WorkspaceDialog.WrapList(list, "Label");
            var dialog = new Window { Owner = Window.GetWindow(this), Title = "Select running application", Width = 560, Height = 360, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            var layout = new DockPanel { Margin = new Thickness(WorkspaceDialog.Outer) };
            var accept = new Button { Content = additional ? "Open in new tab" : "Use selected window", Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 8, 8, 0), IsDefault = true };
            WorkspaceIcons.SetGlyph(accept, "Check");
            var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            actions.Children.Add(accept);
            var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = WorkspaceDialog.ButtonPadding, Margin = new Thickness(0, 8, 0, 0) };
            WorkspaceIcons.SetGlyph(cancel, "Close");
            actions.Children.Add(cancel);
            layout.Children.Add(WorkspaceDialog.Band(actions, Dock.Bottom));
            layout.Children.Add(WorkspaceDialog.Surface(list, 4));
            accept.Click += (_, _) =>
            {
                if (list.SelectedItem is RunningApplications.Entry)
                    dialog.DialogResult = true;
            };
            var hint = new TextBlock { Text = additional ? "Choose another document or instance of this exact executable. Your original tab remains available; only its presentation is released when switching." : "Choose another window of this exact executable. The current window is released only after confirmation.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8) };
            var header = WorkspaceDialog.Heading("Select running application", "App");
            header.Children.Add(hint);
            layout.Children.Insert(0, WorkspaceDialog.Band(header, Dock.Top));
            dialog.Content = layout;
            if (WorkspaceDialog.Show(dialog, Window.GetWindow(this)) != true || list.SelectedItem is not RunningApplications.Entry chosen)
                return;
            if (Window.GetWindow(this) is MainWindow workspace)
            {
                if (workspace.ShowTrackedApplication(chosen, this))
                    return;
                if (additional)
                {
                    workspace.OpenAdditionalApplication(this, path, resourceTitle, chosen);
                    return;
                }
            }
            if (additional)
                throw new InvalidOperationException("The workspace is no longer available.");
            Process selected = Process.GetProcessById(chosen.Id);
            if (!RunningApplications.Matches(selected, path, chosen.StartTime) || !RunningApplications.IsDocumentCandidate(chosen, path))
            {
                selected.Dispose();
                throw new InvalidOperationException("The selected process changed or is no longer accessible.");
            }
            try { host.Detach(); StopPreview(); StopVirtual(); }
            catch { selected.Dispose(); throw; }
            process?.Dispose();
            StopOfficeDiscovery();
            officeLaunch = false;
            process = selected;
            processStarted = chosen.StartTime;
            preferredWindow = chosen.Handle;
            manuallyReleased = false;
            await AttachAsync();
        }
        catch (Exception exception)
        {
            Status.Text = "Unable to embed running application: " + exception.Message;
        }
    }

    /// <summary>Checks whether a session tab already represents this exact document and process creation identity.</summary>
    internal bool TracksWindow(RunningApplications.Entry entry) =>
        !disposed && process is not null && preferredWindow == entry.Handle && processStarted == entry.StartTime &&
        RunningApplications.Matches(process, path, processStarted) && process.Id == entry.Id;

    /// <summary>Initializes a new session-local tab before it becomes visible; no launch or attachment occurs here.</summary>
    internal void InitializeAdditionalWindow(RunningApplications.Entry entry, string originalTitle)
    {
        if (process is not null || disposed || releasingPermanently)
            throw new InvalidOperationException("This tab already owns a selection.");
        var candidate = Process.GetProcessById(entry.Id);
        if (!RunningApplications.Matches(candidate, path, entry.StartTime) || !RunningApplications.IsDocumentCandidate(entry, path))
        {
            candidate.Dispose();
            throw new InvalidOperationException("The selected document is no longer available.");
        }
        process = candidate;
        resourceTitle = originalTitle;
        processStarted = entry.StartTime;
        preferredWindow = entry.Handle;
        IsAdditionalWindow = true;
    }

    /// <summary>Marks a retained additional document as awaiting explicit selection; no native identity is assumed across sessions.</summary>
    internal void InitializeRetainedDocument(string originalTitle)
    {
        resourceTitle = originalTitle;
        IsAdditionalWindow = true;
        Status.Text = "Retained document tab. Select the matching application window to reconnect; no application was launched.";
        ShowPlaceholder(Status.Text);
    }

    /// <summary>Updates document labels after a rename or Save As without changing the selected window identity.</summary>
    private void RefreshDocumentCaption()
    {
        if (process is null || preferredWindow == IntPtr.Zero || !RunningApplications.Matches(process, path, processStarted))
            return;
        if (RunningApplications.OfficeFrameClass(path) is null && !IsAdditionalWindow)
            return;
        string? caption = RunningApplications.DocumentCaption(preferredWindow, process.Id);
        if (string.IsNullOrWhiteSpace(caption))
            return;
        string name = resourceTitle + " · " + caption;
        if (Title.Text != name)
            Title.Text = name;
        if (Window.GetWindow(this) is MainWindow workspace)
            workspace.UpdateApplicationCaption(this, name, IsAdditionalWindow);
    }

    /// <summary>Checks whether the selected document has a visible, independently usable native dialog.</summary>
    private IntPtr FindOwnedDialog()
    {
        if (process is null || preferredWindow == IntPtr.Zero || !RunningApplications.Matches(process, path, processStarted))
            return IntPtr.Zero;
        return RunningApplications.OwnedPopup(preferredWindow, process.Id);
    }

    /// <summary>Requests ordinary activation of a related dialog only when the user chooses to show it.</summary>
    private void OwnedDialog_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || releasingPermanently || restarting || discovery is not null)
            return;
        IntPtr popup = FindOwnedDialog();
        if (popup == IntPtr.Zero || process is null)
        {
            OwnedDialogButton.IsEnabled = false;
            Status.Text = "No accessible owned dialog was found. Use the application's ordinary desktop controls if needed.";
            return;
        }
        if (!RunningApplications.ActivateOwnedPopup(popup, preferredWindow, process.Id))
            Status.Text = "Windows did not bring the dialog forward. Use normal desktop switching or Release to desktop.";
    }

    /// <summary>Stops startup discovery without modifying foreign windows.</summary>
    private void StopOfficeDiscovery()
    {
        officeLaunchDeadline = 0;
        officeLaunchSeen.Clear();
    }

    /// <summary>Waits for the initial Office document set to settle, within the bounded startup deadline.</summary>
    /// <param name="launched">Directly launched process.</param>
    /// <param name="cancellation">Cancellation tied to the selected view.</param>
    /// <returns>Verified document candidates, or an empty list.</returns>
    private async Task<List<RunningApplications.Entry>> CollectOfficeDocumentsAsync(Process launched, CancellationToken cancellation)
    {
        var previous = new HashSet<IntPtr>();
        long changed = Environment.TickCount64;
        var documents = new List<RunningApplications.Entry>();
        while (officeLaunchDeadline != 0 && selected && !disposed && !releasingPermanently)
        {
            cancellation.ThrowIfCancellationRequested();
            if (!RunningApplications.Matches(launched, path, processStarted))
                return new List<RunningApplications.Entry>();
            documents = RunningApplications.LaunchedOfficeDocuments(launched, path, processStarted);
            var handles = documents.Select(document => document.Handle).ToHashSet();
            long now = Environment.TickCount64;
            if (!previous.SetEquals(handles))
            {
                previous = handles;
                changed = now;
            }
            if ((documents.Count > 0 && now - changed >= 2000) || now >= officeLaunchDeadline)
                break;
            await Task.Delay(150, cancellation);
        }
        cancellation.ThrowIfCancellationRequested();
        return documents;
    }

    /// <summary>Registers verified startup documents as inactive tabs without moving or activating them.</summary>
    /// <param name="documents">Verified editor windows belonging to the direct launch.</param>
    private void RegisterOfficeDocuments(IEnumerable<RunningApplications.Entry> documents)
    {
        if (disposed || releasingPermanently || !selected || Window.GetWindow(this) is not MainWindow workspace)
            return;
        foreach (var document in documents)
        {
            if (document.Handle == preferredWindow || !officeLaunchSeen.Add(document.Handle))
                continue;
            try
            {
                workspace.OpenAdditionalApplication(this, path, resourceTitle, document, activate: false);
            }
            catch (Exception exception)
            {
                Status.Text = "Additional Office document remains on the desktop: " + exception.Message;
            }
        }
    }

    /// <summary>Waits for a selected process window without blocking the dispatcher.</summary>
    private async Task AttachAsync()
    {
        if (disposed || releasingPermanently || !selected || manuallyReleased || !IsLoaded || discovery is not null || process is null || host.IsAttached || preview is not null || virtualView is not null || restarting)
            return;
        if (JetBrainsInstallations.IsLauncher(path) && preferredWindow == IntPtr.Zero)
        {
            Status.Text = "Select the exact IDE project window using Select application window.";
            return;
        }
        using var source = new CancellationTokenSource();
        discovery = source;
        SetModeBusy(true);
        if (mode == ApplicationPresentationMode.NativeEmbedding)
        {
            HostSlot.Visibility = Visibility.Visible;
            PresentationPlaceholderPanel.Visibility = Visibility.Collapsed;
        }
        LaunchButton.IsEnabled = false;
        AttachButton.IsEnabled = false;
        RefreshButton.IsEnabled = false;
        RestartButton.IsEnabled = false;
        Status.Text = "Looking for a compatible main window…";
        try
        {
            Process launched = process;
            if (launched.HasExited)
            {
                host.Detach();
                Status.Text = "The application has closed. Launch it again to embed a new instance.";
                return;
            }
            if (officeLaunch && preferredWindow == IntPtr.Zero)
            {
                Status.Text = "Discovering Office startup documents…";
                var documents = await CollectOfficeDocumentsAsync(launched, source.Token);
                if (documents.Count == 0)
                {
                    StopOfficeDiscovery();
                    Status.Text = "No verified startup document frame was found. If Office reused another process, select its document manually.";
                    return;
                }
                var primary = RunningApplications.PrimaryOfficeDocument(documents);
                preferredWindow = primary.Handle;
                officeLaunchSeen.Add(primary.Handle);
                Title.Text = resourceTitle + " · " + primary.Label;
                RegisterOfficeDocuments(documents);
            }
            for (int attempt = 0; attempt < 100; attempt++)
            {
                source.Token.ThrowIfCancellationRequested();
                if (!selected || !IsLoaded)
                    return;
                if (launched.HasExited)
                    break;
                if (!RunningApplications.Matches(launched, path, processStarted))
                    break;
                IntPtr handle = preferredWindow;
                if (handle != IntPtr.Zero && !RunningApplications.IsCandidate(handle, launched.Id))
                {
                    Status.Text = "The selected window is no longer a visible independent top-level window. Restore it or quit and reopen the application normally, then select its new window. Copy window diagnostics for details.";
                    return;
                }
                if (handle == IntPtr.Zero)
                {
                    var windows = RunningApplications.Windows(launched.Id);
                    if (windows.Count > 1)
                    {
                        Status.Text = "Multiple windows found. Choose the exact document or window using Select application window.";
                        return;
                    }
                    handle = windows.Count == 1 ? windows[0].Handle : IntPtr.Zero;
                }
                if (handle != IntPtr.Zero && (mode != ApplicationPresentationMode.NativeEmbedding || host.IsReady))
                {
                    // Revalidate the exact frame at the point of presentation, not just when selected.
                    var entry = new RunningApplications.Entry(launched.Id, processStarted, resourceTitle, handle);
                    if (!RunningApplications.IsDocumentCandidate(entry, path))
                    {
                        Status.Text = "The selected window is not an enabled independent document. Finish any native dialog or select a compatible window, then retry.";
                        return;
                    }
                    if (Window.GetWindow(this) is MainWindow owner && owner.HasTrackedApplication(entry, this))
                    {
                        Status.Text = "This document already belongs to another workspace tab. Select that tab instead.";
                        return;
                    }
                    preferredWindow = handle;
                    switch (mode)
                    {
                        case ApplicationPresentationMode.NativeEmbedding:
                            host.Attach(handle, launched.Id);
                            DetachButton.IsEnabled = true;
                            Status.Text = "Application embedded. Switching tabs or releasing it restores its desktop window.";
                            break;
                        case ApplicationPresentationMode.GraphicsCapture:
                            HostSlot.Visibility = Visibility.Collapsed;
                            PresentationPlaceholder.Text = "Waiting for the first captured frame…";
                            PresentationPlaceholderPanel.Visibility = Visibility.Visible;
                            preview = new GraphicsPreview(handle, launched.Id, Dispatcher, (sender, bitmap, message) =>
                            {
                                if (!ReferenceEquals(preview, sender) || disposed || !selected)
                                    return;
                                PreviewImage.Source = bitmap;
                                PreviewImage.Visibility = bitmap is null ? Visibility.Collapsed : Visibility.Visible;
                                PresentationPlaceholderPanel.Visibility = bitmap is null ? Visibility.Visible : Visibility.Collapsed;
                                PresentationPlaceholder.Text = message;
                                Status.Text = message;
                                if (sender.IsStopped)
                                {
                                    StopPreview();
                                    manuallyReleased = true;
                                    DetachButton.IsEnabled = false;
                                }
                            });
                            DetachButton.IsEnabled = true;
                            Status.Text = "Graphics capture starting. Preview only; interact with the real window through Windows.";
                            break;
                        case ApplicationPresentationMode.VirtualEmbedding:
                            virtualDiagnostics.Clear();
                            TraceVirtual("Explicit virtual alignment requested.");
                            ShowPlaceholder("Aligning independent application…");
                            Status.Text = "Aligning independent application…";
                            // Reclaim the configuration area before measuring the aperture. The expander remains accessible.
                            ApplicationControls.IsExpanded = false;
                            // Reserve the release button before measuring, preventing a later geometry change.
                            QuickReleaseButton.Visibility = Visibility.Visible;
                            RefreshVisibilityButton.Visibility = Visibility.Visible;
                            RefreshVisibilityButton.IsEnabled = false;
                            UpdateRealignActions();
                            // Fluent expander transitions can retain their old height after UpdateLayout.
                            // Wait for the same settled aperture for both normal and maximized targets.
                            await WaitForVirtualLayoutAsync(source.Token);
                            source.Token.ThrowIfCancellationRequested();
                            if (!selected || !IsLoaded || releasingPermanently)
                                return;
                            if (Window.GetWindow(this) is not { } workspace ||
                                !RunningApplications.Matches(launched, path, processStarted))
                                throw new InvalidOperationException("The workspace or selected process is no longer available.");
                            PresentationPlaceholderPanel.Visibility = Visibility.Hidden;
                            DateTime alignmentProcessStarted = processStarted;
                            virtualView = new VirtualWindowPresentation(workspace, PresentationArea, handle, launched.Id,
                                () => RunningApplications.Matches(launched, path, alignmentProcessStarted), TraceVirtual, message =>
                                {
                                    // A spontaneous stop closes the region before showing any placeholder.
                                    try
                                    {
                                        StopVirtual();
                                        manuallyReleased = true;
                                        DetachButton.IsEnabled = false;
                                        ShowPlaceholder(message);
                                    }
                                    catch (Exception exception)
                                    {
                                        message += " Release retry needed: " + exception.Message;
                                        DetachButton.IsEnabled = true;
                                    }
                                    Status.Text = message;
                                }, message => Status.Text = message);
                            var startingView = virtualView;
                            try
                            {
                                await startingView.StartAsync(source.Token);
                                source.Token.ThrowIfCancellationRequested();
                                if (!ReferenceEquals(virtualView, startingView))
                                    return;
                            }
                            catch (Exception exception)
                            {
                                TraceVirtual("Initial alignment failed: " + exception.Message);
                                if (ReferenceEquals(virtualView, startingView))
                                    StopVirtual();
                                throw;
                            }
                            DetachButton.IsEnabled = true;
                            RefreshVisibilityButton.IsEnabled = true;
                            Status.Text = "Virtual embedding active. Click either surface to interact; expand controls for settings.";
                            break;
                        case ApplicationPresentationMode.DesktopCompatibility:
                            ShowPlaceholder("Application available on the desktop. Use the Windows taskbar or its ordinary window controls.");
                            Status.Text = "Desktop compatibility active. The application window has not been modified.";
                            break;
                    }
                    return;
                }
                await Task.Delay(150, source.Token);
            }
            Status.Text = "No compatible main window was found in the launched process. The application may use another process or a single-instance launcher.";
        }
        catch (OperationCanceledException)
        {
            if (!disposed)
                Status.Text = "Embedding cancelled; the application was not closed.";
        }
        catch (Exception exception)
        {
            if (mode == ApplicationPresentationMode.VirtualEmbedding)
            {
                TraceVirtual("Presentation unavailable: " + exception.Message);
                // Keep the reclaimed space for the next explicit Realign. Settings remain expandable.
                if (virtualView is null)
                    QuickReleaseButton.Visibility = Visibility.Collapsed;
            }
            Status.Text = "Presentation unavailable: " + exception.Message + " Use desktop compatibility or select another verified window.";
        }
        finally
        {
            discovery = null;
            if (!disposed)
            {
                if (selected && mode == ApplicationPresentationMode.VirtualEmbedding && virtualView is null && !releasingPermanently)
                    ShowPlaceholder(Status.Text);
                LaunchButton.IsEnabled = File.Exists(path);
                AttachButton.IsEnabled = LaunchButton.IsEnabled;
                DetachButton.IsEnabled = host.IsAttached || preview is not null || virtualView is not null;
                UpdateNativeInputNotice();
                RefreshVisibilityButton.Visibility = virtualView is null ? Visibility.Collapsed : Visibility.Visible;
                RefreshVisibilityButton.IsEnabled = virtualView is not null;
                SetModeBusy(false);
                UpdateRealignActions();
                if (!host.IsAttached && preview is null && virtualView is null && mode != ApplicationPresentationMode.DesktopCompatibility)
                    ShowPlaceholder(Status.Text);
                RefreshButton.IsEnabled = true;
                RestartButton.IsEnabled = true;
                if (mode == ApplicationPresentationMode.NativeEmbedding && source.IsCancellationRequested && selected && !manuallyReleased && IsLoaded && process is not null && !host.IsAttached)
                    _ = Dispatcher.BeginInvoke(new Action(() => _ = AttachAsync()), DispatcherPriority.Loaded);
            }
        }
    }

    /// <summary>Releases the native application before switching away from this tab.</summary>
    /// <returns>True when the native window has been released or no window was attached.</returns>
    /// <param name="keepBehind">Whether to place the restored window behind the active workspace once.</param>
    internal bool Deactivate(bool keepBehind = true)
    {
        selected = false;
        StopOfficeDiscovery();
        OwnedDialogButton.IsEnabled = false;
        healthTimer.Stop();
        discovery?.Cancel();
        restartCancellation?.Cancel();
        StopPreview();
        try
        {
            IntPtr behind = keepBehind && !releasingPermanently && Window.GetWindow(this) is { } workspace
                ? new WindowInteropHelper(workspace).Handle : IntPtr.Zero;
            StopVirtual(behind);
            host.Detach(behind);
            UpdateNativeInputNotice();
            ShowPlaceholder(mode == ApplicationPresentationMode.GraphicsCapture ? "Preview stopped. The original window remains on the desktop." : "Application remains on the desktop.");
            DetachButton.IsEnabled = false;
            AttachButton.IsEnabled = !disposed && File.Exists(path);
            if (!disposed && process is not null)
                Status.Text = mode == ApplicationPresentationMode.NativeEmbedding ? "Released to the desktop. Select this tab again to re-embed the same process." : "Presentation stopped. The original application remains independent.";
            return true;
        }
        catch (Exception exception)
        {
            Status.Text = "Window restoration needs attention: " + exception.Message;
            if (!disposed && !releasingPermanently && IsLoaded)
            {
                selected = true;
                healthTimer.Start();
            }
            return false;
        }
    }

    /// <summary>Explicitly restores the application to its original desktop window.</summary>
    private void Detach_Click(object sender, RoutedEventArgs e)
    {
        if (!Deactivate(keepBehind: false))
            return;
        // The tab is still selected; an explicit Launch action may embed it again.
        manuallyReleased = true;
        selected = true;
        healthTimer.Start();
        if (mode == ApplicationPresentationMode.VirtualEmbedding && HasLiveSelection())
        {
            ShowPlaceholder("Virtual embedding stopped. Choose Realign window to resume.");
            Status.Text = PresentationPlaceholder.Text;
        }
        UpdateRealignActions();
    }

    /// <summary>Copies local window diagnostics without activating or changing the selected application.</summary>
    private void CopyDiagnostics_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            int id = process is not null && RunningApplications.Matches(process, path, processStarted) ? process.Id : 0;
            IntPtr workspace = Window.GetWindow(this) is { } owner ? new WindowInteropHelper(owner).Handle : IntPtr.Zero;
            string report = "Presentation: " + mode + Environment.NewLine +
                "Status: " + Status.Text + Environment.NewLine +
                host.DescribeLifecycle(preferredWindow, id, workspace) + Environment.NewLine +
                "Workspace state: " + (Window.GetWindow(this)?.WindowState.ToString() ?? "Unavailable") + Environment.NewLine +
                "Workspace native: " + NativeWindowDiagnostics.Snapshot(workspace, Environment.ProcessId, workspace) + Environment.NewLine +
                "Selected input topology: " + NativeWindowDiagnostics.InputTopology(preferredWindow, id);
            if (mode == ApplicationPresentationMode.VirtualEmbedding)
                report += Environment.NewLine + "Virtual alignment trace:" + Environment.NewLine +
                    (virtualDiagnostics.Count == 0 ? "No virtual alignment recorded." : string.Join(Environment.NewLine, virtualDiagnostics));
            Clipboard.SetText(report);
            // Keep the original error visible so copying diagnostics does not obscure the failure.
        }
        catch (Exception exception)
        {
            Status.Text = "Could not copy diagnostics: " + exception.Message;
        }
    }

    /// <summary>Clears a stale native handle without ending the task or acquiring another process.</summary>
    private void CheckHost()
    {
        if (disposed || !selected || restarting || discovery is not null)
            return;
        if (officeLaunchDeadline != 0)
        {
            if (Environment.TickCount64 >= officeLaunchDeadline || process is null || !RunningApplications.Matches(process, path, processStarted))
                StopOfficeDiscovery();
            else if (preferredWindow != IntPtr.Zero)
                RegisterOfficeDocuments(RunningApplications.LaunchedOfficeDocuments(process, path, processStarted));
        }
        OwnedDialogButton.IsEnabled = FindOwnedDialog() != IntPtr.Zero;
        UpdateNativeInputNotice();
        UpdateRealignActions();
        RefreshDocumentCaption();
        if (virtualView is not null && (process is null || !RunningApplications.Matches(process, path, processStarted)))
        {
            try
            {
                StopVirtual();
                manuallyReleased = true;
                DetachButton.IsEnabled = false;
                ShowPlaceholder("The selected process is no longer available.");
            }
            catch (Exception exception) { Status.Text = "Release retry needed: " + exception.Message; }
        }
        if (preview is not null && (process is null || !RunningApplications.Matches(process, path, processStarted)))
        {
            StopPreview();
            ShowPlaceholder("The selected process is no longer available.");
            DetachButton.IsEnabled = false;
            manuallyReleased = true;
        }
        if (!host.IsAttached || host.HasLiveChild)
            return;
        try
        {
            host.Detach();
            UpdateNativeInputNotice();
            DetachButton.IsEnabled = false;
            AttachButton.IsEnabled = File.Exists(path);
            Status.Text = "The embedded window changed or closed. Refresh presentation, select another window or relaunch.";
            ShowPlaceholder(Status.Text);
        }
        catch (Exception exception) { Status.Text = "Window restoration needs attention: " + exception.Message; }
    }

    /// <summary>Releases and reattaches the same selected window without closing the application or task.</summary>
    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || restarting || discovery is not null)
            return;
        if (!Deactivate())
        {
            selected = true;
            healthTimer.Start();
            return;
        }
        selected = true;
        manuallyReleased = false;
        healthTimer.Start();
        if (process is null || process.HasExited)
        {
            preferredWindow = IntPtr.Zero;
            Status.Text = "No live selected process. Launch or select a running application.";
            ShowPlaceholder(Status.Text);
            return;
        }
        if (mode == ApplicationPresentationMode.VirtualEmbedding && !HasLiveSelection())
        {
            Status.Text = "The selected document is no longer available. Select an application window again.";
            ShowPlaceholder(Status.Text);
            return;
        }
        await AttachAsync();
    }

    /// <summary>Requests ordinary application closure so document save dialogs remain available; never kills a process.</summary>
    private async void Restart_Click(object sender, RoutedEventArgs e)
    {
        if (disposed || restarting || discovery is not null)
            return;
        if (process is null || process.HasExited)
        {
            Launch_Click(sender, e);
            return;
        }
        if (!FocusDialog.Confirm(Window.GetWindow(this), "Release the selected window and request normal closure? Save any unsaved work in the application's own dialogs. Relaunch occurs only if the process exits; other documents are not closed automatically.", "Close and relaunch"))
            return;
        if (!Deactivate(keepBehind: false))
        {
            selected = true;
            healthTimer.Start();
            return;
        }
        selected = true;
        manuallyReleased = true;
        restarting = true;
        SetModeBusy(true);
        CancelRestartButton.Visibility = Visibility.Visible;
        ShowPlaceholder("Waiting for the application to close normally. You can cancel this wait or use its own window and tray controls.");
        RestartButton.IsEnabled = false;
        LaunchButton.IsEnabled = false;
        AttachButton.IsEnabled = false;
        RefreshButton.IsEnabled = false;
        try
        {
            Process target = process;
            if (!RunningApplications.Matches(target, path, processStarted) || !RunningApplications.RequestClose(preferredWindow, target.Id))
            {
                Status.Text = "Normal close was not accepted. Close the application yourself or select a window.";
                return;
            }
            Status.Text = "Waiting for normal application closure. Use the application’s own save dialogs if needed.";
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            restartCancellation = timeout;
            IntPtr closingWindow = preferredWindow;
            while (RunningApplications.Matches(target, path, processStarted) && RunningApplications.WindowExists(closingWindow, target.Id))
                await Task.Delay(150, timeout.Token);
            // Let the last document finish ordinary process shutdown, but do not wait for sibling documents.
            if (!target.HasExited)
                await Task.Delay(500, timeout.Token);
            timeout.Token.ThrowIfCancellationRequested();
            if (!target.HasExited)
            {
                StopOfficeDiscovery();
                officeLaunch = false;
                Status.Text = "Selected window closed or became unavailable. The application process remains open; select another document or use its desktop controls. No additional instance was launched.";
                ShowPlaceholder(Status.Text);
                return;
            }
            if (!disposed && !releasingPermanently && selected)
            {
                restarting = false;
                Launch_Click(sender, e);
            }
        }
        catch (OperationCanceledException) { if (!disposed) Status.Text = "The application remains open. No force quit was performed."; }
        catch (Exception exception) { if (!disposed) Status.Text = "Restart unavailable: " + exception.Message; }
        finally
        {
            restartCancellation = null;
            restarting = false;
            if (!disposed)
            {
                CancelRestartButton.Visibility = Visibility.Collapsed;
                SetModeBusy(discovery is not null);
                RestartButton.IsEnabled = discovery is null;
                LaunchButton.IsEnabled = discovery is null && File.Exists(path);
                AttachButton.IsEnabled = LaunchButton.IsEnabled;
                RefreshButton.IsEnabled = discovery is null;
                if (selected) healthTimer.Start();
            }
        }
    }

    /// <summary>Cancels only the graceful close wait; never terminates the application.</summary>
    private void CancelRestart_Click(object sender, RoutedEventArgs e) => restartCancellation?.Cancel();

    /// <summary>Cancels pending attachment and restores the external window before host disposal.</summary>
    /// <returns>True when restoration succeeded or no foreign window remains tracked.</returns>
    internal bool PrepareForRelease()
    {
        releasingPermanently = true;
        manuallyReleased = true;
        return Deactivate();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (disposed)
            return;
        PrepareForRelease();
        disposed = true;
        HostSlot.Content = null;
        host.Dispose();
        process?.Dispose();
    }
}
