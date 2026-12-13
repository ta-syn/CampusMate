using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// ViewModel driving CampusMate's offline Registration, Sign In (Login),
/// and legacy profile password setup screens cleanly with PBKDF2 validation.
/// </summary>
public sealed class AuthViewModel : BaseViewModel
{
    private readonly IAuthService _authService;
    private readonly IThemeService _themeService;
    private readonly IAppInfoService _appInfoService;
    private readonly IAppPreferencesService? _preferencesService;

    private AuthMode _mode = AuthMode.Register;
    private Student? _existingStudent;
    private bool _isBusy;
    private bool _keepMeSignedIn = true;

    private string _loginIdentifier = string.Empty;
    private string _loginPassword = string.Empty;
    private string? _loginIdentifierError;
    private string? _loginPasswordError;

    private string _fullNameInput = string.Empty;
    private string _studentIdInput = string.Empty;
    private string _emailInput = string.Empty;
    private string _departmentInput = string.Empty;
    private string _universityInput = string.Empty;
    private string _semesterInput = string.Empty;
    private string _passwordInput = string.Empty;
    private string _confirmPasswordInput = string.Empty;
    private string _recoveryKeyInput = string.Empty;

    private string? _fullNameError;
    private string? _studentIdError;
    private string? _emailError;
    private string? _departmentError;
    private string? _universityError;
    private string? _semesterError;
    private string? _passwordError;
    private string? _confirmPasswordError;
    private string? _recoveryKeyError;

    private string? _errorBannerMessage;
    private string? _noticeBannerMessage;

    public AuthViewModel(
        IAuthService authService,
        IThemeService themeService,
        IAppInfoService appInfoService,
        IAppPreferencesService? preferencesService = null)
    {
        ArgumentNullException.ThrowIfNull(authService);
        ArgumentNullException.ThrowIfNull(themeService);
        ArgumentNullException.ThrowIfNull(appInfoService);

        _authService = authService;
        _themeService = themeService;
        _appInfoService = appInfoService;
        _preferencesService = preferencesService;
        _keepMeSignedIn = preferencesService?.LoadKeepSignedIn() ?? true;

        SubmitLoginCommand = new AsyncRelayCommand(() => SubmitLoginAsync(), () => !IsBusy);
        SubmitRegistrationCommand = new AsyncRelayCommand(() => SubmitRegistrationAsync(), () => !IsBusy);
        SubmitSetPasswordCommand = new AsyncRelayCommand(() => SubmitSetPasswordAsync(), () => !IsBusy);
        BeginRecoveryCommand = new RelayCommand(BeginRecovery, () => !IsBusy);
        CancelRecoveryCommand = new RelayCommand(CancelRecovery, () => !IsBusy);
        SubmitRecoveryResetCommand = new AsyncRelayCommand(() => SubmitRecoveryResetAsync(), () => !IsBusy);
        ToggleThemeCommand = new RelayCommand(() => _themeService.ToggleTheme());
        SetLightThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.Light));
        SetDarkThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.Dark));
        SetSystemThemeCommand = new RelayCommand(() => _themeService.SetTheme(AppThemeMode.System));
        SelectColorThemeCommand = new RelayCommand<AppColorTheme>(theme => _themeService.SetColorTheme(theme));
        ToggleGlassCommand = new RelayCommand(() => _themeService.SetGlassEnabled(!_themeService.IsGlassEnabled));
        DismissErrorCommand = new RelayCommand(() => ErrorBannerMessage = null);
        DismissNoticeCommand = new RelayCommand(() => NoticeBannerMessage = null);

        ColorThemeOptions = ThemeOptionViewModel.CreateCatalogOptions(
            _themeService.AvailableColorThemes,
            _themeService.CurrentColorTheme);

        _themeService.ThemeChanged += OnThemeChanged;
        _themeService.GlassThemeChanged += OnGlassThemeChanged;
    }

    public string ApplicationName => _appInfoService.ApplicationName;
    public string AppVersionLabel => $"v{_appInfoService.Version} · Offline Academic Security";

    public AuthMode Mode
    {
        get => _mode;
        private set
        {
            if (SetProperty(ref _mode, value))
            {
                OnPropertyChanged(nameof(IsRegisterMode));
                OnPropertyChanged(nameof(IsLoginMode));
                OnPropertyChanged(nameof(IsSetPasswordMode));
                OnPropertyChanged(nameof(IsRecoverMode));
                OnPropertyChanged(nameof(HeaderTitle));
                OnPropertyChanged(nameof(HeaderSubtitle));
                OnPropertyChanged(nameof(ModeBadgeText));
            }
        }
    }

    public bool IsRegisterMode => Mode == AuthMode.Register;
    public bool IsLoginMode => Mode == AuthMode.Login;
    public bool IsSetPasswordMode => Mode == AuthMode.SetPassword;
    public bool IsRecoverMode => Mode == AuthMode.Recover;

    public string HeaderTitle => Mode switch
    {
        AuthMode.Register => "Create Your CampusMate Account",
        AuthMode.SetPassword => "Protect Your Existing Profile",
        AuthMode.Recover => "Reset Password with Recovery Key",
        _ => "Sign In to CampusMate"
    };

    public string HeaderSubtitle => Mode switch
    {
        AuthMode.Register => "Register once offline in SQLite to secure your courses, routine, attendance, notes, and planner.",
        AuthMode.SetPassword => _existingStudent is null
            ? "Add an account password for local sign-in."
            : $"Profile found for {_existingStudent.FullName} ({_existingStudent.StudentId}). Create a password to continue safely.",
        AuthMode.Recover => "Enter your Student ID / Email and the 24-character Recovery Key stored offline during account setup.",
        _ => _existingStudent is null
            ? "Sign in locally with your registered Student ID or Email and password."
            : $"Welcome back, {_existingStudent.FullName} ({_existingStudent.StudentId}). Enter your password to unlock CampusMate."
    };

    public string ModeBadgeText => Mode switch
    {
        AuthMode.Register => "First-Time Offline Setup",
        AuthMode.SetPassword => "Security Upgrade",
        AuthMode.Recover => "Offline Key Recovery",
        _ => "Protected Local Access"
    };

    public AppThemeMode CurrentThemeMode => _themeService.CurrentTheme;
    public IReadOnlyList<ThemeOptionViewModel> ColorThemeOptions { get; }
    public string ActiveColorThemeName => _themeService.CurrentThemeDefinition.Name;
    public string ActiveColorThemeSeriesCode => _themeService.CurrentThemeDefinition.SeriesCode;
    public IBrush ActivePrimarySwatchBrush =>
        ColorThemeOptions.FirstOrDefault(x => x.Id == _themeService.CurrentColorTheme)?.PrimarySwatchBrush
        ?? Brushes.Black;
    public bool IsGlassEnabled => _themeService.IsGlassEnabled;
    public bool IsDarkTheme => _themeService.IsDarkTheme;
    public string ThemeButtonLabel => _themeService.CurrentTheme == AppThemeMode.System
        ? "System"
        : IsDarkTheme ? "Light" : "Dark";
    public string ThemeIconKey => _themeService.CurrentTheme == AppThemeMode.System
        ? "IconSystem"
        : IsDarkTheme ? "IconSun" : "IconMoon";

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                SubmitLoginCommand.NotifyCanExecuteChanged();
                SubmitRegistrationCommand.NotifyCanExecuteChanged();
                SubmitSetPasswordCommand.NotifyCanExecuteChanged();
                BeginRecoveryCommand.NotifyCanExecuteChanged();
                CancelRecoveryCommand.NotifyCanExecuteChanged();
                SubmitRecoveryResetCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string LoginIdentifier { get => _loginIdentifier; set => SetProperty(ref _loginIdentifier, value ?? string.Empty); }
    public string LoginPassword { get => _loginPassword; set => SetProperty(ref _loginPassword, value ?? string.Empty); }
    public string? LoginIdentifierError { get => _loginIdentifierError; private set => SetProperty(ref _loginIdentifierError, value); }
    public string? LoginPasswordError { get => _loginPasswordError; private set => SetProperty(ref _loginPasswordError, value); }

    public string FullNameInput { get => _fullNameInput; set => SetProperty(ref _fullNameInput, value ?? string.Empty); }
    public string StudentIdInput { get => _studentIdInput; set => SetProperty(ref _studentIdInput, value ?? string.Empty); }
    public string EmailInput { get => _emailInput; set => SetProperty(ref _emailInput, value ?? string.Empty); }
    public string DepartmentInput { get => _departmentInput; set => SetProperty(ref _departmentInput, value ?? string.Empty); }
    public string UniversityInput { get => _universityInput; set => SetProperty(ref _universityInput, value ?? string.Empty); }
    public string SemesterInput { get => _semesterInput; set => SetProperty(ref _semesterInput, value ?? string.Empty); }
    public string PasswordInput { get => _passwordInput; set => SetProperty(ref _passwordInput, value ?? string.Empty); }
    public string ConfirmPasswordInput { get => _confirmPasswordInput; set => SetProperty(ref _confirmPasswordInput, value ?? string.Empty); }
    public string RecoveryKeyInput { get => _recoveryKeyInput; set => SetProperty(ref _recoveryKeyInput, value ?? string.Empty); }

    public string? FullNameError { get => _fullNameError; private set => SetProperty(ref _fullNameError, value); }
    public string? StudentIdError { get => _studentIdError; private set => SetProperty(ref _studentIdError, value); }
    public string? EmailError { get => _emailError; private set => SetProperty(ref _emailError, value); }
    public string? DepartmentError { get => _departmentError; private set => SetProperty(ref _departmentError, value); }
    public string? UniversityError { get => _universityError; private set => SetProperty(ref _universityError, value); }
    public string? SemesterError { get => _semesterError; private set => SetProperty(ref _semesterError, value); }
    public string? PasswordError { get => _passwordError; private set => SetProperty(ref _passwordError, value); }
    public string? ConfirmPasswordError { get => _confirmPasswordError; private set => SetProperty(ref _confirmPasswordError, value); }
    public string? RecoveryKeyError { get => _recoveryKeyError; private set => SetProperty(ref _recoveryKeyError, value); }

    public bool KeepMeSignedIn
    {
        get => _keepMeSignedIn;
        set
        {
            if (SetProperty(ref _keepMeSignedIn, value))
            {
                _preferencesService?.SaveKeepSignedIn(value);
                if (!value)
                {
                    _authService.ClearSavedSession();
                }
            }
        }
    }

    public string? ErrorBannerMessage
    {
        get => _errorBannerMessage;
        private set
        {
            if (SetProperty(ref _errorBannerMessage, value))
            {
                OnPropertyChanged(nameof(HasErrorBanner));
            }
        }
    }

    public bool HasErrorBanner => !string.IsNullOrWhiteSpace(ErrorBannerMessage);

    public string? NoticeBannerMessage
    {
        get => _noticeBannerMessage;
        private set
        {
            if (SetProperty(ref _noticeBannerMessage, value))
            {
                OnPropertyChanged(nameof(HasNoticeBanner));
            }
        }
    }

    public bool HasNoticeBanner => !string.IsNullOrWhiteSpace(NoticeBannerMessage);

    public IAsyncRelayCommand SubmitLoginCommand { get; }
    public IAsyncRelayCommand SubmitRegistrationCommand { get; }
    public IAsyncRelayCommand SubmitSetPasswordCommand { get; }
    public IRelayCommand BeginRecoveryCommand { get; }
    public IRelayCommand CancelRecoveryCommand { get; }
    public IAsyncRelayCommand SubmitRecoveryResetCommand { get; }
    public IRelayCommand ToggleThemeCommand { get; }
    public IRelayCommand SetLightThemeCommand { get; }
    public IRelayCommand SetDarkThemeCommand { get; }
    public IRelayCommand SetSystemThemeCommand { get; }
    public IRelayCommand<AppColorTheme> SelectColorThemeCommand { get; }
    public IRelayCommand ToggleGlassCommand { get; }
    public IRelayCommand DismissErrorCommand { get; }
    public IRelayCommand DismissNoticeCommand { get; }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        ClearErrors();
        ClearSensitiveAndRegistrationInputs();
        _keepMeSignedIn = _preferencesService?.LoadKeepSignedIn() ?? true;
        OnPropertyChanged(nameof(KeepMeSignedIn));
        NoticeBannerMessage = _authService.ConsumePostLogoutNotice();

        try
        {
            if (string.IsNullOrEmpty(NoticeBannerMessage) &&
                await _authService.TryRestoreSessionAsync(cancellationToken))
            {
                return;
            }

            var startup = await _authService.GetStartupStateAsync(cancellationToken);
            _existingStudent = startup.ExistingStudent;
            Mode = startup.Mode;

            if (startup.Mode == AuthMode.Login && startup.ExistingStudent is not null)
            {
                LoginIdentifier = startup.ExistingStudent.StudentId;
            }
            else if (startup.Mode == AuthMode.Register)
            {
                LoginIdentifier = string.Empty;
            }

            OnPropertyChanged(nameof(HeaderTitle));
            OnPropertyChanged(nameof(HeaderSubtitle));
        }
        catch (DatabaseOperationException ex)
        {
            ErrorBannerMessage = ex.UserMessage;
        }
    }

    public async Task<bool> SubmitRegistrationAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        ClearErrors();

        var input = new RegisterStudentInput(
            FullNameInput,
            StudentIdInput,
            EmailInput,
            DepartmentInput,
            UniversityInput,
            SemesterInput,
            PasswordInput,
            ConfirmPasswordInput);

        var validationErrors = AcademicValidators.ValidateRegistration(input);
        if (validationErrors.Count > 0)
        {
            ApplyFieldErrors(validationErrors);
            ErrorBannerMessage = "Please fix the highlighted registration fields below.";
            return false;
        }

        IsBusy = true;
        try
        {
            await _authService.RegisterAsync(input, cancellationToken);
            ClearSensitiveAndRegistrationInputs();
            NoticeBannerMessage = null;
            return true;
        }
        catch (InputValidationException ex)
        {
            ApplyFieldErrors(ex.FieldErrors);
            ErrorBannerMessage = ex.UserMessage;
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            ErrorBannerMessage = ex.UserMessage;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> SubmitSetPasswordAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        ClearErrors();

        if (_existingStudent is null)
        {
            Mode = AuthMode.Register;
            ErrorBannerMessage = "Profile could not be found. Please register a new account.";
            return false;
        }

        var errors = AcademicValidators.ValidatePasswordPair(PasswordInput, ConfirmPasswordInput);
        if (errors.Count > 0)
        {
            ApplyFieldErrors(errors);
            ErrorBannerMessage = "Please fix the highlighted password fields.";
            return false;
        }

        IsBusy = true;
        try
        {
            await _authService.CompletePasswordSetupAsync(
                _existingStudent.Id,
                PasswordInput,
                ConfirmPasswordInput,
                cancellationToken);
            PasswordInput = string.Empty;
            ConfirmPasswordInput = string.Empty;
            return true;
        }
        catch (InputValidationException ex)
        {
            ApplyFieldErrors(ex.FieldErrors);
            ErrorBannerMessage = ex.UserMessage;
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            ErrorBannerMessage = ex.UserMessage;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> SubmitLoginAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        ClearErrors();

        var validationErrors = AcademicValidators.ValidateLogin(LoginIdentifier, LoginPassword);
        if (validationErrors.Count > 0)
        {
            ApplyFieldErrors(validationErrors);
            ErrorBannerMessage = "Please enter your Student ID or email and password.";
            return false;
        }

        IsBusy = true;
        try
        {
            var result = await _authService.LoginAsync(LoginIdentifier, LoginPassword, cancellationToken);
            if (!result.Succeeded)
            {
                LoginPasswordError = "Check your credentials and try again.";
                ErrorBannerMessage = result.ErrorMessage ?? "Invalid Student ID / email or password.";
                LoginPassword = string.Empty;
                return false;
            }

            LoginPassword = string.Empty;
            NoticeBannerMessage = null;
            return true;
        }
        catch (InputValidationException ex)
        {
            ApplyFieldErrors(ex.FieldErrors);
            ErrorBannerMessage = ex.UserMessage;
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            ErrorBannerMessage = ex.UserMessage;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void BeginRecovery()
    {
        if (IsBusy)
        {
            return;
        }

        ClearErrors();
        NoticeBannerMessage = null;
        LoginPassword = string.Empty;
        PasswordInput = string.Empty;
        ConfirmPasswordInput = string.Empty;
        RecoveryKeyInput = string.Empty;
        if (string.IsNullOrWhiteSpace(LoginIdentifier) && _existingStudent is not null)
        {
            LoginIdentifier = _existingStudent.StudentId;
        }

        Mode = AuthMode.Recover;
    }

    public void CancelRecovery()
    {
        if (IsBusy)
        {
            return;
        }

        ClearErrors();
        PasswordInput = string.Empty;
        ConfirmPasswordInput = string.Empty;
        RecoveryKeyInput = string.Empty;
        Mode = AuthMode.Login;
    }

    public async Task<bool> SubmitRecoveryResetAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        ClearErrors();
        NoticeBannerMessage = null;
        IsBusy = true;
        try
        {
            await _authService.ResetPasswordWithRecoveryKeyAsync(
                LoginIdentifier,
                RecoveryKeyInput,
                PasswordInput,
                ConfirmPasswordInput,
                cancellationToken);

            ClearSensitiveAndRegistrationInputs();
            Mode = AuthMode.Login;
            NoticeBannerMessage = "Password reset cleanly using your Recovery Key. Sign in with your new password.";
            return true;
        }
        catch (InputValidationException ex)
        {
            ApplyFieldErrors(ex.FieldErrors);
            ErrorBannerMessage = ex.UserMessage;
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            ErrorBannerMessage = ex.UserMessage;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public override void OnNavigatedFrom()
    {
        _themeService.ThemeChanged -= OnThemeChanged;
        _themeService.GlassThemeChanged -= OnGlassThemeChanged;
    }

    private void ClearErrors()
    {
        LoginIdentifierError = null;
        LoginPasswordError = null;
        FullNameError = null;
        StudentIdError = null;
        EmailError = null;
        DepartmentError = null;
        UniversityError = null;
        SemesterError = null;
        PasswordError = null;
        ConfirmPasswordError = null;
        RecoveryKeyError = null;
        ErrorBannerMessage = null;
    }

    private void ClearSensitiveAndRegistrationInputs()
    {
        LoginPassword = string.Empty;
        FullNameInput = string.Empty;
        StudentIdInput = string.Empty;
        EmailInput = string.Empty;
        DepartmentInput = string.Empty;
        UniversityInput = string.Empty;
        SemesterInput = string.Empty;
        PasswordInput = string.Empty;
        ConfirmPasswordInput = string.Empty;
        RecoveryKeyInput = string.Empty;
    }

    private void ApplyFieldErrors(IReadOnlyDictionary<string, string> errors)
    {
        LoginIdentifierError = GetError(errors, "LoginIdentifier");
        LoginPasswordError = GetError(errors, "LoginPassword");
        FullNameError = GetError(errors, nameof(Student.FullName));
        StudentIdError = GetError(errors, nameof(Student.StudentId));
        EmailError = GetError(errors, nameof(Student.Email));
        DepartmentError = GetError(errors, nameof(Student.Department));
        UniversityError = GetError(errors, nameof(Student.University));
        SemesterError = GetError(errors, nameof(Student.Semester));
        PasswordError = GetError(errors, "Password");
        ConfirmPasswordError = GetError(errors, "ConfirmPassword");
        RecoveryKeyError = GetError(errors, "RecoveryKey");
    }

    private static string? GetError(IReadOnlyDictionary<string, string> errors, string key) =>
        errors.TryGetValue(key, out var message) ? message : null;

    private void OnThemeChanged(AppThemeMode _)
    {
        ThemeOptionViewModel.SyncSelection(ColorThemeOptions, _themeService.CurrentColorTheme);
        OnPropertyChanged(nameof(CurrentThemeMode));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(IsGlassEnabled));
        OnPropertyChanged(nameof(ThemeButtonLabel));
        OnPropertyChanged(nameof(ThemeIconKey));
        OnPropertyChanged(nameof(ActiveColorThemeName));
        OnPropertyChanged(nameof(ActiveColorThemeSeriesCode));
        OnPropertyChanged(nameof(ActivePrimarySwatchBrush));
    }

    private void OnGlassThemeChanged(GlassThemeSettings _) => OnPropertyChanged(nameof(IsGlassEnabled));
}
