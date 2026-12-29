using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DontSleepYet.Contracts.Services;
using DontSleepYet.Helpers;
using DontSleepYet.Models;
using Windows.ApplicationModel;

namespace DontSleepYet.ViewModels;

public partial class AboutViewModel : ObservableRecipient
{
    private readonly IUpdateCheckService updateCheckService;
    private readonly IUpdateService updateService;
    private readonly IUpdateConfirmationService updateConfirmationService;
    private readonly LocalSettingsOptions localSettings;

    [ObservableProperty]
    private string _versionDescription;

    [ObservableProperty]
    private string _updateStatus = string.Empty;

    public DateTime? UpdateCheckedAt => localSettings.UpdateCheck_LastCheckedAt == DateTime.MinValue
        ? null : localSettings.UpdateCheck_LastCheckedAt;

    public string ExecutablePath { get; } = Environment.ProcessPath ?? string.Empty;

    [ObservableProperty]
    private string _locationStatus = string.Empty;

    [RelayCommand]
    private void OpenExecutableFolder()
    {
        try
        {
            if (string.IsNullOrEmpty(ExecutablePath) || !File.Exists(ExecutablePath))
            {
                LocationStatus = "実行ファイルが見つかりませんでした。";
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,{ExecutablePath}",
                UseShellExecute = false
            });
            LocationStatus = string.Empty;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            LocationStatus = $"フォルダーを開けませんでした。{ex.Message}";
        }
    }

    public AboutViewModel(IUpdateCheckService updateCheckService, IUpdateService updateService,
        IUpdateConfirmationService updateConfirmationService, LocalSettingsOptions localSettings)
    {
        this.updateCheckService = updateCheckService;
        this.updateService = updateService;
        this.updateConfirmationService = updateConfirmationService;
        this.localSettings = localSettings;
        localSettings.PropertyChanged += OnLocalSettingsChanged;
        _versionDescription = GetVersionDescription();
    }

    private void OnLocalSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LocalSettingsOptions.UpdateCheck_LastCheckedAt))
        {
            OnPropertyChanged(nameof(UpdateCheckedAt));
        }
    }

    [RelayCommand]
    private async Task UpdateAsync()
    {
        try
        {
            UpdateStatus = "更新を確認しています。";
            var data = await updateCheckService.CheckUpdateAsync();
            if (!data.IsCheckSuccess)
            {
                UpdateStatus = "更新を確認できませんでした。";
                return;
            }
            localSettings.UpdateCheck_LastCheckedAt = DateTime.Now;
            if (!data.IsUpdateAvailable)
            {
                UpdateStatus = "最新バージョンです。";
                return;
            }
            if (data.ArchiveUrl is null)
            {
                UpdateStatus = "更新用ZIPが見つかりません。";
                return;
            }
            if (!await updateConfirmationService.ConfirmAsync(data.LatestVersion ?? string.Empty))
            {
                UpdateStatus = "更新をキャンセルしました。";
                return;
            }
            UpdateStatus = "更新を準備しています。";
            await updateService.UpdateAsync(data.ArchiveUrl);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            UpdateStatus = $"更新処理に失敗しました。ログ: {DontSleepYet.Services.UpdateLog.DirectoryPath}";
        }
    }

    private static string GetVersionDescription()
    {
        Version version;
        if (RuntimeHelper.IsMSIX)
        {
            var packageVersion = Package.Current.Id.Version;
            version = new(packageVersion.Major, packageVersion.Minor, packageVersion.Build, packageVersion.Revision);
        }
        else
        {
            version = Assembly.GetExecutingAssembly().GetName().Version!;
        }
        return $"{ "AppDisplayName".GetLocalized() } - {version.Major}.{version.Minor}.{version.Build}.{version.Revision}";
    }
}
