using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DontSleepYet.Contracts.Services;

namespace DontSleepYet.ViewModels;

public partial class TestViewModel : ObservableObject
{
    private readonly IAppNotificationService notifications;

    [ObservableProperty]
    private string notificationStatus = "未実行";

    public string NotificationLogPath => notifications.LogPath;

    public TestViewModel(IAppNotificationService notifications)
    {
        this.notifications = notifications;
    }

    [RelayCommand]
    private void TestNotification()
    {
        notifications.Initialize();
        if (!notifications.IsRegistered)
        {
            NotificationStatus = "通知登録に失敗しました。ログを確認してください。";
            return;
        }

        const string payload = """
            <toast>
              <visual>
                <binding template="ToastGeneric">
                  <text>DontSleepYet テスト通知</text>
                  <text>Windows 通知の表示テストです。</text>
                </binding>
              </visual>
            </toast>
            """;
        NotificationStatus = notifications.Show(payload)
            ? "通知を送信しました。Windows の通知を確認してください。"
            : "通知の送信に失敗しました。ログを確認してください。";
    }
}
