using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using DontSleepYet.Contracts.Services;

namespace DontSleepYet.Services;

public class GithubUnpackagedUpdateService : IUpdateService
{
    private static readonly HttpClient Client = new();

    public async Task UpdateAsync(Uri uri)
    {
        var log = new UpdateLog();
        var stage = "Preparation";
        try
        {
            log.Write($"Update started: {uri}");
            var staging = Path.Combine(Path.GetTempPath(), "DontSleepYet-update-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(staging);
            var zipPath = Path.Combine(staging, "update.zip");
            stage = "Download";
            log.Write("Download started.");
            using (var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();
                using var input = await response.Content.ReadAsStreamAsync();
                using var output = File.Create(zipPath);
                await input.CopyToAsync(output);
            }
            log.Write($"Download succeeded. Bytes: {new FileInfo(zipPath).Length}");

            stage = "Extraction";
            log.Write("Extraction started.");
            var extracted = Path.Combine(staging, "extracted");
            ZipFile.ExtractToDirectory(zipPath, extracted);
            var source = Path.Combine(extracted, "publish");
            if (!File.Exists(Path.Combine(source, "DontSleepYet.exe")))
            {
                throw new InvalidDataException("publish/DontSleepYet.exe was not found in the archive.");
            }
            log.Write("Extraction succeeded.");

            stage = "Updater launch";
            var target = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
            log.Write($"Copy source: {source}; destination: {target}");
            var script = Path.Combine(staging, "update.cmd");
            // The command process continues after the application exits.
            var batch = $"""
                @echo off
                setlocal DisableDelayedExpansion
                :wait
                tasklist /FI "PID eq {Environment.ProcessId}" /NH | findstr /R /C:"[ ]{Environment.ProcessId}[ ]" >nul
                if errorlevel 1 goto copy
                ping -n 2 127.0.0.1 >nul
                goto wait
                :copy
                >>"%DSY_UPDATE_LOG%" echo Copy started %date% %time%
                robocopy "%source%" "%target%" /E /R:3 /W:1 /UNILOG:"%DSY_COPY_LOG%"
                set "copyResult=%errorlevel%"
                if %copyResult% GEQ 8 goto copyFailed
                >>"%DSY_UPDATE_LOG%" echo Copy succeeded. Robocopy exit code: %copyResult%
                cd /d "%target%"
                >>"%DSY_UPDATE_LOG%" echo Restart requested %date% %time%
                start "" "%target%\DontSleepYet.exe"
                if errorlevel 1 goto restartFailed
                exit /b 0
                :copyFailed
                >>"%DSY_UPDATE_LOG%" echo Copy failed. Robocopy exit code: %copyResult%
                exit /b 1
                :restartFailed
                >>"%DSY_UPDATE_LOG%" echo Restart command failed.
                exit /b 1
                """;
            await File.WriteAllTextAsync(script, batch.Replace("\r\n", "\n").Replace("\n", "\r\n"), Encoding.ASCII);
            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                WorkingDirectory = staging,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("/d");
            startInfo.ArgumentList.Add("/c");
            startInfo.ArgumentList.Add("update.cmd");
            startInfo.Environment["source"] = source;
            startInfo.Environment["target"] = target;
            startInfo.Environment["DSY_UPDATE_LOG"] = log.FilePath;
            startInfo.Environment["DSY_COPY_LOG"] = log.CopyLogPath;
            var app = Microsoft.UI.Xaml.Application.Current as App
                ?? throw new InvalidOperationException("Application instance is unavailable.");
            using var process = Process.Start(startInfo) ?? throw new IOException("Could not start the update process.");
            log.Write("Updater started. Closing application.");
            App.HandleClosedEvents = false;
            app.CloseWindow();
            app.Exit();
        }
        catch (Exception ex)
        {
            log.Write($"{stage} failed: {ex}");
            throw;
        }
    }
}
