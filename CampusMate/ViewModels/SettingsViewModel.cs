using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// Settings ViewModel supporting live persistent Light/Dark/System theme switching,
/// verified environment health, in-UI Change Password flow, and WAL-safe SQLite Backup &amp; Restore.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "Transient PageViewModelBase resources are deterministically released in OnNavigatedFrom without pinning transient instances in root DI ServiceProvider.")]
public sealed class SettingsViewModel : PageViewModelBase
{
    private readonly IThemeService _themeService;
    private readonly IDatabaseInitializer _databaseInitializer;
    private WriteableBitmap? _glassPreviewBitmap;
    private GlassBackdropRenderer.RenderKey? _glassPreviewKey;
    private readonly IAuthService _authService;
    private readonly IDatabaseBackupService _backupService;
    private readonly IDatabaseFilePicker? _databaseFilePicker;
    private readonly IAppPreferencesService? _preferencesService;
    private readonly IAppUpdateService? _appUpdateService;
    private readonly IExternalLauncherService? _externalLauncherService;
    private readonly IDataExportService? _dataExportService;
    private readonly ICourseService? _courseService;
    private readonly IClassRoutineService? _routineService;
    private readonly IAssignmentService? _assignmentService;
    private readonly IExamService? _examService;
    private readonly ISemesterService? _semesterService;
    private readonly ISecureCredentialStore? _credentialStore;
    private readonly IEncryptedVaultService? _vaultService;
    private readonly IWorkspaceProfileService? _profileService;
    private readonly IDatabaseService? _databaseService;
    private readonly IWallpaperImagePicker? _wallpaperImagePicker;
    private readonly string _appVersion;

    private CancellationTokenSource? _updateCheckCts;
    private CancellationTokenSource? _previewRenderCts;
    private int _previewGeneration;
    private bool _cleanedUp;
    private bool _isBusy;
    private bool _isCheckingForUpdates;
    private bool _autoCheckForUpdates;
    private bool _desktopNotificationsEnabled;
    private bool _minimizeToTrayOnClose;
    private bool _isDownloadingUpdate;
    private double _updateDownloadProgress;
    private string? _updateDownloadMessage;
    private string? _verifiedInstallerPath;
    private bool _isPasswordFormOpen;
    private bool _isRecoveryFormOpen;
    private bool _isRestoreConfirmVisible;
    private string? _pendingRestoreSourcePath;
    private string? _generatedRecoveryKey;

    private string _currentPasswordInput = string.Empty;
    private string _newPasswordInput = string.Empty;
    private string _confirmNewPasswordInput = string.Empty;

    private SelectionOption<GradeScalePreset> _selectedGradeScale;
    private SelectionOption<double> _selectedTargetAttendance;
    private SelectionOption<double> _selectedLateAttendanceWeight;

    private string? _currentPasswordError;
    private string? _newPasswordError;
    private string? _confirmNewPasswordError;

    private string _databaseStatus = "Configured (SQLite)";
    private SemanticTone _databaseStatusTone = SemanticTone.Primary;
    private string? _feedbackMessage;
    private SemanticTone _feedbackTone = SemanticTone.Success;

    private string _vaultPassphraseInput = string.Empty;
    private bool _aiAssistantEnabled;
    private string _aiEndpointUrlInput = "http://localhost:11434/v1/chat/completions";
    private string _aiModelNameInput = "llama3.2";
    private string _aiApiKeyInput = string.Empty;
    private bool _hasSavedAiApiKey;
    private string _newProfileNameInput = string.Empty;
    private WorkspaceProfileEntry? _selectedWorkspaceProfile;
    private string _activeWorkspaceLabel = "Default Workspace";
    private bool _keepMeSignedIn = true;

    public SettingsViewModel(
        IAppInfoService appInfoService,
        IThemeService themeService,
        IDatabasePathProvider databasePathProvider,
        IDatabaseInitializer databaseInitializer,
        IAuthService authService,
        IDatabaseBackupService backupService,
        IDatabaseFilePicker? databaseFilePicker = null,
        IAppPreferencesService? preferencesService = null,
        IAppUpdateService? appUpdateService = null,
        IExternalLauncherService? externalLauncherService = null,
        IDataExportService? dataExportService = null,
        ICourseService? courseService = null,
        IClassRoutineService? routineService = null,
        IAssignmentService? assignmentService = null,
        IExamService? examService = null,
        ISemesterService? semesterService = null,
        ISecureCredentialStore? credentialStore = null,
        IEncryptedVaultService? vaultService = null,
        IWorkspaceProfileService? profileService = null,
        IDatabaseService? databaseService = null,
        IWallpaperImagePicker? wallpaperImagePicker = null)
        : base(
            section: AppSection.Settings,
            title: "Settings",
            subtitle: "Appearance, notifications, exports, encrypted vault, AI & workspaces",
            description:
                "Switch between Obsidian Light/Dark/System themes, export academic calendars/reports, " +
                "manage AES-256-GCM encrypted vault snapshots, opt-in local AI settings, and isolated student profiles.")
    {
        ArgumentNullException.ThrowIfNull(appInfoService);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(databasePathProvider);
        ArgumentNullException.ThrowIfNull(databaseInitializer);
        ArgumentNullException.ThrowIfNull(authService);
        ArgumentNullException.ThrowIfNull(backupService);

        _themeService = themeService;
        _databaseInitializer = databaseInitializer;
        _authService = authService;
        _backupService = backupService;
        _databaseFilePicker = databaseFilePicker;
        _preferencesService = preferencesService;
        _appUpdateService = appUpdateService;
        _externalLauncherService = externalLauncherService;
        _dataExportService = dataExportService;
        _courseService = courseService;
        _routineService = routineService;
        _assignmentService = assignmentService;
        _examService = examService;
        _semesterService = semesterService;
        _credentialStore = credentialStore;
        _vaultService = vaultService;
        _profileService = profileService;
        _databaseService = databaseService;
        _wallpaperImagePicker = wallpaperImagePicker;
        _appVersion = appInfoService.Version;
        _autoCheckForUpdates = preferencesService?.LoadAutoCheckUpdates() ?? true;
        _desktopNotificationsEnabled = preferencesService?.LoadDesktopNotificationsEnabled() ?? false;
        _minimizeToTrayOnClose = preferencesService?.LoadMinimizeToTrayOnClose() ?? false;
        _keepMeSignedIn = preferencesService?.LoadKeepSignedIn() ?? true;
        _aiAssistantEnabled = preferencesService?.LoadAiAssistantEnabled() ?? false;
        _aiEndpointUrlInput = preferencesService?.LoadAiEndpointUrl() ?? "http://localhost:11434/v1/chat/completions";
        _aiModelNameInput = preferencesService?.LoadAiModelName() ?? "llama3.2";

        GradeScaleOptions =
        [
            new(GradeScalePreset.Aiub40, "AIUB 4.0 (90% = A+, 85% = A)"),
            new(GradeScalePreset.UgcBangladesh40, "UGC 4.0 (80% = A+, 75% = A)"),
            new(GradeScalePreset.UsStandard40, "US Standard 4.0 (93% = A)")
        ];
        var savedScale = preferencesService?.LoadGradeScalePreset() ?? GradeScalePreset.Aiub40;
        _selectedGradeScale = GradeScaleOptions.FirstOrDefault(o => o.Value == savedScale) ?? GradeScaleOptions[0];

        TargetAttendanceOptions =
        [
            new(70.0, "70% Minimum"),
            new(75.0, "75% Standard"),
            new(80.0, "80% Strict"),
            new(85.0, "85% Honors"),
            new(90.0, "90% Very Strict")
        ];
        var savedTarget = preferencesService?.LoadTargetAttendancePercent() ?? 75.0;
        _selectedTargetAttendance = TargetAttendanceOptions.FirstOrDefault(o => Math.Abs(o.Value - savedTarget) < 0.1)
            ?? TargetAttendanceOptions[1];

        LateAttendanceWeightOptions =
        [
            new(0.0, "0% (Late counts as Missed)"),
            new(0.5, "50% (Late = Half Class)"),
            new(1.0, "100% (Late counts as Present)")
        ];
        var savedLateWeight = preferencesService?.LoadLateAttendanceWeight() ?? 0.0;
        _selectedLateAttendanceWeight = LateAttendanceWeightOptions.FirstOrDefault(o => Math.Abs(o.Value - savedLateWeight) < 0.05)
            ?? LateAttendanceWeightOptions[0];

        ApplicationName = appInfoService.ApplicationName;
        AppVersion = appInfoService.Version;
        TargetFramework = appInfoService.TargetFramework;
        UiFramework = appInfoService.UiFramework;
        PhaseStatus = appInfoService.PhaseStatus;
        RuntimePlatform = appInfoService.RuntimePlatform;
        DatabasePath = databasePathProvider.DatabaseFilePath;
        PreferencesPath = AppPreferencesService.GetPreferencesFilePath(databasePathProvider.DatabaseFilePath);

        RefreshDatabaseStatus();

        SetLightThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.Light));
        SetDarkThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.Dark));
        SetSystemThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.System));
        SelectColorThemeCommand = new RelayCommand<AppColorTheme>(SelectColorTheme);

        ColorThemeOptions = ThemeOptionViewModel.CreateCatalogOptions(
            _themeService.AvailableColorThemes,
            _themeService.CurrentColorTheme);

        var initialGlass = _themeService.CurrentGlassSettings;
        GlassPresetOptions = GlassPresetOptionViewModel.CreateAll(initialGlass.DetectMatchingPreset());
        GlassBackdropOptions = GlassBackdropOptionViewModel.CreateAll(initialGlass.BackdropKind, _themeService.IsDarkTheme);
        ToggleGlassCommand = new RelayCommand(() => IsGlassEnabled = !IsGlassEnabled);
        SelectGlassPresetCommand = new RelayCommand<GlassPresetKind>(ApplyGlassPreset);
        SelectGlassBackdropCommand = new RelayCommand<GlassBackdropKind>(SelectGlassBackdrop);
        BrowseCustomWallpaperCommand = new AsyncRelayCommand(() => BrowseCustomWallpaperAsync(), () => !IsBusy && _wallpaperImagePicker is not null);
        ClearCustomWallpaperCommand = new RelayCommand(ClearCustomWallpaper, () => !IsBusy && HasCustomWallpaper);
        ResetGlassDefaultsCommand = new RelayCommand(ResetGlassDefaults, () => !IsBusy);

        OpenPasswordFormCommand = new RelayCommand(OpenPasswordForm, () => CanOpenPasswordForm && !IsBusy);
        CancelPasswordFormCommand = new RelayCommand(CancelPasswordForm, () => !IsBusy);
        SubmitChangePasswordCommand = new AsyncRelayCommand(() => SubmitChangePasswordAsync(), () => !IsBusy);
        OpenRecoveryFormCommand = new RelayCommand(OpenRecoveryForm, () => CanOpenPasswordForm && !IsBusy);
        CancelRecoveryFormCommand = new RelayCommand(CancelRecoveryForm, () => !IsBusy);
        RegenerateRecoveryKeyCommand = new AsyncRelayCommand(() => RegenerateRecoveryKeyAsync(), () => !IsBusy);
        DismissGeneratedRecoveryKeyCommand = new RelayCommand(() => GeneratedRecoveryKey = null);

        _generatedRecoveryKey = _authService.ConsumeNewlyGeneratedRecoveryKey();

        CheckForUpdatesCommand = new AsyncRelayCommand(
            () => CheckForUpdatesAsync(),
            () => !IsCheckingForUpdates && _appUpdateService is not null);
        DownloadUpdateCommand = new AsyncRelayCommand(
            DownloadUpdateAsync,
            () => CanDownloadOrViewRelease);
        OpenReleaseNotesCommand = new AsyncRelayCommand(
            OpenReleaseNotesAsync,
            () => CanViewReleaseNotes);
        DownloadAndVerifyUpdateCommand = new AsyncRelayCommand(
            () => DownloadAndVerifyUpdateAsync(),
            () => IsUpdateAvailable && !IsDownloadingUpdate && _appUpdateService is not null);
        OpenVerifiedInstallerCommand = new RelayCommand(
            OpenVerifiedInstallerFolder,
            () => HasVerifiedInstallerReady);
        ExportAcademicReportHtmlCommand = new AsyncRelayCommand(
            () => ExportAcademicReportHtmlAsync(),
            () => !IsBusy && _dataExportService is not null && _courseService is not null);
        ExportAcademicIcsCommand = new AsyncRelayCommand(
            () => ExportAcademicIcsAsync(),
            () => !IsBusy && _dataExportService is not null && _routineService is not null);

        ExportBackupCommand = new AsyncRelayCommand(() => ExportBackupInteractiveAsync(), () => !IsBusy);
        BrowseRestoreBackupCommand = new AsyncRelayCommand(() => BrowseRestoreBackupAsync(), () => !IsBusy);
        ConfirmRestoreCommand = new AsyncRelayCommand(() => ConfirmRestoreAsync(), () => !IsBusy && !string.IsNullOrWhiteSpace(_pendingRestoreSourcePath));
        CancelRestoreCommand = new RelayCommand(CancelRestore, () => !IsBusy);

        ExportEncryptedVaultCommand = new AsyncRelayCommand(
            () => ExportEncryptedVaultAsync(),
            () => !IsBusy && _vaultService is not null);
        ImportEncryptedVaultCommand = new AsyncRelayCommand(
            () => ImportEncryptedVaultAsync(),
            () => !IsBusy && _vaultService is not null);
        MergeEncryptedVaultCommand = new AsyncRelayCommand(
            () => MergeEncryptedVaultAsync(),
            () => !IsBusy && _vaultService is not null);
        SaveAiSettingsCommand = new AsyncRelayCommand(
            () => SaveAiSettingsAsync(),
            () => !IsBusy);
        ClearAiApiKeyCommand = new AsyncRelayCommand(
            () => ClearAiApiKeyAsync(),
            () => !IsBusy && _credentialStore is not null);
        CreateWorkspaceProfileCommand = new RelayCommand(
            CreateWorkspaceProfile,
            () => !IsBusy && _profileService is not null);
        ActivateWorkspaceProfileCommand = new RelayCommand(
            ActivateWorkspaceProfile,
            () => !IsBusy && _profileService is not null && SelectedWorkspaceProfile is not null);
        CompactDatabaseCommand = new AsyncRelayCommand(
            () => CompactDatabaseAsync(),
            () => !IsBusy && _databaseService is not null);
        ExportDiagnosticsCommand = new AsyncRelayCommand(
            () => ExportDiagnosticsAsync(),
            () => !IsBusy && _databaseService is not null && _dataExportService is not null);

        DismissFeedbackCommand = new RelayCommand(() => FeedbackMessage = null);

        RefreshWorkspaceProfiles();
        _ = RefreshAiKeyStatusAsync();

        _themeService.ThemeChanged += OnThemeChanged;
        _themeService.GlassThemeChanged += OnGlassThemeChanged;
        _authService.AuthStateChanged += OnAuthStateChanged;
        if (_appUpdateService is not null)
        {
            _appUpdateService.UpdateStateChanged += OnUpdateStateChanged;
            _appUpdateService.DownloadStateChanged += OnDownloadStateChanged;
        }
    }

    public string ApplicationName { get; }
    public string AppVersion { get; }
    public string TargetFramework { get; }
    public string UiFramework { get; }
    public string PhaseStatus { get; }
    public string RuntimePlatform { get; }
    public string DatabasePath { get; }
    public string PreferencesPath { get; }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Bound as instance property in Avalonia XAML DataContext.")]
    public string AccountSecuritySummary => "Offline Registration & Login (PBKDF2-SHA256)";
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Bound as instance property in Avalonia XAML DataContext.")]
    public string StorageEngineSummary => "SQLCipher AES-256 + WAL · ForeignKeys=True · secure_delete=ON";
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Bound as instance property in Avalonia XAML DataContext.")]
    public string IsolationPrivacyNote => OperatingSystem.IsMacOS()
        ? "Every user who installs CampusMate gets their own private database inside their local macOS " +
          "Application Support user folder — no personal student accounts or academic data are bundled inside the installer."
        : OperatingSystem.IsWindows()
            ? "Every user who installs CampusMate gets their own private database inside their local Windows " +
              "AppData\\Local user folder — no personal student accounts or academic data are bundled inside the installer."
            : "Every user who installs CampusMate gets their own private database inside their local " +
              "application data folder — no personal student accounts or academic data are bundled inside the installer.";
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Bound as instance property in Avalonia XAML DataContext.")]
    public string ManualBackupCommandHint =>
        "Use Export Backup (.db) above while running (WAL online backup), or quit CampusMate (" +
        (OperatingSystem.IsMacOS() ? "Cmd + Q" : "Alt + F4") +
        ") and copy campusmate.db manually.";

    public string AccountOwnerSummary => _authService.CurrentStudent is { } student
        ? $"Signed in as {student.FullName} ({student.StudentId}) · Protected by 600,000-iter PBKDF2-SHA256"
        : "Sign in with an active profile to update your local account password.";

    public bool CanOpenPasswordForm => _authService.CurrentStudent is not null;

    public string DatabaseStatus
    {
        get => _databaseStatus;
        private set => SetProperty(ref _databaseStatus, value);
    }

    public SemanticTone DatabaseStatusTone
    {
        get => _databaseStatusTone;
        private set => SetProperty(ref _databaseStatusTone, value);
    }

    public string? FeedbackMessage
    {
        get => _feedbackMessage;
        private set => SetProperty(ref _feedbackMessage, value);
    }

    public SemanticTone FeedbackTone
    {
        get => _feedbackTone;
        private set => SetProperty(ref _feedbackTone, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OpenPasswordFormCommand.NotifyCanExecuteChanged();
                CancelPasswordFormCommand.NotifyCanExecuteChanged();
                SubmitChangePasswordCommand.NotifyCanExecuteChanged();
                OpenRecoveryFormCommand.NotifyCanExecuteChanged();
                CancelRecoveryFormCommand.NotifyCanExecuteChanged();
                RegenerateRecoveryKeyCommand.NotifyCanExecuteChanged();
                ExportBackupCommand.NotifyCanExecuteChanged();
                BrowseRestoreBackupCommand.NotifyCanExecuteChanged();
                ConfirmRestoreCommand.NotifyCanExecuteChanged();
                CancelRestoreCommand.NotifyCanExecuteChanged();
                ExportEncryptedVaultCommand.NotifyCanExecuteChanged();
                ImportEncryptedVaultCommand.NotifyCanExecuteChanged();
                MergeEncryptedVaultCommand.NotifyCanExecuteChanged();
                SaveAiSettingsCommand.NotifyCanExecuteChanged();
                ClearAiApiKeyCommand.NotifyCanExecuteChanged();
                CreateWorkspaceProfileCommand.NotifyCanExecuteChanged();
                ActivateWorkspaceProfileCommand.NotifyCanExecuteChanged();
                CompactDatabaseCommand.NotifyCanExecuteChanged();
                ExportDiagnosticsCommand.NotifyCanExecuteChanged();
                ExportAcademicReportHtmlCommand.NotifyCanExecuteChanged();
                ExportAcademicIcsCommand.NotifyCanExecuteChanged();
                BrowseCustomWallpaperCommand.NotifyCanExecuteChanged();
                ClearCustomWallpaperCommand.NotifyCanExecuteChanged();
                ResetGlassDefaultsCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsPasswordFormOpen
    {
        get => _isPasswordFormOpen;
        private set => SetProperty(ref _isPasswordFormOpen, value);
    }

    public bool IsRecoveryFormOpen
    {
        get => _isRecoveryFormOpen;
        private set => SetProperty(ref _isRecoveryFormOpen, value);
    }

    public string? GeneratedRecoveryKey
    {
        get => _generatedRecoveryKey;
        private set
        {
            if (SetProperty(ref _generatedRecoveryKey, value))
            {
                OnPropertyChanged(nameof(HasGeneratedRecoveryKey));
            }
        }
    }

    public bool HasGeneratedRecoveryKey => !string.IsNullOrWhiteSpace(GeneratedRecoveryKey);

    public string CurrentPasswordInput
    {
        get => _currentPasswordInput;
        set
        {
            if (SetProperty(ref _currentPasswordInput, value ?? string.Empty))
            {
                CurrentPasswordError = null;
            }
        }
    }

    public string NewPasswordInput
    {
        get => _newPasswordInput;
        set
        {
            if (SetProperty(ref _newPasswordInput, value ?? string.Empty))
            {
                NewPasswordError = null;
            }
        }
    }

    public string ConfirmNewPasswordInput
    {
        get => _confirmNewPasswordInput;
        set
        {
            if (SetProperty(ref _confirmNewPasswordInput, value ?? string.Empty))
            {
                ConfirmNewPasswordError = null;
            }
        }
    }

    public string? CurrentPasswordError
    {
        get => _currentPasswordError;
        private set => SetProperty(ref _currentPasswordError, value);
    }

    public string? NewPasswordError
    {
        get => _newPasswordError;
        private set => SetProperty(ref _newPasswordError, value);
    }

    public string? ConfirmNewPasswordError
    {
        get => _confirmNewPasswordError;
        private set => SetProperty(ref _confirmNewPasswordError, value);
    }

    public bool IsRestoreConfirmVisible
    {
        get => _isRestoreConfirmVisible;
        private set => SetProperty(ref _isRestoreConfirmVisible, value);
    }

    public string RestoreConfirmMessage => string.IsNullOrWhiteSpace(_pendingRestoreSourcePath)
        ? "Restore the selected SQLite database backup?"
        : $"Restore local database from \"{Path.GetFileName(_pendingRestoreSourcePath)}\"?";

    public IRelayCommand SetLightThemeCommand { get; }
    public IRelayCommand SetDarkThemeCommand { get; }
    public IRelayCommand SetSystemThemeCommand { get; }
    public IRelayCommand<AppColorTheme> SelectColorThemeCommand { get; }
    public IRelayCommand ToggleGlassCommand { get; }
    public IRelayCommand<GlassPresetKind> SelectGlassPresetCommand { get; }
    public IRelayCommand<GlassBackdropKind> SelectGlassBackdropCommand { get; }
    public IAsyncRelayCommand BrowseCustomWallpaperCommand { get; }
    public IRelayCommand ClearCustomWallpaperCommand { get; }
    public IRelayCommand ResetGlassDefaultsCommand { get; }
    public IRelayCommand OpenPasswordFormCommand { get; }
    public IRelayCommand CancelPasswordFormCommand { get; }
    public IRelayCommand SubmitChangePasswordCommand { get; }
    public IRelayCommand OpenRecoveryFormCommand { get; }
    public IRelayCommand CancelRecoveryFormCommand { get; }
    public IAsyncRelayCommand RegenerateRecoveryKeyCommand { get; }
    public IRelayCommand DismissGeneratedRecoveryKeyCommand { get; }
    public IAsyncRelayCommand CheckForUpdatesCommand { get; }
    public IAsyncRelayCommand DownloadUpdateCommand { get; }
    public IAsyncRelayCommand OpenReleaseNotesCommand { get; }
    public IAsyncRelayCommand DownloadAndVerifyUpdateCommand { get; }
    public IRelayCommand OpenVerifiedInstallerCommand { get; }
    public IAsyncRelayCommand ExportAcademicReportHtmlCommand { get; }
    public IAsyncRelayCommand ExportAcademicIcsCommand { get; }
    public IRelayCommand ExportBackupCommand { get; }
    public IRelayCommand BrowseRestoreBackupCommand { get; }
    public IRelayCommand ConfirmRestoreCommand { get; }
    public IRelayCommand CancelRestoreCommand { get; }
    public IAsyncRelayCommand ExportEncryptedVaultCommand { get; }
    public IAsyncRelayCommand ImportEncryptedVaultCommand { get; }
    public IAsyncRelayCommand MergeEncryptedVaultCommand { get; }
    public IAsyncRelayCommand SaveAiSettingsCommand { get; }
    public IAsyncRelayCommand ClearAiApiKeyCommand { get; }
    public IRelayCommand CreateWorkspaceProfileCommand { get; }
    public IRelayCommand ActivateWorkspaceProfileCommand { get; }
    public IAsyncRelayCommand CompactDatabaseCommand { get; }
    public IAsyncRelayCommand ExportDiagnosticsCommand { get; }
    public IRelayCommand DismissFeedbackCommand { get; }

    public ObservableCollection<WorkspaceProfileEntry> WorkspaceProfiles { get; } = [];

    public string VaultPassphraseInput
    {
        get => _vaultPassphraseInput;
        set => SetProperty(ref _vaultPassphraseInput, value ?? string.Empty);
    }

    public bool AiAssistantEnabled
    {
        get => _aiAssistantEnabled;
        set
        {
            if (SetProperty(ref _aiAssistantEnabled, value))
            {
                _preferencesService?.SaveAiAssistantEnabled(value);
                OnPropertyChanged(nameof(AiAssistantStatusText));
                ShowSuccess(value
                    ? "Opt-in AI assistant enabled for manual flashcard & syllabus requests."
                    : "AI assistant set to Strict Offline Mode (heuristic extractors only).");
            }
        }
    }

    public string AiEndpointUrlInput
    {
        get => _aiEndpointUrlInput;
        set => SetProperty(ref _aiEndpointUrlInput, value ?? string.Empty);
    }

    public string AiModelNameInput
    {
        get => _aiModelNameInput;
        set => SetProperty(ref _aiModelNameInput, value ?? string.Empty);
    }

    public string AiApiKeyInput
    {
        get => _aiApiKeyInput;
        set => SetProperty(ref _aiApiKeyInput, value ?? string.Empty);
    }

    public bool HasSavedAiApiKey
    {
        get => _hasSavedAiApiKey;
        private set
        {
            if (SetProperty(ref _hasSavedAiApiKey, value))
            {
                OnPropertyChanged(nameof(AiKeyStatusText));
            }
        }
    }

    public string AiAssistantStatusText => AiAssistantEnabled
        ? "Connected Mode · Manual user clicks only"
        : "Offline Only (Recommended Default)";

    public string AiKeyStatusText => HasSavedAiApiKey
        ? "API key stored encrypted on disk (never synced in plaintext)"
        : "No BYOK API key stored (not required for local Ollama)";

    public string NewProfileNameInput
    {
        get => _newProfileNameInput;
        set => SetProperty(ref _newProfileNameInput, value ?? string.Empty);
    }

    public WorkspaceProfileEntry? SelectedWorkspaceProfile
    {
        get => _selectedWorkspaceProfile;
        set
        {
            if (SetProperty(ref _selectedWorkspaceProfile, value))
            {
                ActivateWorkspaceProfileCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string ActiveWorkspaceLabel
    {
        get => _activeWorkspaceLabel;
        private set => SetProperty(ref _activeWorkspaceLabel, value);
    }

    public IReadOnlyList<SelectionOption<GradeScalePreset>> GradeScaleOptions { get; }
    public IReadOnlyList<SelectionOption<double>> TargetAttendanceOptions { get; }
    public IReadOnlyList<SelectionOption<double>> LateAttendanceWeightOptions { get; }

    public SelectionOption<GradeScalePreset> SelectedGradeScale
    {
        get => _selectedGradeScale;
        set
        {
            if (value is not null && SetProperty(ref _selectedGradeScale, value))
            {
                _preferencesService?.SaveGradeScalePreset(value.Value);
                ShowSuccess($"Grading scale switched to {value.Label}.");
            }
        }
    }

    public SelectionOption<double> SelectedTargetAttendance
    {
        get => _selectedTargetAttendance;
        set
        {
            if (value is not null && SetProperty(ref _selectedTargetAttendance, value))
            {
                _preferencesService?.SaveTargetAttendancePercent(value.Value);
                ShowSuccess($"Global attendance target saved as {value.Value:0.#}%.");
            }
        }
    }

    public SelectionOption<double> SelectedLateAttendanceWeight
    {
        get => _selectedLateAttendanceWeight;
        set
        {
            if (value is not null && SetProperty(ref _selectedLateAttendanceWeight, value))
            {
                _preferencesService?.SaveLateAttendanceWeight(value.Value);
                ShowSuccess($"Late attendance weight saved cleanly.");
            }
        }
    }

    public bool AutoCheckForUpdates
    {
        get => _autoCheckForUpdates;
        set
        {
            if (SetProperty(ref _autoCheckForUpdates, value))
            {
                _preferencesService?.SaveAutoCheckUpdates(value);
            }
        }
    }

    public bool DesktopNotificationsEnabled
    {
        get => _desktopNotificationsEnabled;
        set
        {
            if (SetProperty(ref _desktopNotificationsEnabled, value))
            {
                _preferencesService?.SaveDesktopNotificationsEnabled(value);
                ShowSuccess(value
                    ? "Desktop OS reminders enabled for upcoming classes, exams & focus sessions."
                    : "Desktop OS alerts muted (in-app notification bell stays active).");
            }
        }
    }

    public bool MinimizeToTrayOnClose
    {
        get => _minimizeToTrayOnClose;
        set
        {
            if (SetProperty(ref _minimizeToTrayOnClose, value))
            {
                _preferencesService?.SaveMinimizeToTrayOnClose(value);
                ShowSuccess(value
                    ? "Background tray persistence enabled: closing the window hides CampusMate to the tray/menu bar."
                    : "Background tray persistence disabled: closing the window exits CampusMate immediately.");
            }
        }
    }

    public bool KeepMeSignedIn
    {
        get => _keepMeSignedIn;
        set
        {
            if (SetProperty(ref _keepMeSignedIn, value))
            {
                _preferencesService?.SaveKeepSignedIn(value);
                if (value)
                {
                    _authService.PersistCurrentSession();
                    ShowSuccess("Stay signed in enabled: CampusMate opens directly to Dashboard until you click Sign Out / Lock.");
                }
                else
                {
                    _authService.ClearSavedSession();
                    ShowSuccess("Startup lock enabled: CampusMate will require your password next time it opens.");
                }
            }
        }
    }

    public bool IsDownloadingUpdate
    {
        get => _isDownloadingUpdate;
        private set
        {
            if (SetProperty(ref _isDownloadingUpdate, value))
            {
                DownloadAndVerifyUpdateCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public double UpdateDownloadProgress
    {
        get => _updateDownloadProgress;
        private set => SetProperty(ref _updateDownloadProgress, value);
    }

    public string? UpdateDownloadMessage
    {
        get => _updateDownloadMessage;
        private set
        {
            if (SetProperty(ref _updateDownloadMessage, value))
            {
                OnPropertyChanged(nameof(HasUpdateDownloadStatus));
            }
        }
    }

    public bool HasUpdateDownloadStatus => !string.IsNullOrWhiteSpace(_updateDownloadMessage);
    public bool HasVerifiedInstallerReady => !string.IsNullOrWhiteSpace(_verifiedInstallerPath) && File.Exists(_verifiedInstallerPath);
    public string VerifiedInstallerFileName => string.IsNullOrWhiteSpace(_verifiedInstallerPath) ? string.Empty : Path.GetFileName(_verifiedInstallerPath);

    public bool IsCheckingForUpdates
    {
        get => _isCheckingForUpdates;
        private set
        {
            if (SetProperty(ref _isCheckingForUpdates, value))
            {
                OnPropertyChanged(nameof(CheckForUpdatesButtonLabel));
                CheckForUpdatesCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string CheckForUpdatesButtonLabel =>
        IsCheckingForUpdates ? "Checking..." : "Check for Updates";

    public bool IsUpdateAvailable => CurrentUpdateState.IsUpdateAvailable;

    public bool CanDownloadOrViewRelease =>
        IsUpdateAvailable &&
        _externalLauncherService is not null &&
        (CurrentUpdateState.DownloadUri is not null || CurrentUpdateState.ReleasePageUri is not null);

    public bool CanViewReleaseNotes =>
        _externalLauncherService is not null &&
        CurrentUpdateState.ReleasePageUri is not null;

    public string UpdateInstalledVersionText => $"Installed v{AppVersion}";

    public string UpdateStatusBadgeText => CurrentUpdateState.Status switch
    {
        AppUpdateStatus.Checking => "Checking...",
        AppUpdateStatus.UpdateAvailable => $"v{CurrentUpdateState.LatestVersion} Ready",
        AppUpdateStatus.UpToDate => "Up to Date",
        AppUpdateStatus.OfflineOrError => "Offline",
        _ => $"v{AppVersion}"
    };

    public SemanticTone UpdateStatusTone => CurrentUpdateState.Status switch
    {
        AppUpdateStatus.UpdateAvailable => SemanticTone.Success,
        AppUpdateStatus.Checking => SemanticTone.Accent,
        AppUpdateStatus.OfflineOrError => SemanticTone.Warning,
        AppUpdateStatus.UpToDate => SemanticTone.Success,
        _ => SemanticTone.Primary
    };

    public string UpdateStatusMessage => CurrentUpdateState.StatusMessage;

    public string UpdateReleaseHeadline => CurrentUpdateState.ReleaseTitle
        ?? $"CampusMate v{CurrentUpdateState.LatestVersion ?? AppVersion}";

    public string UpdateReleaseNotesSummary => CurrentUpdateState.ReleaseNotesSummary
        ?? "See GitHub Releases for changelog highlights and installer downloads.";

    public string UpdateDownloadButtonLabel => string.IsNullOrWhiteSpace(CurrentUpdateState.DownloadAssetName)
        ? "Download Update"
        : $"Download {CurrentUpdateState.DownloadAssetName}";

    public string UpdateLastCheckedText => CurrentUpdateState.CheckedAtUtc is { } checkedAt
        ? $"Last checked {checkedAt.ToLocalTime():MMM d, yyyy · h:mm tt}"
        : "Not checked in this session yet";

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Bound as instance property in Avalonia XAML DataContext.")]
    public string UpdatePreserveDataNote => OperatingSystem.IsMacOS()
        ? "Replacing CampusMate in /Applications preserves your local student accounts, courses, notes, and schedules safely inside campusmate.db."
        : OperatingSystem.IsWindows()
            ? "Upgrading with the Windows installer or replacing CampusMate.exe preserves your local student accounts, courses, notes, and schedules safely inside campusmate.db."
            : "Replacing the CampusMate binary preserves your local student accounts, courses, notes, and schedules safely inside campusmate.db.";

    private AppUpdateCheckResult CurrentUpdateState =>
        _appUpdateService?.CurrentState ?? new AppUpdateCheckResult(
            Status: AppUpdateStatus.NotChecked,
            CurrentVersion: AppVersion,
            LatestVersion: null,
            ReleaseTitle: null,
            ReleaseNotesSummary: null,
            ReleasePageUri: new Uri(AppUpdateService.ReleasesFallbackWebUrl),
            DownloadUri: new Uri(AppUpdateService.ReleasesFallbackWebUrl),
            DownloadAssetName: null,
            CheckedAtUtc: null,
            StatusMessage: "Automatic update check runs on launch.");

    public IReadOnlyList<ThemeOptionViewModel> ColorThemeOptions { get; }
    public string ActiveColorThemeName => _themeService.CurrentThemeDefinition.Name;
    public string ActiveColorThemeSeriesCode => _themeService.CurrentThemeDefinition.SeriesCode;
    public string ActiveColorThemeTagline => _themeService.CurrentThemeDefinition.Tagline;
    public IBrush ActivePrimarySwatchBrush =>
        ColorThemeOptions.FirstOrDefault(x => x.Id == _themeService.CurrentColorTheme)?.PrimarySwatchBrush
        ?? Brushes.Black;

    public AppThemeMode CurrentThemeMode => _themeService.CurrentTheme;
    public bool IsLightTheme => !_themeService.IsDarkTheme;
    public bool IsDarkTheme => _themeService.IsDarkTheme;
    public string ActiveThemeLabel => _themeService.CurrentTheme switch
    {
        AppThemeMode.System => $"System · {ActiveColorThemeName} {(IsDarkTheme ? "Dark" : "Light")}{(IsGlassEnabled ? " · Glass" : string.Empty)}",
        AppThemeMode.Dark => $"{ActiveColorThemeName} · Dark{(IsGlassEnabled ? " · Glass" : string.Empty)}",
        _ => $"{ActiveColorThemeName} · Light{(IsGlassEnabled ? " · Glass" : string.Empty)}"
    };

    public IReadOnlyList<GlassPresetOptionViewModel> GlassPresetOptions { get; }
    public IReadOnlyList<GlassBackdropOptionViewModel> GlassBackdropOptions { get; }

    public bool IsGlassEnabled
    {
        get => _themeService.CurrentGlassSettings.IsEnabled;
        set
        {
            if (_themeService.CurrentGlassSettings.IsEnabled == value)
            {
                return;
            }

            _themeService.SetGlassEnabled(value);
            ShowSuccess(value
                ? "Glassmorphism Theme enabled — adjust Blur & Transparency below."
                : "Switched back to crisp Solid surface mode.");
        }
    }

    public double GlassBlurRadius
    {
        get => _themeService.CurrentGlassSettings.BlurRadius;
        set
        {
            var clamped = Math.Round(Math.Clamp(value, GlassThemeSettings.MinBlurRadius, GlassThemeSettings.MaxBlurRadius), 1);
            if (Math.Abs(_themeService.CurrentGlassSettings.BlurRadius - clamped) < 0.05)
            {
                return;
            }

            _themeService.SetGlassSettings(_themeService.CurrentGlassSettings with { BlurRadius = clamped });
        }
    }

    public double GlassSurfaceOpacityPercent
    {
        get => Math.Round(_themeService.CurrentGlassSettings.SurfaceOpacity * 100.0, 0);
        set
        {
            var opacity = Math.Clamp(value / 100.0, GlassThemeSettings.MinSurfaceOpacity, GlassThemeSettings.MaxSurfaceOpacity);
            if (Math.Abs(_themeService.CurrentGlassSettings.SurfaceOpacity - opacity) < 0.005)
            {
                return;
            }

            _themeService.SetGlassSettings(_themeService.CurrentGlassSettings with { SurfaceOpacity = opacity });
        }
    }

    public double GlassTransparencyPercent
    {
        get => Math.Round((1.0 - _themeService.CurrentGlassSettings.SurfaceOpacity) * 100.0, 0);
        set
        {
            var clearPct = Math.Clamp(value, 12.0, 85.0);
            var opacity = Math.Round(Math.Clamp((100.0 - clearPct) / 100.0, GlassThemeSettings.MinSurfaceOpacity, GlassThemeSettings.MaxSurfaceOpacity), 3);
            if (Math.Abs(_themeService.CurrentGlassSettings.SurfaceOpacity - opacity) < 0.005)
            {
                return;
            }

            _themeService.SetGlassSettings(_themeService.CurrentGlassSettings with { SurfaceOpacity = opacity });
        }
    }

    public double GlassBackdropClarityPercent
    {
        get => Math.Round(_themeService.CurrentGlassSettings.BackdropClarity * 100.0, 0);
        set
        {
            var clarity = Math.Clamp(value / 100.0, GlassThemeSettings.MinBackdropClarity, GlassThemeSettings.MaxBackdropClarity);
            if (Math.Abs(_themeService.CurrentGlassSettings.BackdropClarity - clarity) < 0.01)
            {
                return;
            }

            _themeService.SetGlassSettings(_themeService.CurrentGlassSettings with { BackdropClarity = clarity });
        }
    }

    public bool GlassProtectReadability
    {
        get => _themeService.CurrentGlassSettings.ProtectReadability;
        set
        {
            if (_themeService.CurrentGlassSettings.ProtectReadability == value)
            {
                return;
            }

            _themeService.SetGlassSettings(_themeService.CurrentGlassSettings with { ProtectReadability = value });
        }
    }

    public bool UsesNativeOsAcrylic => _themeService.CurrentGlassSettings.UsesNativeWindowAcrylic;
    public bool UsesOsDesktopBackdrop => _themeService.CurrentGlassSettings.UsesOsDesktopBackdrop;
    public bool HasPreviewBitmap => !UsesOsDesktopBackdrop && GlassActivePreviewBitmap is not null;
    public bool IsGlassBlurAdjustable => _themeService.CurrentGlassSettings.SupportsAdjustableBlur;
    public bool CanBrowseCustomWallpaper => _wallpaperImagePicker is not null && !IsBusy;
    public bool HasCustomWallpaper =>
        !string.IsNullOrWhiteSpace(_themeService.CurrentGlassSettings.CustomWallpaperPath) &&
        File.Exists(_themeService.CurrentGlassSettings.CustomWallpaperPath);

    public string OsDesktopNoticeText => _themeService.CurrentGlassSettings.UsesNativeWindowClear
        ? "OS Desktop Clear lets your macOS / Windows wallpaper & apps shine right through CampusMate. Click 'Fill Screen' to go full-size on your desktop cleanly (macOS green-button Fullscreen uses a separate black Space)."
        : "OS Desktop Frost uses native macOS / Windows blurred window vibrancy (Acrylic / HUD). Click 'Fill Screen' for big-screen desktop vibrancy without entering macOS's black Fullscreen Space.";

    public string CustomWallpaperLabel => HasCustomWallpaper
        ? Path.GetFileName(_themeService.CurrentGlassSettings.CustomWallpaperPath!)
        : "No custom image selected";

    public string GlassBlurLabel => UsesOsDesktopBackdrop
        ? "OS Native"
        : $"{_themeService.CurrentGlassSettings.BlurRadius:0.#} px";

    public string GlassClearPercentLabel
    {
        get
        {
            var tintPct = (int)Math.Round(_themeService.CurrentGlassSettings.SurfaceOpacity * 100.0);
            var clearPct = 100 - tintPct;
            return $"{clearPct}% Clear";
        }
    }

    public string GlassTransparencyLabel
    {
        get
        {
            var tintPct = (int)Math.Round(_themeService.CurrentGlassSettings.SurfaceOpacity * 100.0);
            var clearPct = 100 - tintPct;
            return $"{clearPct}% Clear · {tintPct}% Frost";
        }
    }

    public string GlassClarityLabel => $"{(int)Math.Round(_themeService.CurrentGlassSettings.BackdropClarity * 100.0)}% Clarity";

    public IBrush GlassActivePreviewBrush =>
        GlassBackdropDefinition.Get(_themeService.CurrentGlassSettings.BackdropKind).BuildPreviewBrush(IsDarkTheme);

    public WriteableBitmap? GlassActivePreviewBitmap
    {
        get
        {
            var settings = _themeService.CurrentGlassSettings;
            if (settings.UsesOsDesktopBackdrop)
            {
                return null;
            }

            var previewSettings = settings with { IsEnabled = true };
            var key = GlassBackdropRenderer.BuildKey(
                previewSettings,
                _themeService.CurrentThemeDefinition,
                IsDarkTheme,
                320,
                76);
            if (_glassPreviewKey == key && _glassPreviewBitmap is not null)
            {
                return _glassPreviewBitmap;
            }

            if (_glassPreviewBitmap is null)
            {
                try
                {
                    var initial = GlassBackdropRenderer.RenderWriteableBitmap(key);
                    _glassPreviewBitmap = initial;
                    _glassPreviewKey = key;
                    return _glassPreviewBitmap;
                }
                catch
                {
                    return null;
                }
            }

            ScheduleGlassPreviewRefresh(key);
            return _glassPreviewBitmap;
        }
    }

    private void ScheduleGlassPreviewRefresh(GlassBackdropRenderer.RenderKey key)
    {
        if (_cleanedUp)
        {
            return;
        }

        _previewRenderCts?.Cancel();
        _previewRenderCts?.Dispose();
        _previewRenderCts = new CancellationTokenSource();
        var token = _previewRenderCts.Token;
        var generation = Interlocked.Increment(ref _previewGeneration);

        _ = Task.Run(() =>
        {
            if (token.IsCancellationRequested)
            {
                return;
            }

            try
            {
                var rendered = GlassBackdropRenderer.RenderWriteableBitmap(key);
                if (token.IsCancellationRequested)
                {
                    rendered.Dispose();
                    return;
                }

                Dispatcher.UIThread.Post(() =>
                {
                    if (_cleanedUp || generation != _previewGeneration)
                    {
                        rendered.Dispose();
                        return;
                    }

                    _glassPreviewBitmap?.Dispose();
                    _glassPreviewBitmap = rendered;
                    _glassPreviewKey = key;
                    OnPropertyChanged(nameof(GlassActivePreviewBitmap));
                    OnPropertyChanged(nameof(HasPreviewBitmap));
                }, DispatcherPriority.Background);
            }
            catch
            {
                // Keep existing preview bitmap on transient background cancellation/IO errors.
            }
        }, token);
    }

    public IBrush GlassPreviewCardBrush
    {
        get
        {
            var alpha = (byte)Math.Clamp(Math.Round(_themeService.CurrentGlassSettings.SurfaceOpacity * 255.0), 38, 226);
            var baseRgb = IsDarkTheme ? Color.Parse("#182032") : Colors.White;
            return new SolidColorBrush(Color.FromArgb(alpha, baseRgb.R, baseRgb.G, baseRgb.B));
        }
    }

    public double GlassPreviewBlurRadius => UsesOsDesktopBackdrop
        ? 0.0
        : Math.Round(_themeService.CurrentGlassSettings.BlurRadius * 0.45, 1);

    private void ApplyGlassPreset(GlassPresetKind preset)
    {
        _themeService.ApplyGlassPreset(preset);
        var label = GlassPresetDefinition.All.FirstOrDefault(p => p.Kind == preset)?.Name ?? preset.ToString();
        ShowSuccess($"Applied {label} Glass calibration.");
    }

    private void SelectGlassBackdrop(GlassBackdropKind kind)
    {
        if (_themeService.CurrentGlassSettings.IsEnabled &&
            _themeService.CurrentGlassSettings.BackdropKind == kind)
        {
            return;
        }

        if (kind == GlassBackdropKind.CustomImage && !HasCustomWallpaper)
        {
            if (_wallpaperImagePicker is not null)
            {
                _ = BrowseCustomWallpaperAsync();
            }
            else
            {
                ShowError("Choose a custom image first to activate Custom Photo backdrop.");
            }
            return;
        }

        _themeService.SetGlassSettings(_themeService.CurrentGlassSettings with
        {
            IsEnabled = true,
            BackdropKind = kind
        });
        var label = GlassBackdropDefinition.Get(kind).Name;
        ShowSuccess($"Activated {label} Glass backdrop.");
    }

    private async Task BrowseCustomWallpaperAsync()
    {
        if (IsBusy || _wallpaperImagePicker is null)
        {
            return;
        }

        var result = await _wallpaperImagePicker.PickWallpaperImageAsync().ConfigureAwait(true);
        if (result is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(result.ErrorMessage) || string.IsNullOrWhiteSpace(result.StoredFilePath))
        {
            ShowError(result.ErrorMessage ?? "Could not load selected wallpaper.");
            return;
        }

        _themeService.SetGlassSettings(_themeService.CurrentGlassSettings with
        {
            IsEnabled = true,
            BackdropKind = GlassBackdropKind.CustomImage,
            CustomWallpaperPath = result.StoredFilePath
        });
        ShowSuccess($"Loaded custom Glass wallpaper \"{result.SourceFileName ?? "wallpaper"}\".");
    }

    private void ClearCustomWallpaper()
    {
        var previousPath = _themeService.CurrentGlassSettings.CustomWallpaperPath;
        var nextKind = _themeService.CurrentGlassSettings.BackdropKind == GlassBackdropKind.CustomImage
            ? GlassBackdropKind.AuroraPrism
            : _themeService.CurrentGlassSettings.BackdropKind;

        _themeService.SetGlassSettings(_themeService.CurrentGlassSettings with
        {
            BackdropKind = nextKind,
            CustomWallpaperPath = null
        });

        if (!string.IsNullOrWhiteSpace(previousPath) && File.Exists(previousPath))
        {
            try
            {
                File.Delete(previousPath);
            }
            catch
            {
                // Ignore best-effort cleanup if still locked briefly by OS.
            }
        }

        ShowSuccess("Removed custom Glass wallpaper.");
    }

    private void ResetGlassDefaults()
    {
        _themeService.SetGlassSettings(GlassThemeSettings.Default with { IsEnabled = IsGlassEnabled });
        ShowSuccess("Reset Glass blur, transparency, and clarity to balanced studio defaults.");
    }

    private void SelectColorTheme(AppColorTheme colorTheme)
    {
        _themeService.SetColorTheme(colorTheme);
        var definition = _themeService.CurrentThemeDefinition;
        ShowSuccess($"Applied {definition.Name} theme (Series {definition.SeriesCode}).");
    }

    public void OpenPasswordForm()
    {
        if (!CanOpenPasswordForm || IsBusy)
        {
            return;
        }

        ClearPasswordInputsAndErrors();
        FeedbackMessage = null;
        IsPasswordFormOpen = true;
    }

    public void CancelPasswordForm()
    {
        ClearPasswordInputsAndErrors();
        IsPasswordFormOpen = false;
    }

    public async Task<bool> SubmitChangePasswordAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        ClearPasswordErrors();

        if (_authService.CurrentStudent is not { } currentStudent)
        {
            ShowError("Sign in with an active student profile before changing your password.");
            return false;
        }

        var clientErrors = new Dictionary<string, string>(
            AcademicValidators.ValidatePasswordPair(
                NewPasswordInput,
                ConfirmNewPasswordInput,
                "NewPassword",
                "ConfirmNewPassword"),
            StringComparer.Ordinal);

        if (string.IsNullOrEmpty(CurrentPasswordInput))
        {
            clientErrors["CurrentPassword"] = "Current password is required.";
        }

        if (clientErrors.Count > 0)
        {
            ApplyPasswordFieldErrors(clientErrors);
            ShowError("Please review the highlighted password fields.");
            return false;
        }

        IsBusy = true;
        try
        {
            await _authService.ChangePasswordAsync(
                currentStudent.Id,
                CurrentPasswordInput,
                NewPasswordInput,
                ConfirmNewPasswordInput,
                cancellationToken);

            ClearPasswordInputsAndErrors();
            IsPasswordFormOpen = false;
            ShowSuccess("Account password updated safely using salted PBKDF2-SHA256.");
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (InputValidationException ex)
        {
            ApplyPasswordFieldErrors(ex.FieldErrors);
            ShowError(ex.UserMessage);
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void OpenRecoveryForm()
    {
        if (!CanOpenPasswordForm || IsBusy)
        {
            return;
        }

        ClearPasswordInputsAndErrors();
        IsPasswordFormOpen = false;
        IsRecoveryFormOpen = true;
    }

    public void CancelRecoveryForm()
    {
        ClearPasswordInputsAndErrors();
        IsRecoveryFormOpen = false;
    }

    public async Task<string?> RegenerateRecoveryKeyAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return null;
        }

        if (_authService.CurrentStudent is not { } currentStudent)
        {
            ShowError("Sign in with an active student profile before generating a recovery key.");
            return null;
        }

        ClearPasswordErrors();
        if (string.IsNullOrEmpty(CurrentPasswordInput))
        {
            CurrentPasswordError = "Current password is required to generate a recovery key.";
            ShowError("Enter your current password to rotate the offline Recovery Key.");
            return null;
        }

        IsBusy = true;
        try
        {
            var newKey = await _authService.RegenerateRecoveryKeyAsync(
                currentStudent.Id,
                CurrentPasswordInput,
                cancellationToken);

            ClearPasswordInputsAndErrors();
            IsRecoveryFormOpen = false;
            GeneratedRecoveryKey = newKey;
            ShowSuccess("New 24-character offline Recovery Key generated. Save it in a safe place.");
            return newKey;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (InputValidationException ex)
        {
            ApplyPasswordFieldErrors(ex.FieldErrors);
            ShowError(ex.UserMessage);
            return null;
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> ExportBackupInteractiveAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        if (_databaseFilePicker is null)
        {
            ShowError("File save dialog is unavailable right now.");
            return false;
        }

        var suggestedName = $"campusmate-backup-{DateTime.Now:yyyyMMdd}.db";
        var pickedPath = await _databaseFilePicker.PickExportBackupPathAsync(suggestedName, cancellationToken);
        if (string.IsNullOrWhiteSpace(pickedPath))
        {
            return false;
        }

        return await ExportBackupToPathAsync(pickedPath, cancellationToken);
    }

    public async Task<bool> ExportBackupToPathAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;
        try
        {
            var summary = await _backupService.ExportBackupAsync(destinationPath, cancellationToken);
            var sizeKb = Math.Max(1L, summary.FileSizeBytes / 1024L);
            ShowSuccess($"Exported WAL-safe SQLite backup \"{Path.GetFileName(summary.FilePath)}\" ({sizeKb:N0} KB).");
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (InputValidationException ex)
        {
            ShowError(ex.UserMessage);
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task BrowseRestoreBackupAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        if (_databaseFilePicker is null)
        {
            ShowError("File open dialog is unavailable right now.");
            return;
        }

        var pickedPath = await _databaseFilePicker.PickRestoreBackupPathAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(pickedPath))
        {
            return;
        }

        RequestRestoreConfirmation(pickedPath);
    }

    public void RequestRestoreConfirmation(string sourceFilePath)
    {
        if (IsBusy || string.IsNullOrWhiteSpace(sourceFilePath))
        {
            return;
        }

        _pendingRestoreSourcePath = sourceFilePath;
        ConfirmRestoreCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(RestoreConfirmMessage));
        IsRestoreConfirmVisible = true;
    }

    public void CancelRestore()
    {
        _pendingRestoreSourcePath = null;
        ConfirmRestoreCommand.NotifyCanExecuteChanged();
        IsRestoreConfirmVisible = false;
    }

    public async Task<bool> ConfirmRestoreAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_pendingRestoreSourcePath))
        {
            return false;
        }

        return await RestoreBackupFromPathAsync(_pendingRestoreSourcePath, cancellationToken);
    }

    public async Task<bool> RestoreBackupFromPathAsync(string sourceFilePath, CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;
        try
        {
            await _backupService.RestoreBackupAsync(sourceFilePath, cancellationToken);
            _pendingRestoreSourcePath = null;
            IsRestoreConfirmVisible = false;
            RefreshDatabaseStatus();
            ShowSuccess("Backup restored and migrated safely. Sign in to unlock your restored workspace.");
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (InputValidationException ex)
        {
            _pendingRestoreSourcePath = null;
            IsRestoreConfirmVisible = false;
            ShowError(ex.UserMessage);
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            _pendingRestoreSourcePath = null;
            IsRestoreConfirmVisible = false;
            ShowError(ex.UserMessage);
            return false;
        }
        finally
        {
            ConfirmRestoreCommand.NotifyCanExecuteChanged();
            IsBusy = false;
        }
    }

    public void RefreshDatabaseStatus()
    {
        if (_databaseInitializer.LastStatus is { } status)
        {
            DatabaseStatus = status.StatusMessage;
            DatabaseStatusTone = status.IsConnected ? SemanticTone.Success : SemanticTone.Warning;
        }
        else if (!string.IsNullOrWhiteSpace(_databaseInitializer.LastErrorMessage))
        {
            DatabaseStatus = _databaseInitializer.LastErrorMessage;
            DatabaseStatusTone = SemanticTone.Danger;
        }
        else
        {
            DatabaseStatus = "Configured (SQLite)";
            DatabaseStatusTone = SemanticTone.Primary;
        }
    }

    public override void OnNavigatedFrom()
    {
        if (_cleanedUp)
        {
            return;
        }

        // Clear sensitive backing fields silently during navigation teardown so disposed listeners
        // or post-navigation observers do not receive extra PropertyChanged notifications.
        ClearPasswordSecretsSilently();

        var updateCts = Interlocked.Exchange(ref _updateCheckCts, null);
        updateCts?.Cancel();

        _previewRenderCts?.Cancel();
        _previewRenderCts?.Dispose();
        _previewRenderCts = null;

        _themeService.ThemeChanged -= OnThemeChanged;
        _themeService.GlassThemeChanged -= OnGlassThemeChanged;
        _authService.AuthStateChanged -= OnAuthStateChanged;
        _glassPreviewBitmap?.Dispose();
        _glassPreviewBitmap = null;
        _glassPreviewKey = null;
        if (_appUpdateService is not null)
        {
            _appUpdateService.UpdateStateChanged -= OnUpdateStateChanged;
            _appUpdateService.DownloadStateChanged -= OnDownloadStateChanged;
        }

        _cleanedUp = true;
    }

    public async Task CheckForUpdatesAsync(CancellationToken cancellationToken = default)
    {
        if (_appUpdateService is null || IsCheckingForUpdates || _cleanedUp)
        {
            return;
        }

        var updateCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _updateCheckCts, updateCts);
        previous?.Cancel();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(updateCts.Token, cancellationToken);
        IsCheckingForUpdates = true;
        try
        {
            var result = await _appUpdateService.CheckForUpdatesAsync(isUserInitiated: true, linkedCts.Token);
            if (_cleanedUp)
            {
                return;
            }

            if (result.Status == AppUpdateStatus.UpdateAvailable)
            {
                ShowSuccess($"CampusMate v{result.LatestVersion} is available to download.");
            }
            else if (result.Status == AppUpdateStatus.UpToDate)
            {
                ShowSuccess(result.StatusMessage);
            }
            else if (result.Status == AppUpdateStatus.OfflineOrError)
            {
                ShowError(result.StatusMessage);
            }
        }
        catch (OperationCanceledException)
        {
            // Ignore explicit cancellation during navigation or shutdown.
        }
        finally
        {
            Interlocked.CompareExchange(ref _updateCheckCts, null, updateCts);
            IsCheckingForUpdates = false;
            updateCts.Dispose();
        }
    }

    public Task DownloadUpdateAsync()
    {
        var targetUri = CurrentUpdateState.DownloadUri ?? CurrentUpdateState.ReleasePageUri;
        return OpenReleaseDestinationAsync(
            targetUri,
            "Opened the GitHub update download in your browser.",
            "Could not open the GitHub download link in your browser.");
    }

    public Task OpenReleaseNotesAsync()
    {
        var targetUri = CurrentUpdateState.ReleasePageUri ?? CurrentUpdateState.DownloadUri;
        return OpenReleaseDestinationAsync(
            targetUri,
            "Opened CampusMate release notes in your browser.",
            "Could not open the GitHub Release page in your browser.");
    }

    public async Task<AppUpdateDownloadResult?> DownloadAndVerifyUpdateAsync(CancellationToken cancellationToken = default)
    {
        if (_appUpdateService is null || IsDownloadingUpdate || !IsUpdateAvailable)
        {
            return null;
        }

        IsDownloadingUpdate = true;
        UpdateDownloadProgress = 0.02;
        UpdateDownloadMessage = "Preparing SHA-256 verified release download...";

        try
        {
            var updatesDir = Path.Combine(
                Path.GetDirectoryName(DatabasePath) ?? Path.GetTempPath(),
                "Updates");
            var progress = new Progress<double>(fraction => UpdateDownloadProgress = fraction);
            var result = await _appUpdateService.DownloadAndVerifyUpdateAsync(updatesDir, progress, cancellationToken);

            UpdateDownloadProgress = result.ProgressFraction;
            UpdateDownloadMessage = result.StatusMessage;

            if (result.ChecksumVerified && !string.IsNullOrWhiteSpace(result.DownloadedFilePath))
            {
                _verifiedInstallerPath = result.DownloadedFilePath;
                OnPropertyChanged(nameof(HasVerifiedInstallerReady));
                OnPropertyChanged(nameof(VerifiedInstallerFileName));
                OpenVerifiedInstallerCommand.NotifyCanExecuteChanged();
                ShowSuccess(result.StatusMessage);
            }
            else
            {
                ShowError(result.StatusMessage);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            UpdateDownloadMessage = "Update download cancelled.";
            return null;
        }
        finally
        {
            IsDownloadingUpdate = false;
        }
    }

    public void OpenVerifiedInstallerFolder()
    {
        if (string.IsNullOrWhiteSpace(_verifiedInstallerPath) || !File.Exists(_verifiedInstallerPath))
        {
            return;
        }

        try
        {
            var directory = Path.GetDirectoryName(_verifiedInstallerPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = _verifiedInstallerPath,
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            ShowError($"Saved installer at \"{_verifiedInstallerPath}\" (could not launch: {ex.Message}).");
        }
    }

    public async Task<bool> ExportAcademicReportHtmlAsync(CancellationToken cancellationToken = default)
    {
        if (_dataExportService is null || _courseService is null || IsBusy)
        {
            return false;
        }

        IsBusy = true;
        try
        {
            var (courses, termGpa, _) = await _courseService.GetCourseGradebookAsync(cancellationToken: cancellationToken);
            var schedules = _routineService is not null
                ? await _routineService.GetAllSchedulesAsync(cancellationToken)
                : Array.Empty<ClassScheduleItem>();
            var assignments = _assignmentService is not null
                ? (await _assignmentService.GetAssignmentOverviewAsync(cancellationToken: cancellationToken)).AllItems
                : Array.Empty<AssignmentListItem>();
            var exams = _examService is not null
                ? (await _examService.GetExamOverviewAsync(cancellationToken: cancellationToken)).AllItems
                : Array.Empty<ExamListItem>();
            var activeSem = _semesterService is not null
                ? (_semesterService.ActiveWorkspaceSemesterId is { } activeSemId
                    ? await _semesterService.GetSemesterByIdAsync(activeSemId, cancellationToken)
                    : await _semesterService.GetCurrentSemesterAsync(cancellationToken))
                : null;

            var html = _dataExportService.BuildAcademicReportHtml(
                _authService.CurrentStudent,
                activeSem,
                termGpa,
                courses,
                schedules,
                assignments,
                exams);

            var saved = await _dataExportService.ExportTextWithPickerAsync(
                $"campusmate-summary-{DateTime.Now:yyyyMMdd}.html",
                "Export Printable Academic Report (.html)",
                "html",
                "HTML Academic Report",
                html,
                cancellationToken);
            if (saved)
            {
                ShowSuccess("Exported printable Academic Summary report (.html).");
            }

            return saved;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to export academic report: {ex.Message}");
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> ExportAcademicIcsAsync(CancellationToken cancellationToken = default)
    {
        if (_dataExportService is null || _routineService is null || IsBusy)
        {
            return false;
        }

        IsBusy = true;
        try
        {
            var schedules = await _routineService.GetAllSchedulesAsync(cancellationToken);
            var assignments = _assignmentService is not null
                ? (await _assignmentService.GetAssignmentOverviewAsync(cancellationToken: cancellationToken)).AllItems
                : null;
            var exams = _examService is not null
                ? (await _examService.GetExamOverviewAsync(cancellationToken: cancellationToken)).AllItems
                : null;

            var ics = IcsCalendarSerializer.SerializeAcademicCalendar(schedules, assignments, exams);
            var saved = await _dataExportService.ExportTextWithPickerAsync(
                $"campusmate-calendar-{DateTime.Now:yyyyMMdd}.ics",
                "Export Academic Calendar (.ics)",
                "ics",
                "iCalendar File",
                ics,
                cancellationToken);
            if (saved)
            {
                ShowSuccess("Exported class routine & deadlines to iCalendar (.ics).");
            }

            return saved;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to export calendar (.ics): {ex.Message}");
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> ExportEncryptedVaultAsync(
        string? destinationPath = null,
        CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        if (_vaultService is null)
        {
            ShowError("Encrypted vault service is unavailable.");
            return false;
        }

        var passphrase = VaultPassphraseInput;
        if (string.IsNullOrWhiteSpace(passphrase) || passphrase.Trim().Length < 8)
        {
            ShowError("Enter an encryption passphrase of at least 8 characters before exporting.");
            return false;
        }

        var targetPath = destinationPath;
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            if (_dataExportService is null)
            {
                ShowError("File save dialog is unavailable right now.");
                return false;
            }

            targetPath = await _dataExportService.PickSaveFilePathAsync(
                $"campusmate-vault-{DateTime.Now:yyyyMMdd}.cmvault",
                "Export AES-256-GCM Encrypted Vault (.cmvault)",
                "cmvault",
                "CampusMate Encrypted Vault",
                cancellationToken);
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                return false;
            }
        }

        IsBusy = true;
        try
        {
            var summary = await _vaultService.ExportEncryptedVaultAsync(targetPath, passphrase, cancellationToken);
            VaultPassphraseInput = string.Empty;
            var sizeKb = Math.Max(1L, summary.EncryptedBytes / 1024L);
            ShowSuccess($"Exported AES-256-GCM encrypted vault \"{Path.GetFileName(summary.FilePath)}\" ({sizeKb:N0} KB).");
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex) when (ex is InputValidationException or DatabaseOperationException)
        {
            ShowError(ex is InputValidationException iv ? iv.UserMessage : ((DatabaseOperationException)ex).UserMessage);
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            ShowError($"Unable to write encrypted vault file: {ex.Message}");
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> ImportEncryptedVaultAsync(
        string? sourcePath = null,
        CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        if (_vaultService is null)
        {
            ShowError("Encrypted vault service is unavailable.");
            return false;
        }

        var passphrase = VaultPassphraseInput;
        if (string.IsNullOrWhiteSpace(passphrase))
        {
            ShowError("Enter your vault passphrase before importing.");
            return false;
        }

        var targetPath = sourcePath;
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            if (_dataExportService is null)
            {
                ShowError("File open dialog is unavailable right now.");
                return false;
            }

            targetPath = await _dataExportService.PickOpenFilePathAsync(
                "Restore AES-256-GCM Encrypted Vault (.cmvault)",
                "cmvault",
                "CampusMate Encrypted Vault",
                cancellationToken);
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                return false;
            }
        }

        IsBusy = true;
        try
        {
            var summary = await _vaultService.ImportEncryptedVaultAsync(targetPath, passphrase, cancellationToken);
            VaultPassphraseInput = string.Empty;
            RefreshDatabaseStatus();
            ShowSuccess($"Decrypted & restored encrypted vault ({summary.TableCount} tables verified). Please re-verify or sign in if accounts changed.");
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex) when (ex is InputValidationException or DatabaseOperationException)
        {
            ShowError(ex is InputValidationException iv ? iv.UserMessage : ((DatabaseOperationException)ex).UserMessage);
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            ShowError($"Unable to restore encrypted vault file: {ex.Message}");
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<VaultSyncMergeSummary?> MergeEncryptedVaultAsync(
        string? sourcePath = null,
        CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return null;
        }

        if (_vaultService is null)
        {
            ShowError("Encrypted vault service is unavailable.");
            return null;
        }

        var passphrase = VaultPassphraseInput;
        if (string.IsNullOrWhiteSpace(passphrase))
        {
            ShowError("Enter your vault passphrase before syncing.");
            return null;
        }

        var targetPath = sourcePath;
        if (string.IsNullOrWhiteSpace(targetPath))
        {
            if (_dataExportService is null)
            {
                ShowError("File open dialog is unavailable right now.");
                return null;
            }

            targetPath = await _dataExportService.PickOpenFilePathAsync(
                "Merge Sync Encrypted Vault (.cmvault)",
                "cmvault",
                "CampusMate Encrypted Vault",
                cancellationToken);
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                return null;
            }
        }

        IsBusy = true;
        try
        {
            var summary = await _vaultService.MergeEncryptedVaultAsync(targetPath, passphrase, cancellationToken);
            VaultPassphraseInput = string.Empty;
            var deletedPart = summary.DeletedByTombstoneCount > 0
                ? $", {summary.DeletedByTombstoneCount} removed by tombstone"
                : string.Empty;
            ShowSuccess($"E2EE Sync merged cleanly: +{summary.InsertedCount} new, {summary.UpdatedCount} updated ({summary.SkippedNewerLocalCount} kept newer local{deletedPart}).");
            return summary;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex) when (ex is InputValidationException or DatabaseOperationException)
        {
            ShowError(ex is InputValidationException iv ? iv.UserMessage : ((DatabaseOperationException)ex).UserMessage);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            ShowError($"Unable to merge encrypted vault file: {ex.Message}");
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<DatabaseMaintenanceSummary?> CompactDatabaseAsync(CancellationToken cancellationToken = default)
    {
        if (_databaseService is null || IsBusy)
        {
            return null;
        }

        IsBusy = true;
        try
        {
            var maintenance = await _databaseService.CompactAndOptimizeAsync(cancellationToken);
            var kbReclaimed = maintenance.BytesReclaimed / 1024.0;
            ShowSuccess(
                $"Database compacted & optimized ({kbReclaimed:0.#} KB reclaimed, {maintenance.PrunedTombstoneCount} expired tombstone(s) pruned).");
            return maintenance;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> ExportDiagnosticsAsync(CancellationToken cancellationToken = default)
    {
        if (_databaseService is null || _dataExportService is null || IsBusy)
        {
            return false;
        }

        IsBusy = true;
        try
        {
            var report = await _databaseService.BuildDiagnosticsReportAsync(_appVersion, cancellationToken);
            var saved = await _dataExportService.ExportTextWithPickerAsync(
                $"campusmate-diagnostics-v{_appVersion}-{DateTime.Now:yyyyMMdd}.txt",
                "Export Non-PII Support Diagnostics",
                "txt",
                "Text Report",
                report,
                cancellationToken);
            if (saved)
            {
                ShowSuccess("Saved non-PII system & SQLite diagnostics report.");
            }

            return saved;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            ShowError($"Unable to export diagnostics file: {ex.Message}");
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> SaveAiSettingsAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        var trimmedEndpoint = (AiEndpointUrlInput ?? string.Empty).Trim();
        var trimmedModel = (AiModelNameInput ?? string.Empty).Trim();
        if (!Uri.TryCreate(trimmedEndpoint, UriKind.Absolute, out var parsedEndpoint) ||
            !AiStudyAssistantService.IsSafeAiEndpointUri(parsedEndpoint))
        {
            ShowError("Endpoint must be HTTPS or local HTTP loopback (localhost / 127.0.0.1).");
            return false;
        }

        if (string.IsNullOrWhiteSpace(trimmedModel))
        {
            ShowError("Enter a valid model name (e.g. llama3.2 or gpt-4o-mini).");
            return false;
        }

        IsBusy = true;
        try
        {
            _preferencesService?.SaveAiAssistantEnabled(AiAssistantEnabled);
            _preferencesService?.SaveAiEndpointUrl(trimmedEndpoint);
            _preferencesService?.SaveAiModelName(trimmedModel);
            AiEndpointUrlInput = trimmedEndpoint;
            AiModelNameInput = trimmedModel;

            if (!string.IsNullOrWhiteSpace(AiApiKeyInput))
            {
                if (_credentialStore is null)
                {
                    ShowError("Encrypted credential keystore is unavailable.");
                    return false;
                }

                await _credentialStore.SaveSecretAsync(
                    AiStudyAssistantService.ApiKeySecretName,
                    AiApiKeyInput.Trim(),
                    cancellationToken);
                AiApiKeyInput = string.Empty;
                HasSavedAiApiKey = true;
            }

            ShowSuccess("Saved AI endpoint settings" + (HasSavedAiApiKey ? " and encrypted BYOK key locally." : "."));
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Unable to save AI settings: {ex.Message}");
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task ClearAiApiKeyAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy || _credentialStore is null)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await _credentialStore.DeleteSecretAsync(AiStudyAssistantService.ApiKeySecretName, cancellationToken);
            AiApiKeyInput = string.Empty;
            HasSavedAiApiKey = false;
            ShowSuccess("Cleared stored BYOK API key from the encrypted local keystore.");
        }
        catch (OperationCanceledException)
        {
            // Cancelled cleanly during shutdown/navigation.
        }
        catch (Exception ex)
        {
            ShowError($"Unable to clear stored AI key: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void CreateWorkspaceProfile()
    {
        if (_profileService is null || IsBusy)
        {
            return;
        }

        var name = (NewProfileNameInput ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            ShowError("Enter a profile display name before creating a workspace.");
            return;
        }

        try
        {
            var entry = _profileService.CreateProfile(name);
            NewProfileNameInput = string.Empty;
            RefreshWorkspaceProfiles();
            SelectedWorkspaceProfile = WorkspaceProfiles.FirstOrDefault(p => p.Id == entry.Id) ?? SelectedWorkspaceProfile;
            ShowSuccess($"Created workspace profile \"{entry.DisplayName}\". Select it and click Activate to switch.");
        }
        catch (InputValidationException ex)
        {
            ShowError(ex.UserMessage);
        }
    }

    public void ActivateWorkspaceProfile()
    {
        if (_profileService is null || SelectedWorkspaceProfile is null || IsBusy)
        {
            return;
        }

        if (_profileService.SetActiveProfile(SelectedWorkspaceProfile.Id))
        {
            var activatedName = SelectedWorkspaceProfile.DisplayName;
            RefreshWorkspaceProfiles();
            ShowSuccess($"Active workspace set to \"{activatedName}\". Restart CampusMate to open its isolated database.");
        }
        else
        {
            ShowError("Could not activate the selected workspace profile.");
        }
    }

    private void RefreshWorkspaceProfiles()
    {
        WorkspaceProfiles.Clear();
        if (_profileService is null)
        {
            ActiveWorkspaceLabel = "Default Workspace";
            return;
        }

        var list = _profileService.GetProfiles();
        foreach (var profile in list)
        {
            WorkspaceProfiles.Add(profile);
        }

        var active = list.FirstOrDefault(p => p.IsActive) ?? (list.Count > 0 ? list[0] : null);
        SelectedWorkspaceProfile = active;
        ActiveWorkspaceLabel = active is null ? "Default Workspace" : $"{active.DisplayName} ({active.RelativeDatabasePath})";
    }

    private async Task RefreshAiKeyStatusAsync()
    {
        if (_credentialStore is null || _cleanedUp)
        {
            return;
        }

        try
        {
            var existing = await _credentialStore.LoadSecretAsync(AiStudyAssistantService.ApiKeySecretName);
            if (!_cleanedUp)
            {
                HasSavedAiApiKey = !string.IsNullOrWhiteSpace(existing);
            }
        }
        catch
        {
            // Keep UI responsive if keystore isn't initialized yet.
        }
    }

    private void OnDownloadStateChanged(AppUpdateDownloadResult state)
    {
        if (_cleanedUp)
        {
            return;
        }

        UpdateDownloadProgress = state.ProgressFraction;
        UpdateDownloadMessage = state.StatusMessage;
    }

    private async Task OpenReleaseDestinationAsync(Uri? uri, string successMessage, string errorMessage)
    {
        if (uri is null || _externalLauncherService is null)
        {
            ShowError(errorMessage);
            return;
        }

        var opened = await _externalLauncherService.OpenTrustedReleaseUriAsync(uri);
        if (opened)
        {
            ShowSuccess(successMessage);
        }
        else
        {
            ShowError(errorMessage);
        }
    }

    private void ClearPasswordSecretsSilently()
    {
        _currentPasswordInput = string.Empty;
        _newPasswordInput = string.Empty;
        _confirmNewPasswordInput = string.Empty;
        _vaultPassphraseInput = string.Empty;
        _aiApiKeyInput = string.Empty;
        _generatedRecoveryKey = null;
        _currentPasswordError = null;
        _newPasswordError = null;
        _confirmNewPasswordError = null;
    }

    private void ClearPasswordInputsAndErrors()
    {
        _currentPasswordInput = string.Empty;
        _newPasswordInput = string.Empty;
        _confirmNewPasswordInput = string.Empty;
        OnPropertyChanged(nameof(CurrentPasswordInput));
        OnPropertyChanged(nameof(NewPasswordInput));
        OnPropertyChanged(nameof(ConfirmNewPasswordInput));
        ClearPasswordErrors();
    }

    private void ClearPasswordErrors()
    {
        CurrentPasswordError = null;
        NewPasswordError = null;
        ConfirmNewPasswordError = null;
    }

    private void ApplyPasswordFieldErrors(IReadOnlyDictionary<string, string> errors)
    {
        CurrentPasswordError = errors.GetValueOrDefault("CurrentPassword");
        NewPasswordError = errors.GetValueOrDefault("NewPassword");
        ConfirmNewPasswordError = errors.GetValueOrDefault("ConfirmNewPassword");
    }

    private void ShowSuccess(string message)
    {
        FeedbackTone = SemanticTone.Success;
        FeedbackMessage = message;
    }

    private void ShowError(string message)
    {
        FeedbackTone = SemanticTone.Danger;
        FeedbackMessage = message;
    }

    private void OnThemeChanged(AppThemeMode _)
    {
        ThemeOptionViewModel.SyncSelection(ColorThemeOptions, _themeService.CurrentColorTheme);
        OnPropertyChanged(nameof(CurrentThemeMode));
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ActiveThemeLabel));
        OnPropertyChanged(nameof(ActiveColorThemeName));
        OnPropertyChanged(nameof(ActiveColorThemeSeriesCode));
        OnPropertyChanged(nameof(ActiveColorThemeTagline));
        OnPropertyChanged(nameof(ActivePrimarySwatchBrush));
        NotifyGlassPropertiesChanged();
    }

    private void OnGlassThemeChanged(GlassThemeSettings _) => NotifyGlassPropertiesChanged();

    private void NotifyGlassPropertiesChanged()
    {
        var glass = _themeService.CurrentGlassSettings;
        GlassPresetOptionViewModel.SyncSelection(GlassPresetOptions, glass.DetectMatchingPreset());
        GlassBackdropOptionViewModel.SyncAll(GlassBackdropOptions, glass.BackdropKind, IsDarkTheme);
        OnPropertyChanged(nameof(IsGlassEnabled));
        OnPropertyChanged(nameof(ActiveThemeLabel));
        OnPropertyChanged(nameof(GlassBlurRadius));
        OnPropertyChanged(nameof(GlassSurfaceOpacityPercent));
        OnPropertyChanged(nameof(GlassTransparencyPercent));
        OnPropertyChanged(nameof(GlassBackdropClarityPercent));
        OnPropertyChanged(nameof(GlassProtectReadability));
        OnPropertyChanged(nameof(UsesNativeOsAcrylic));
        OnPropertyChanged(nameof(UsesOsDesktopBackdrop));
        OnPropertyChanged(nameof(OsDesktopNoticeText));
        OnPropertyChanged(nameof(IsGlassBlurAdjustable));
        OnPropertyChanged(nameof(HasCustomWallpaper));
        OnPropertyChanged(nameof(CustomWallpaperLabel));
        OnPropertyChanged(nameof(GlassBlurLabel));
        OnPropertyChanged(nameof(GlassClearPercentLabel));
        OnPropertyChanged(nameof(GlassTransparencyLabel));
        OnPropertyChanged(nameof(GlassClarityLabel));
        OnPropertyChanged(nameof(GlassActivePreviewBrush));
        OnPropertyChanged(nameof(GlassActivePreviewBitmap));
        OnPropertyChanged(nameof(HasPreviewBitmap));
        OnPropertyChanged(nameof(GlassPreviewCardBrush));
        OnPropertyChanged(nameof(GlassPreviewBlurRadius));
        ClearCustomWallpaperCommand.NotifyCanExecuteChanged();
    }

    private void OnAuthStateChanged(Student? _)
    {
        OnPropertyChanged(nameof(AccountOwnerSummary));
        OnPropertyChanged(nameof(CanOpenPasswordForm));
        OpenPasswordFormCommand.NotifyCanExecuteChanged();
        OpenRecoveryFormCommand.NotifyCanExecuteChanged();
    }

    private void OnUpdateStateChanged(AppUpdateCheckResult _)
    {
        OnPropertyChanged(nameof(IsUpdateAvailable));
        OnPropertyChanged(nameof(CanDownloadOrViewRelease));
        OnPropertyChanged(nameof(CanViewReleaseNotes));
        OnPropertyChanged(nameof(UpdateStatusBadgeText));
        OnPropertyChanged(nameof(UpdateStatusTone));
        OnPropertyChanged(nameof(UpdateStatusMessage));
        OnPropertyChanged(nameof(UpdateReleaseHeadline));
        OnPropertyChanged(nameof(UpdateReleaseNotesSummary));
        OnPropertyChanged(nameof(UpdateDownloadButtonLabel));
        OnPropertyChanged(nameof(UpdateLastCheckedText));
        DownloadUpdateCommand.NotifyCanExecuteChanged();
        DownloadAndVerifyUpdateCommand.NotifyCanExecuteChanged();
        OpenReleaseNotesCommand.NotifyCanExecuteChanged();
    }
}
