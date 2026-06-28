using System.Collections.ObjectModel;
using System.Windows.Input;
using ShopERP.Application.DTOs.Backup;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Enums;
using ShopERP.Shared.Mvvm;

namespace ShopERP.ViewModels;

/// <summary>
/// ViewModel for the BackupSettingsPage — Google Drive backup management (WhatsApp-style).
/// </summary>
public sealed class BackupSettingsViewModel : BaseViewModel
{
    private readonly IGoogleAuthService _googleAuth;
    private readonly IBackupService _backupService;
    private readonly IRestoreService _restoreService;
    private readonly ISessionService _session;

    private bool _isGoogleConnected;
    private string _googleAccountEmail = string.Empty;
    private string _googleAccountName = string.Empty;
    private bool _autoBackupEnabled;
    private string _selectedFrequency = BackupFrequency.Daily;
    private int _retentionCount = 5;
    private string _lastBackupTime = "Never";
    private string _lastBackupSize = "—";
    private double _backupProgress;
    private bool _isBackingUp;
    private bool _isRestoring;
    private string _statusMessage = string.Empty;
    private string _statusColor = "Gray";

    public BackupSettingsViewModel(
        IGoogleAuthService googleAuth,
        IBackupService backupService,
        IRestoreService restoreService,
        ISessionService session)
    {
        _googleAuth = googleAuth;
        _backupService = backupService;
        _restoreService = restoreService;
        _session = session;

        ConnectGoogleCommand    = new RelayCommand(async _ => await ExecuteConnectGoogleAsync(), _ => !IsBackingUp && !IsRestoring);
        DisconnectGoogleCommand = new RelayCommand(async _ => await ExecuteDisconnectGoogleAsync(), _ => IsGoogleConnected && !IsBackingUp);
        BackupNowCommand        = new RelayCommand(async _ => await ExecuteBackupNowAsync(), _ => IsGoogleConnected && !IsBackingUp && !IsRestoring);
        RestoreBackupCommand    = new RelayCommand(async _ => await ExecuteRestoreAsync(), _ => IsGoogleConnected && !IsBackingUp && !IsRestoring);
        SaveSettingsCommand     = new RelayCommand(async _ => await ExecuteSaveSettingsAsync(), _ => !IsBackingUp);

        // Load initial state
        _ = LoadAsync();
    }

    // ── Properties ────────────────────────────────────────────────────────────

    public bool IsGoogleConnected
    {
        get => _isGoogleConnected;
        set
        {
            if (!SetProperty(ref _isGoogleConnected, value)) return;
            ((RelayCommand)BackupNowCommand).RaiseCanExecuteChanged();
            ((RelayCommand)DisconnectGoogleCommand).RaiseCanExecuteChanged();
            ((RelayCommand)RestoreBackupCommand).RaiseCanExecuteChanged();
        }
    }

    public string GoogleAccountEmail
    {
        get => _googleAccountEmail;
        set => SetProperty(ref _googleAccountEmail, value);
    }

    public string GoogleAccountName
    {
        get => _googleAccountName;
        set => SetProperty(ref _googleAccountName, value);
    }

    public bool AutoBackupEnabled
    {
        get => _autoBackupEnabled;
        set => SetProperty(ref _autoBackupEnabled, value);
    }

    public string SelectedFrequency
    {
        get => _selectedFrequency;
        set => SetProperty(ref _selectedFrequency, value);
    }

    public int RetentionCount
    {
        get => _retentionCount;
        set => SetProperty(ref _retentionCount, value);
    }

    public string LastBackupTime
    {
        get => _lastBackupTime;
        set => SetProperty(ref _lastBackupTime, value);
    }

    public string LastBackupSize
    {
        get => _lastBackupSize;
        set => SetProperty(ref _lastBackupSize, value);
    }

    public double BackupProgress
    {
        get => _backupProgress;
        set => SetProperty(ref _backupProgress, value);
    }

    public bool IsBackingUp
    {
        get => _isBackingUp;
        set
        {
            if (!SetProperty(ref _isBackingUp, value)) return;
            ((RelayCommand)BackupNowCommand).RaiseCanExecuteChanged();
            ((RelayCommand)RestoreBackupCommand).RaiseCanExecuteChanged();
            ((RelayCommand)SaveSettingsCommand).RaiseCanExecuteChanged();
            ((RelayCommand)ConnectGoogleCommand).RaiseCanExecuteChanged();
        }
    }

    public bool IsRestoring
    {
        get => _isRestoring;
        set
        {
            if (!SetProperty(ref _isRestoring, value)) return;
            ((RelayCommand)BackupNowCommand).RaiseCanExecuteChanged();
            ((RelayCommand)RestoreBackupCommand).RaiseCanExecuteChanged();
            ((RelayCommand)ConnectGoogleCommand).RaiseCanExecuteChanged();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string StatusColor
    {
        get => _statusColor;
        set => SetProperty(ref _statusColor, value);
    }

    public ObservableCollection<BackupFileInfoDto> BackupHistory { get; } = [];
    public List<string> FrequencyOptions { get; } = [BackupFrequency.Daily, BackupFrequency.Weekly, BackupFrequency.Monthly];

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand ConnectGoogleCommand { get; }
    public ICommand DisconnectGoogleCommand { get; }
    public ICommand BackupNowCommand { get; }
    public ICommand RestoreBackupCommand { get; }
    public ICommand SaveSettingsCommand { get; }

    // ── Loading ───────────────────────────────────────────────────────────────

    private async Task LoadAsync()
    {
        var userId = _session.CurrentUserId;
        if (userId == 0) return;

        // Check Google connection
        IsGoogleConnected = await _googleAuth.IsGoogleAccountConnectedAsync(userId);
        if (IsGoogleConnected)
        {
            var info = await _googleAuth.GetConnectedAccountInfoAsync(userId);
            if (info.IsSuccess)
            {
                GoogleAccountEmail = info.Value!.Email;
                GoogleAccountName = info.Value!.FullName;
            }
        }

        // Load backup settings
        var settingsResult = await _backupService.GetSettingsAsync(userId);
        if (settingsResult.IsSuccess)
        {
            var s = settingsResult.Value!;
            AutoBackupEnabled = s.AutoBackupEnabled;
            SelectedFrequency = s.BackupFrequency;
            RetentionCount = s.RetentionCount;
            LastBackupTime = s.LastBackupDisplay;
        }

        // Load backup history
        await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        var userId = _session.CurrentUserId;
        var historyResult = await _backupService.GetHistoryAsync(userId);
        if (!historyResult.IsSuccess) return;

        BackupHistory.Clear();
        foreach (var item in historyResult.Value!)
            BackupHistory.Add(item);

        // Update last backup info from history
        var latest = historyResult.Value!.FirstOrDefault();
        if (latest is not null)
        {
            LastBackupTime = latest.BackupDate.ToLocalTime().ToString("dd MMM yyyy, hh:mm tt");
            LastBackupSize = latest.FormattedSize;
        }
    }

    // ── Command Handlers ─────────────────────────────────────────────────────

    private async Task ExecuteConnectGoogleAsync()
    {
        StatusMessage = "Opening Google Sign-In…";
        StatusColor = "#1976D2";

        var result = await _googleAuth.SignInWithGoogleAsync();
        if (result.IsSuccess)
        {
            IsGoogleConnected = true;
            var info = await _googleAuth.GetConnectedAccountInfoAsync(_session.CurrentUserId);
            if (info.IsSuccess)
            {
                GoogleAccountEmail = info.Value!.Email;
                GoogleAccountName = info.Value!.FullName;
            }
            StatusMessage = "Google account connected!";
            StatusColor = "#4CAF50";
        }
        else
        {
            StatusMessage = result.Error;
            StatusColor = "#F44336";
        }
    }

    private async Task ExecuteDisconnectGoogleAsync()
    {
        var result = await _googleAuth.DisconnectGoogleAccountAsync(_session.CurrentUserId);
        if (result.IsSuccess)
        {
            IsGoogleConnected = false;
            GoogleAccountEmail = string.Empty;
            GoogleAccountName = string.Empty;
            StatusMessage = "Google account disconnected.";
            StatusColor = "#FF9800";
        }
        else
        {
            StatusMessage = result.Error;
            StatusColor = "#F44336";
        }
    }

    private async Task ExecuteBackupNowAsync()
    {
        IsBackingUp = true;
        BackupProgress = 0;
        StatusMessage = "Starting backup…";
        StatusColor = "#1976D2";

        try
        {
            var progress = new Progress<double>(p =>
            {
                BackupProgress = p;
                StatusMessage = p < 100 ? $"Backing up… {p:F0}%" : "Backup complete!";
            });

            var result = await _backupService.BackupNowAsync(_session.CurrentUserId, progress);

            if (result.IsSuccess)
            {
                StatusMessage = "Backup completed successfully!";
                StatusColor = "#4CAF50";
                await LoadHistoryAsync();
            }
            else
            {
                StatusMessage = result.Error;
                StatusColor = "#F44336";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Backup failed: {ex.Message}";
            StatusColor = "#F44336";
        }
        finally
        {
            IsBackingUp = false;
        }
    }

    private async Task ExecuteRestoreAsync()
    {
        if (BackupHistory.Count == 0)
        {
            StatusMessage = "No backups available to restore.";
            StatusColor = "#FF9800";
            return;
        }

        // Restore from the latest backup
        var latest = BackupHistory.FirstOrDefault(b => !string.IsNullOrEmpty(b.DriveFileId));
        if (latest is null)
        {
            StatusMessage = "No Google Drive backup found to restore.";
            StatusColor = "#FF9800";
            return;
        }

        IsRestoring = true;
        BackupProgress = 0;
        StatusMessage = "Restoring from backup…";
        StatusColor = "#1976D2";

        try
        {
            var progress = new Progress<double>(p =>
            {
                BackupProgress = p;
                StatusMessage = p < 100 ? $"Restoring… {p:F0}%" : "Restore complete!";
            });

            var result = await _restoreService.RestoreFromBackupAsync(latest.DriveFileId!, _session.CurrentUserId, progress);

            if (result.IsSuccess)
            {
                StatusMessage = "Restore completed! Please restart the application.";
                StatusColor = "#4CAF50";
            }
            else
            {
                StatusMessage = result.Error;
                StatusColor = "#F44336";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Restore failed: {ex.Message}";
            StatusColor = "#F44336";
        }
        finally
        {
            IsRestoring = false;
        }
    }

    private async Task ExecuteSaveSettingsAsync()
    {
        var dto = new BackupSettingsDto
        {
            AutoBackupEnabled = AutoBackupEnabled,
            BackupFrequency = SelectedFrequency,
            RetentionCount = RetentionCount,
        };

        var result = await _backupService.UpdateSettingsAsync(_session.CurrentUserId, dto);

        if (result.IsSuccess)
        {
            StatusMessage = "Settings saved.";
            StatusColor = "#4CAF50";
        }
        else
        {
            StatusMessage = result.Error;
            StatusColor = "#F44336";
        }
    }
}
