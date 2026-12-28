using System;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Web;
using DontSleepYet.Contracts.Services;
using Microsoft.Windows.AppNotifications;

namespace DontSleepYet.Notifications;

public class AppNotificationService : IAppNotificationService
{
    public bool IsRegistered { get; private set; }
    public string LogPath => NotificationLog.FilePath;

    public AppNotificationService(INavigationService navigationService)
    {
    }

    public void Initialize()
    {
        if (IsRegistered)
        {
            return;
        }

        AppNotificationManager? manager = null;
        var subscribed = false;
        try
        {
            manager = AppNotificationManager.Default;
            manager.NotificationInvoked += OnNotificationInvoked;
            subscribed = true;
            manager.Register();
            IsRegistered = true;
            NotificationLog.Write("Notification registration succeeded.");
        }
        catch (Exception ex)
        {
            if (subscribed && manager is not null)
            {
                manager.NotificationInvoked -= OnNotificationInvoked;
            }
            NotificationLog.Write($"Notification registration failed: {ex}");
        }
    }

    public void OnNotificationInvoked(AppNotificationManager sender, AppNotificationActivatedEventArgs args)
    {
        var action = args.Arguments["action"] ?? string.Empty;
        NotificationLog.Write($"Notification invoked. Action: {action}");
        if (action == "VisitInfo")
        {
            var url = args.Arguments["url"] ?? string.Empty;
            App.MainWindow.DispatcherQueue.TryEnqueue(() =>
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            });
        }
        else if (action == "Ignore")
        {
            App.GetService<IUpdateNotificationService>().IgnoreThisVersion();
        }
    }

    public bool Show(string payload)
    {
        try
        {
            var notification = new AppNotification(payload);
            AppNotificationManager.Default.Show(notification);
            NotificationLog.Write(notification.Id != 0
                ? $"Notification submitted. Id: {notification.Id}"
                : "Notification submission returned Id 0.");
            return notification.Id != 0;
        }
        catch (Exception ex)
        {
            NotificationLog.Write($"Notification show failed: {ex}");
            return false;
        }
    }

    public NameValueCollection ParseArguments(string arguments) => HttpUtility.ParseQueryString(arguments);

    public void Unregister()
    {
        if (IsRegistered)
        {
            AppNotificationManager.Default.NotificationInvoked -= OnNotificationInvoked;
            AppNotificationManager.Default.Unregister();
            IsRegistered = false;
            NotificationLog.Write("Notification unregistered.");
        }
    }
}
