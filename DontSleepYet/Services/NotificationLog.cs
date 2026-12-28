using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace DontSleepYet.Notifications;

internal static class NotificationLog
{
    private static readonly object Gate = new();
    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DontSleepYet", "Logs", "notifications.log");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.AppendAllText(FilePath, $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}", Encoding.UTF8);
            }
        }
        catch (IOException ex)
        {
            Debug.WriteLine(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            Debug.WriteLine(ex);
        }
    }
}
