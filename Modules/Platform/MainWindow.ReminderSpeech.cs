using Lockdown_and_Focus.Presentation;
using Lockdown_and_Focus.Session;
using System.Speech.Synthesis;
using System.Windows;
using System.Windows.Controls;

namespace Lockdown_and_Focus;

public partial class MainWindow
{
    /// <summary>Session-owned local speech synthesizer; disposed before releasing the session.</summary>
    private SpeechSynthesizer? reminderSpeech;
    /// <summary>Effective speech opt-in for the current session.</summary>
    private bool spokenReminders;
    /// <summary>Current local voice volume as a percentage.</summary>
    private int reminderVolume = 50;
    /// <summary>Explicit installed voice name; null selects the Windows default.</summary>
    private string? reminderVoice;

    /// <summary>Uses the installed Windows SAPI voice; no cloud service or notebook text is sent.</summary>
    /// <returns>The session-owned synthesizer configured for the current voice and volume.</returns>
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
    /// <param name="newlyDue">Only flags that became due since the last announcement.</param>
    private void SpeakFocusReminders(FocusReminderKind newlyDue)
    {
        if (!spokenReminders || closing || activeTask is null || newlyDue == FocusReminderKind.None) return;
        var messages = new List<string>();
        if (newlyDue.HasFlag(FocusReminderKind.CheckIn)) messages.Add("It's time to check in.");
        if (newlyDue.HasFlag(FocusReminderKind.BreakSuggested)) messages.Add("Consider taking a break.");
        if (newlyDue.HasFlag(FocusReminderKind.BreakElapsed)) messages.Add("Your suggested break has elapsed.");
        if (newlyDue.HasFlag(FocusReminderKind.SprintElapsed)) messages.Add("Your focus sprint is complete.");
        if (newlyDue.HasFlag(FocusReminderKind.Intention)) messages.Add("Remember your intention for this session.");
        try
        {
            var voice = GetReminderSpeech();
            voice.SpeakAsyncCancelAll();
            voice.SpeakAsync(string.Join(" ", messages));
        }
        catch (Exception exception)
        {
            StopReminderSpeech();
            Status.Text = "Spoken reminders unavailable: " + exception.Message;
        }
    }

    /// <summary>Releases speech immediately at session teardown; speech never gates exit.</summary>
    private void StopReminderSpeech()
    {
        spokenReminders = false;
        var speech = reminderSpeech;
        reminderSpeech = null;
        try { speech?.SpeakAsyncCancelAll(); }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
        try { speech?.Dispose(); }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine(exception.Message); }
    }

    /// <summary>Provides a local voice preview and explicit session-scoped opt-in.</summary>
    private void ShowReminderSpeech()
    {
        if (closing || activeTask is null) return;
        var dialog = WriterDialog("Spoken focus reminders", "Optional local Windows text-to-speech for timed reminders. The initial setting comes from Workspace settings → Session behavior. Changes here apply only to this session. No intention text or online service is used.", out var panel);
        try
        {
            // Keep the draft preview independent of live reminder speech.
            using var synth = new SpeechSynthesizer();
            synth.SetOutputToDefaultAudioDevice();
            var voices = synth.GetInstalledVoices().Where(voice => voice.Enabled).Select(voice => voice.VoiceInfo.Name).ToArray();
            if (voices.Length == 0) { Status.Text = "No enabled local speech voices are available."; return; }
            var choice = new ComboBox { ItemsSource = voices, SelectedItem = voices.Contains(reminderVoice ?? "") ? reminderVoice : voices.Contains(synth.Voice.Name) ? synth.Voice.Name : voices[0], Margin = new Thickness(0, 4, 0, 8) };
            var volume = new Slider { Minimum = 0, Maximum = 100, Value = reminderVolume, TickFrequency = 10 };
            var enable = new CheckBox { Content = "Speak new reminders during this session", IsChecked = spokenReminders, Margin = new Thickness(0, 8, 0, 8) };
            panel.Children.Add(new Label { Content = "Installed voice", Target = choice }); panel.Children.Add(choice);
            var volumeLabel = new TextBlock { Text = $"Voice volume: {(int)volume.Value}%" };
            volume.ValueChanged += (_, _) => volumeLabel.Text = $"Voice volume: {(int)volume.Value}%";
            System.Windows.Automation.AutomationProperties.SetName(volume, "Reminder voice volume");
            panel.Children.Add(volumeLabel); panel.Children.Add(volume);
            panel.Children.Add(enable);
            var feedback = new TextBlock { TextWrapping = TextWrapping.Wrap };
            panel.Children.Add(feedback);
            Guid captured = focusSessionId;
            WriterAction(panel, "Preview voice", () =>
            {
                try
                {
                    synth.SpeakAsyncCancelAll();
                    if (choice.SelectedItem is string name) synth.SelectVoice(name);
                    synth.Volume = (int)volume.Value;
                    synth.SpeakAsync("It's time to check in. How is your focus session going?");
                }
                catch (Exception exception) { feedback.Text = "Voice preview unavailable: " + exception.Message; }
            });
            WorkspacePicker.Action(panel, "Stop preview", "Pause", () => { try { synth.SpeakAsyncCancelAll(); feedback.Text = "Preview stopped."; } catch (Exception exception) { feedback.Text = exception.Message; } });
            var actions = WriterActions(dialog);
            WorkspacePicker.Action(actions, "Apply", "Check", () => dialog.DialogResult = true).IsDefault = true;
            WorkspacePicker.Action(actions, "Cancel", "Close", () => dialog.DialogResult = false).IsCancel = true;
            bool accepted = WorkspaceDialog.Show(dialog, this) == true;
            synth.SpeakAsyncCancelAll();
            if (accepted && !closing && activeTask is not null && captured == focusSessionId)
            {
                reminderVoice = choice.SelectedItem as string;
                reminderVolume = (int)volume.Value;
                spokenReminders = enable.IsChecked == true;
                if (!spokenReminders) reminderSpeech?.SpeakAsyncCancelAll();
            }
        }
        catch (Exception exception) { Status.Text = "Local speech unavailable: " + exception.Message; }
    }
}
