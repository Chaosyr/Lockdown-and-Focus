using System.Speech.Synthesis;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    private SpeechSynthesizer? reminderSpeech;
    private bool spokenReminders;
    private int reminderVolume = 50;
    private string? reminderVoice;

    /// <summary>Uses the installed Windows SAPI voice; no cloud service or notebook text is sent.</summary>
    private SpeechSynthesizer GetReminderSpeech()
    {
        if (reminderSpeech is null)
        {
            reminderSpeech = new SpeechSynthesizer();
            reminderSpeech.SetOutputToDefaultAudioDevice();
        }
        reminderSpeech.Volume = reminderVolume;
        if (reminderVoice is not null) reminderSpeech.SelectVoice(reminderVoice);
        return reminderSpeech;
    }

    /// <summary>Announces newly due reminders only when explicitly enabled for this session.</summary>
    private void SpeakFocusReminders(FocusReminderKind newlyDue)
    {
        if (!spokenReminders || closing || activeTask is null || newlyDue == FocusReminderKind.None) return;
        var messages = new List<string>();
        if (newlyDue.HasFlag(FocusReminderKind.CheckIn)) messages.Add("It's time to check in.");
        if (newlyDue.HasFlag(FocusReminderKind.BreakSuggested)) messages.Add("Consider taking a break.");
        if (newlyDue.HasFlag(FocusReminderKind.BreakElapsed)) messages.Add("Your suggested break has elapsed.");
        if (newlyDue.HasFlag(FocusReminderKind.SprintElapsed)) messages.Add("Your focus sprint is complete.");
        try
        {
            var voice = GetReminderSpeech();
            voice.SpeakAsyncCancelAll();
            voice.SpeakAsync(string.Join(" ", messages));
        }
        catch (Exception exception)
        {
            spokenReminders = false;
            Status.Text = "Spoken reminders unavailable: " + exception.Message;
        }
    }

    /// <summary>Releases speech immediately at session teardown; speech never gates exit.</summary>
    private void StopReminderSpeech()
    {
        spokenReminders = false;
        try { reminderSpeech?.SpeakAsyncCancelAll(); reminderSpeech?.Dispose(); }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
        reminderSpeech = null;
    }

    /// <summary>Provides a local voice preview and explicit session-scoped opt-in.</summary>
    private void ShowReminderSpeech()
    {
        if (closing || activeTask is null) return;
        var dialog = WriterDialog("Spoken focus reminders", "Optional local Windows text-to-speech for timed reminders. Off by default each session. No manuscript text or online service is used.", out var panel);
        try
        {
            var synth = GetReminderSpeech();
            var voices = synth.GetInstalledVoices().Where(voice => voice.Enabled).Select(voice => voice.VoiceInfo.Name).ToArray();
            var choice = new ComboBox { ItemsSource = voices, SelectedItem = synth.Voice.Name, Margin = new Thickness(0, 4, 0, 8) };
            var volume = new Slider { Minimum = 0, Maximum = 100, Value = reminderVolume, TickFrequency = 10 };
            var enable = new CheckBox { Content = "Speak new reminders during this session", IsChecked = spokenReminders, Margin = new Thickness(0, 8, 0, 8) };
            panel.Children.Add(new TextBlock { Text = "Installed voice" }); panel.Children.Add(choice);
            panel.Children.Add(new TextBlock { Text = "Voice volume" }); panel.Children.Add(volume);
            panel.Children.Add(enable);
            WriterAction(panel, "Preview voice", () =>
            {
                try
                {
                    synth.SpeakAsyncCancelAll();
                    if (choice.SelectedItem is string name) synth.SelectVoice(name);
                    synth.Volume = (int)volume.Value;
                    synth.SpeakAsync("It's time to check in. How is your focus session going?");
                }
                catch (Exception exception) { Status.Text = "Voice preview unavailable: " + exception.Message; }
            });
            WriterAction(panel, "Apply", () =>
            {
                reminderVoice = choice.SelectedItem as string;
                reminderVolume = (int)volume.Value;
                spokenReminders = enable.IsChecked == true;
                dialog.DialogResult = true;
            });
            panel.Children.Add(new Button { Content = "Cancel", IsCancel = true });
            WorkspaceDialog.Show(dialog, this);
            synth.SpeakAsyncCancelAll();
        }
        catch (Exception exception) { Status.Text = "Local speech unavailable: " + exception.Message; }
    }
}
