using System.Collections.Specialized;

namespace DontSleepYet.Contracts.Services;

public interface IAppNotificationService
{
    bool IsRegistered { get; }
    string LogPath { get; }
    void Initialize();

    bool Show(string payload);

    NameValueCollection ParseArguments(string arguments);

    void Unregister();
}
