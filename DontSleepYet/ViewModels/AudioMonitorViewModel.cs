using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DontSleepYet.Audio;
using DontSleepYet.Models;
using Microsoft.UI.Dispatching;

namespace DontSleepYet.ViewModels;

public partial class AudioMonitorViewModel : ObservableObject, IDisposable
{
    private readonly AudioMonitorService service = new();
    private readonly DispatcherQueue dispatcher;
    private readonly DispatcherQueueTimer timer;
    private readonly LocalSettingsOptions settings;
    private AudioDeviceInfo? selected;
    private bool restoringOrSelecting;

    [ObservableProperty] private string deviceName = "未選択";
    [ObservableProperty] private string deviceIconGlyph = "";
    [ObservableProperty] private string status = "デバイスを選択してください。";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentLevelText))]
    private double currentLevel;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TargetLevelText))]
    private double targetLevel;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentLevelText))]
    private bool isConnected;
    [ObservableProperty] private bool hasSelection;

    public string CurrentLevelText => IsConnected ? $"{CurrentLevel:F0}%" : "--%";
    public string TargetLevelText => $"{TargetLevel:F0}%";

    public AudioMonitorViewModel(LocalSettingsOptions settings)
    {
        this.settings = settings;
        dispatcher = DispatcherQueue.GetForCurrentThread();
        service.VolumeChanged += OnVolumeChanged;
        timer = dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(2);
        timer.Tick += (_, _) => RefreshConnection();
    }

    public void Restore()
    {
        if (settings.AudioMonitor is not { } saved || string.IsNullOrWhiteSpace(saved.DeviceId)) return;

        selected = new AudioDeviceInfo(saved.DeviceId, saved.DeviceName, saved.IsCapture, saved.FormFactor);
        HasSelection = true;
        DeviceName = selected.DisplayName;
        DeviceIconGlyph = selected.IconGlyph;
        IsConnected = false;
        restoringOrSelecting = true;
        try { TargetLevel = double.IsFinite(saved.TargetLevel) ? Math.Clamp(saved.TargetLevel, 0, 100) : 0; }
        finally { restoringOrSelecting = false; }
        timer.Start();
        RefreshConnection();
    }

    public IReadOnlyList<AudioDeviceInfo> ListDevices()
    {
        try { return service.ListDevices(); }
        catch (Exception ex)
        {
            Status = $"一覧を取得できませんでした。{ex.Message}";
            return Array.Empty<AudioDeviceInfo>();
        }
    }

    public void SelectDevice(AudioDeviceInfo item)
    {
        selected = item;
        HasSelection = true;
        DeviceName = item.DisplayName;
        DeviceIconGlyph = item.IconGlyph;
        IsConnected = false;
        try
        {
            service.Connect(item.Id);
            restoringOrSelecting = true;
            try { TargetLevel = Math.Round(service.GetLevel() * 100); }
            finally { restoringOrSelecting = false; }
            CurrentLevel = service.GetLevel() * 100;
            IsConnected = true;
            Status = "監視中";
        }
        catch (Exception ex)
        {
            SetDisconnected(ex.Message);
        }
        SaveSelection();
        timer.Start();
    }

    [RelayCommand]
    private void ClearDevice()
    {
        timer.Stop();
        IsConnected = false;
        selected = null;
        service.Disconnect();
        HasSelection = false;
        DeviceName = "未選択";
        DeviceIconGlyph = "";
        Status = "デバイスを選択してください。";
        TargetLevel = 0;
        CurrentLevel = 0;
        settings.AudioMonitor = null;
    }

    partial void OnTargetLevelChanged(double value)
    {
        if (restoringOrSelecting || selected is null) return;
        SaveSelection();
        if (!IsConnected) return;
        try
        {
            service.SetLevel((float)(value / 100));
            CurrentLevel = service.GetLevel() * 100;
        }
        catch (Exception ex) { SetDisconnected(ex.Message); }
    }

    private void SaveSelection()
    {
        if (selected is not null)
            settings.AudioMonitor = new AudioMonitorSettings(selected.Id, selected.Name, selected.IsCapture, TargetLevel, selected.FormFactor);
    }

    private void OnVolumeChanged() => dispatcher.TryEnqueue(() => UpdateLevel());

    private void UpdateLevel()
    {
        if (!IsConnected) return;
        try
        {
            CurrentLevel = service.GetLevel() * 100;
            if (Math.Abs(CurrentLevel - TargetLevel) > 0.5)
            {
                service.SetLevel((float)(TargetLevel / 100));
                CurrentLevel = service.GetLevel() * 100;
            }
        }
        catch (Exception ex) { SetDisconnected(ex.Message); }
    }

    private void RefreshConnection()
    {
        if (selected is null) return;
        if (service.IsActive())
        {
            UpdateLevel();
            return;
        }
        SetDisconnected("接続を待っています。");
        try
        {
            service.Connect(selected.Id);
            IsConnected = true;
            Status = "監視中";
            UpdateLevel();
        }
        catch (Exception) { Status = "接続を待っています。"; }
    }

    private void SetDisconnected(string message)
    {
        IsConnected = false;
        service.Disconnect();
        Status = message;
    }

    public void Dispose()
    {
        timer.Stop();
        service.VolumeChanged -= OnVolumeChanged;
        service.Dispose();
    }
}
