using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace DontSleepYet.Services;

internal sealed class UpdateLog
{
    public static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DontSleepYet", "UpdateLogs");

    public string FilePath { get; }
    public string CopyLogPath => Path.ChangeExtension(FilePath, ".copy.log");

    public UpdateLog()
    {
        Directory.CreateDirectory(DirectoryPath);
        FilePath = Path.Combine(DirectoryPath, $"update-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.log");
    }

    public void Write(string message)
    {
        try
        {
            File.AppendAllText(FilePath, $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}", Encoding.UTF8);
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
