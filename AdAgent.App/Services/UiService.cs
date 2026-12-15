using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;

namespace AdAgent.App.Services;

// Native MAUI features for screens: dialogs, clipboard, share, open links.
public class UiService
{
    public async Task<bool> ConfirmAsync(string title, string message)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page ?? Application.Current?.MainPage;
        if (page == null) return true;
        return await MainThread.InvokeOnMainThreadAsync(() => page.DisplayAlert(title, message, "Yes", "Cancel"));
    }

    public Task CopyAsync(string text) =>
        MainThread.InvokeOnMainThreadAsync(() => Clipboard.Default.SetTextAsync(text));

    public Task ShareAsync(string text) =>
        MainThread.InvokeOnMainThreadAsync(() => Share.Default.RequestAsync(new ShareTextRequest
        {
            Text = text,
            Title = "Share"
        }));

    public Task OpenUrlAsync(string url) =>
        MainThread.InvokeOnMainThreadAsync(() => Launcher.Default.OpenAsync(new Uri(url)));
}
