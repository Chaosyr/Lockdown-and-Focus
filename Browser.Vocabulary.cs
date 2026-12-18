namespace Lockdown_and_Focus;

public partial class Browser
{
    /// <summary>Hands an explicit visible page selection to the vocabulary notebook capture dialog.</summary>
    private async void VocabularySelection_Click(object sender, System.Windows.RoutedEventArgs e) =>
        await CapturePageSelectionAsync((selection, title, address, current) =>
            owner.CaptureVocabularyFromWebsite(selection, title, address, current));
}
