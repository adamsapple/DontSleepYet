using DontSleepYet.Audio;
using DontSleepYet.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DontSleepYet.Views;

public sealed partial class AudioMonitorPage : Page
{
    public AudioMonitorViewModel ViewModel { get; }

    public AudioMonitorPage()
    {
        ViewModel = App.GetService<AudioMonitorViewModel>();
        InitializeComponent();
    }

    private async void ChangeDevice_Click(object sender, RoutedEventArgs e)
    {
        var devices = ViewModel.ListDevices();
        var list = new ListView
        {
            ItemsSource = devices,
            ItemTemplate = (DataTemplate)Resources["AudioDeviceTemplate"],
            SelectionMode = ListViewSelectionMode.Single,
            MaxHeight = 360
        };
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "監視デバイスを選択",
            Content = devices.Count == 0 ? new TextBlock { Text = "接続中のデバイスがありません。" } : list,
            PrimaryButtonText = "選択",
            CloseButtonText = "キャンセル",
            IsPrimaryButtonEnabled = false
        };
        list.SelectionChanged += (_, _) => dialog.IsPrimaryButtonEnabled = list.SelectedItem is AudioDeviceInfo;
        if (await dialog.ShowAsync() == ContentDialogResult.Primary && list.SelectedItem is AudioDeviceInfo selected)
        {
            ViewModel.SelectDevice(selected);
        }
    }
}
