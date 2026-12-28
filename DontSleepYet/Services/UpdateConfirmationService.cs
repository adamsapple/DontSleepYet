using System;
using System.Threading.Tasks;
using DontSleepYet.Contracts.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DontSleepYet.Services;

public class UpdateConfirmationService : IUpdateConfirmationService
{
    public async Task<bool> ConfirmAsync(string version)
    {
        var root = (App.MainWindow.Content as FrameworkElement)?.XamlRoot
            ?? throw new InvalidOperationException("The main window is not ready.");
        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = "アップデート",
            Content = $"最新版 ({version}) があります。更新しますか？",
            PrimaryButtonText = "更新する",
            CloseButtonText = "キャンセル",
            DefaultButton = ContentDialogButton.Close
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }
}
