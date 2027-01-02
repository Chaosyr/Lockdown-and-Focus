using Lockdown_and_Focus.Presentation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Windows.Media.Control;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private GlobalSystemMediaTransportControlsSessionManager? mediaManager;
    private DispatcherTimer? mediaPoll;
    private bool mediaBusy, mediaCommandBusy, mediaEnumeratePending;
    private int mediaEpoch;

    /// <summary>Shows optional controls only on explicit request. Does not launch or activate any player.</summary>
    private void ToggleMediaStrip()
    {
        if (closing || activeTask is null || MediaStrip is null) return;
        if (MediaStrip.Visibility == Visibility.Visible) { HideMediaStrip(); return; }
        mediaEpoch++;
        MediaStrip.Visibility = Visibility.Visible;
        MediaTrack.Text = "Looking for Windows media sessions…";
        if (mediaPoll is null)
        {
            mediaPoll = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(3) };
            mediaPoll.Tick += async (_, _) => await RefreshMediaAsync(false);
        }
        mediaPoll.Start();
        _ = RefreshMediaAsync(true);
    }

    /// <summary>Stops metadata polling, forgets session references and leaves external playback unchanged.</summary>
    private void HideMediaStrip()
    {
        mediaEpoch++;
        mediaPoll?.Stop();
        mediaManager = null;
        mediaEnumeratePending = false;
        if (MediaStrip is null) return;
        MediaStrip.Visibility = Visibility.Collapsed;
        MediaSessions.ItemsSource = null;
        MediaTrack.Text = "";
        DisableMediaCommands();
    }

    private bool MediaVisible(int epoch) => !closing && activeTask is not null &&
        MediaStrip.Visibility == Visibility.Visible && epoch == mediaEpoch;

    private void DisableMediaCommands() => MediaPrevious.IsEnabled = MediaPlayPause.IsEnabled = MediaNext.IsEnabled = false;

    /// <summary>Reads only visible selected-session metadata; no account, history, or external network request.</summary>
    private async Task RefreshMediaAsync(bool enumerate)
    {
        if (!MediaVisible(mediaEpoch)) return;
        if (mediaBusy || mediaCommandBusy)
        {
            mediaEnumeratePending |= enumerate;
            return;
        }
        mediaBusy = true;
        int epoch = mediaEpoch;
        try
        {
            enumerate |= mediaEnumeratePending;
            mediaEnumeratePending = false;
            if (mediaManager is null)
            {
                var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                if (!MediaVisible(epoch)) return;
                mediaManager = manager;
                enumerate = true;
            }
            if (enumerate)
            {
                var previous = MediaSessions.SelectedItem as GlobalSystemMediaTransportControlsSession;
                var sessions = mediaManager.GetSessions().ToArray();
                MediaSessions.ItemsSource = sessions;
                // Require explicit selection; even a sole replacement player is not the selected session.
                MediaSessions.SelectedItem = previous is null ? null : sessions.FirstOrDefault(item => Equals(item, previous));
            }
            var selected = MediaSessions.SelectedItem as GlobalSystemMediaTransportControlsSession;
            if (selected is null)
            {
                DisableMediaCommands();
                MediaTrack.Text = MediaSessions.Items.Count == 0 ? "No compatible media sessions. Start a player and refresh." : "Choose a player.";
                MediaTrack.ToolTip = MediaTrack.Text;
                return;
            }
            if (!mediaManager.GetSessions().Any(item => Equals(item, selected)))
            {
                DisableMediaCommands();
                MediaSessions.SelectedItem = null;
                MediaTrack.Text = "Selected player disconnected. Refresh players and choose one.";
                return;
            }
            var properties = await selected.TryGetMediaPropertiesAsync();
            if (!MediaVisible(epoch) || !ReferenceEquals(MediaSessions.SelectedItem, selected)) return;
            var playback = selected.GetPlaybackInfo();
            var controls = playback?.Controls;
            if (controls is null) { DisableMediaCommands(); return; }
            string title = string.IsNullOrWhiteSpace(properties?.Title) ? "Unknown track" : properties.Title;
            string artist = properties?.Artist ?? "";
            MediaTrack.Text = title + (string.IsNullOrWhiteSpace(artist) ? "" : " · " + artist);
            MediaTrack.ToolTip = MediaTrack.Text + Environment.NewLine + selected.SourceAppUserModelId;
            bool playing = playback!.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            MediaPrevious.IsEnabled = controls.IsPreviousEnabled;
            MediaNext.IsEnabled = controls.IsNextEnabled;
            MediaPlayPause.Content = playing ? "Pause" : "Play";
            WorkspaceIcons.SetGlyph(MediaPlayPause, playing ? "Pause" : "Play");
            MediaPlayPause.IsEnabled = controls.IsPlayPauseToggleEnabled || (playing ? controls.IsPauseEnabled : controls.IsPlayEnabled);
        }
        catch (Exception exception)
        {
            if (MediaVisible(epoch))
            {
                DisableMediaCommands();
                MediaTrack.Text = "Media session unavailable. Refresh players.";
                MediaTrack.ToolTip = exception.Message;
            }
        }
        finally
        {
            mediaBusy = false;
        }
    }

    /// <summary>Requests an action on the explicitly selected session only, without global media-key injection.</summary>
    private async Task SendMediaCommandAsync(string action)
    {
        if (!MediaVisible(mediaEpoch) || mediaCommandBusy ||
            MediaSessions.SelectedItem is not GlobalSystemMediaTransportControlsSession selected) return;
        int epoch = mediaEpoch;
        mediaCommandBusy = true;
        DisableMediaCommands();
        try
        {
            if (mediaManager is null || !mediaManager.GetSessions().Any(item => Equals(item, selected)))
            {
                if (MediaVisible(epoch)) MediaTrack.Text = "Player disconnected. Refresh and select again.";
                return;
            }
            bool accepted;
            if (action == "previous") accepted = await selected.TrySkipPreviousAsync();
            else if (action == "next") accepted = await selected.TrySkipNextAsync();
            else
            {
                var info = selected.GetPlaybackInfo();
                bool playing = info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                if (info.Controls.IsPlayPauseToggleEnabled) accepted = await selected.TryTogglePlayPauseAsync();
                else if (playing) accepted = await selected.TryPauseAsync();
                else accepted = await selected.TryPlayAsync();
            }
            if (!accepted && MediaVisible(epoch)) Status.Text = "The selected media player declined the request.";
        }
        catch (Exception exception) { if (MediaVisible(epoch)) Status.Text = "Media control unavailable: " + exception.Message; }
        finally
        {
            mediaCommandBusy = false;
            if (MediaVisible(epoch)) await RefreshMediaAsync(false);
        }
    }

    private async void MediaSelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (MediaStrip is null || MediaStrip.Visibility != Visibility.Visible) return;
        DisableMediaCommands();
        if (MediaSessions.SelectedItem is not null) MediaTrack.Text = "Reading selected player…";
        await RefreshMediaAsync(false);
    }

    private async void MediaRefresh_Click(object sender, RoutedEventArgs e) => await RefreshMediaAsync(true);
    private async void MediaPrevious_Click(object sender, RoutedEventArgs e) => await SendMediaCommandAsync("previous");
    private async void MediaNext_Click(object sender, RoutedEventArgs e) => await SendMediaCommandAsync("next");
    private async void MediaPlayPause_Click(object sender, RoutedEventArgs e) => await SendMediaCommandAsync("toggle");
    private void MediaHide_Click(object sender, RoutedEventArgs e) => HideMediaStrip();
}
