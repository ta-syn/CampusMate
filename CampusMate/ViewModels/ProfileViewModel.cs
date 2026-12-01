using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Models;
using CampusMate.Services;
using CommunityToolkit.Mvvm.Input;

namespace CampusMate.ViewModels;

/// <summary>
/// ViewModel managing CampusMate's single active Student Profile with SQLite persistence,
/// field-level validation, delete confirmation, and loading/empty/success/error UI states.
/// </summary>
public sealed class ProfileViewModel : PageViewModelBase
{
    private readonly IStudentService _studentService;
    private readonly IProfileImagePicker? _imagePicker;

    private CancellationTokenSource? _loadCts;
    private Student? _activeStudent;
    private byte[]? _pendingAvatarData;
    private bool _hasPendingAvatarChange;
    private bool _isLoading;
    private bool _isSaving;
    private bool _isFormOpen;
    private bool _isEditMode;
    private bool _isDeleteConfirmVisible;

    private string _fullNameInput = string.Empty;
    private string _studentIdInput = string.Empty;
    private string _emailInput = string.Empty;
    private string _departmentInput = string.Empty;
    private string _universityInput = string.Empty;
    private string _semesterInput = string.Empty;

    private string? _fullNameError;
    private string? _studentIdError;
    private string? _emailError;
    private string? _departmentError;
    private string? _universityError;
    private string? _semesterError;

    private string? _feedbackMessage;
    private SemanticTone _feedbackTone = SemanticTone.Success;

    public ProfileViewModel(IStudentService studentService, IProfileImagePicker? imagePicker = null)
        : base(
            section: AppSection.Profile,
            title: "Student Profile",
            subtitle: "Personal university details stored locally in SQLite",
            description:
                "Maintain your single active university student profile with local SQLite persistence, " +
                "validation, and confirmation before deletion.")
    {
        ArgumentNullException.ThrowIfNull(studentService);
        _studentService = studentService;
        _imagePicker = imagePicker;

        RefreshCommand = new AsyncRelayCommand(() => LoadProfileAsync());
        BeginCreateCommand = new RelayCommand(BeginCreate, () => !IsLoading && !IsSaving);
        BeginEditCommand = new RelayCommand(BeginEdit, () => HasProfile && !IsLoading && !IsSaving);
        CancelFormCommand = new RelayCommand(CancelForm, () => !IsSaving);
        SaveProfileCommand = new AsyncRelayCommand(SaveProfileAsync, () => !IsSaving);
        UploadAvatarCommand = new AsyncRelayCommand(() => PickAndApplyAvatarAsync(), () => IsFormOpen && !IsLoading && !IsSaving);
        RemoveAvatarCommand = new AsyncRelayCommand(() => ClearAvatarAsync(), () => IsFormOpen && HasFormAvatar && !IsLoading && !IsSaving);
        RequestDeleteCommand = new RelayCommand(RequestDelete, () => HasProfile && !IsSaving);
        CancelDeleteCommand = new RelayCommand(() => IsDeleteConfirmVisible = false, () => !IsSaving);
        ConfirmDeleteCommand = new AsyncRelayCommand(DeleteProfileAsync, () => HasProfile && !IsSaving);
        DismissFeedbackCommand = new RelayCommand(() => FeedbackMessage = null);

        InitializationTask = LoadProfileAsync();
    }

    public Task InitializationTask { get; }

    public Student? ActiveStudent
    {
        get => _activeStudent;
        private set
        {
            if (SetProperty(ref _activeStudent, value))
            {
                OnPropertyChanged(nameof(HasProfile));
                OnPropertyChanged(nameof(HasNoProfile));
                OnPropertyChanged(nameof(ShowEmptyState));
                OnPropertyChanged(nameof(ShowProfileCard));
                OnPropertyChanged(nameof(ProfileStatusText));
                OnPropertyChanged(nameof(ProfileStatusTone));
                OnPropertyChanged(nameof(StudentInitials));
                OnPropertyChanged(nameof(ActiveAvatarData));
                OnPropertyChanged(nameof(HasAvatar));
                OnPropertyChanged(nameof(FormAvatarData));
                OnPropertyChanged(nameof(HasFormAvatar));
                OnPropertyChanged(nameof(FormAvatarActionLabel));
                OnPropertyChanged(nameof(StudentTimestampsSummary));
                BeginEditCommand.NotifyCanExecuteChanged();
                UploadAvatarCommand.NotifyCanExecuteChanged();
                RemoveAvatarCommand.NotifyCanExecuteChanged();
                RequestDeleteCommand.NotifyCanExecuteChanged();
                ConfirmDeleteCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                OnPropertyChanged(nameof(ShowEmptyState));
                OnPropertyChanged(nameof(ShowProfileCard));
                BeginCreateCommand.NotifyCanExecuteChanged();
                BeginEditCommand.NotifyCanExecuteChanged();
                UploadAvatarCommand.NotifyCanExecuteChanged();
                RemoveAvatarCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsSaving
    {
        get => _isSaving;
        private set
        {
            if (SetProperty(ref _isSaving, value))
            {
                OnPropertyChanged(nameof(SaveButtonLabel));
                BeginCreateCommand.NotifyCanExecuteChanged();
                BeginEditCommand.NotifyCanExecuteChanged();
                CancelFormCommand.NotifyCanExecuteChanged();
                SaveProfileCommand.NotifyCanExecuteChanged();
                UploadAvatarCommand.NotifyCanExecuteChanged();
                RemoveAvatarCommand.NotifyCanExecuteChanged();
                RequestDeleteCommand.NotifyCanExecuteChanged();
                CancelDeleteCommand.NotifyCanExecuteChanged();
                ConfirmDeleteCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsFormOpen
    {
        get => _isFormOpen;
        private set
        {
            if (SetProperty(ref _isFormOpen, value))
            {
                OnPropertyChanged(nameof(ShowEmptyState));
                OnPropertyChanged(nameof(ShowProfileCard));
                OnPropertyChanged(nameof(FormAvatarData));
                OnPropertyChanged(nameof(HasFormAvatar));
                OnPropertyChanged(nameof(FormAvatarActionLabel));
                UploadAvatarCommand.NotifyCanExecuteChanged();
                RemoveAvatarCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool IsEditMode
    {
        get => _isEditMode;
        private set
        {
            if (SetProperty(ref _isEditMode, value))
            {
                OnPropertyChanged(nameof(FormTitle));
                OnPropertyChanged(nameof(FormModeBadge));
                OnPropertyChanged(nameof(SaveButtonLabel));
            }
        }
    }

    public bool IsDeleteConfirmVisible
    {
        get => _isDeleteConfirmVisible;
        private set => SetProperty(ref _isDeleteConfirmVisible, value);
    }

    public bool HasProfile => ActiveStudent is not null;
    public bool HasNoProfile => ActiveStudent is null;
    public bool ShowEmptyState => !IsLoading && HasNoProfile && !IsFormOpen;
    public bool ShowProfileCard => !IsLoading && HasProfile && !IsFormOpen;

    public string ProfileStatusText => HasProfile ? "Profile Saved" : "Setup Required";
    public SemanticTone ProfileStatusTone => HasProfile ? SemanticTone.Success : SemanticTone.Warning;

    public string FormTitle => IsEditMode ? "Edit Student Profile" : "Create Student Profile";
    public string FormModeBadge => IsEditMode ? "Edit Mode" : "Create Mode";
    public string SaveButtonLabel => IsSaving
        ? "Saving..."
        : IsEditMode ? "Save Changes" : "Create Profile";

    public string StudentInitials => BuildInitials(ActiveStudent?.FullName);
    public byte[]? ActiveAvatarData => ActiveStudent?.AvatarData;
    public bool HasAvatar => ActiveStudent?.AvatarData is { Length: > 0 };
    public byte[]? FormAvatarData => _hasPendingAvatarChange ? _pendingAvatarData : ActiveStudent?.AvatarData;
    public bool HasFormAvatar => FormAvatarData is { Length: > 0 };
    public string FormAvatarActionLabel => HasFormAvatar ? "Change Photo..." : "Choose Photo...";
    public string FormAvatarInitials => BuildInitials(
        !string.IsNullOrWhiteSpace(FullNameInput) ? FullNameInput : ActiveStudent?.FullName);

    public string StudentTimestampsSummary => ActiveStudent is null
        ? string.Empty
        : $"Created {ActiveStudent.CreatedAt.ToLocalTime():MMM d, yyyy h:mm tt}  ·  " +
          $"Last updated {ActiveStudent.UpdatedAt.ToLocalTime():MMM d, yyyy h:mm tt}";

    public string DeleteConfirmMessage => ActiveStudent is null
        ? string.Empty
        : $"Are you sure you want to delete the student profile for \"{ActiveStudent.FullName}\" ({ActiveStudent.StudentId})?";

    public string FullNameInput
    {
        get => _fullNameInput;
        set
        {
            if (SetProperty(ref _fullNameInput, value))
            {
                FullNameError = null;
                OnPropertyChanged(nameof(FormAvatarInitials));
            }
        }
    }

    public string StudentIdInput
    {
        get => _studentIdInput;
        set
        {
            if (SetProperty(ref _studentIdInput, value))
            {
                StudentIdError = null;
            }
        }
    }

    public string EmailInput
    {
        get => _emailInput;
        set
        {
            if (SetProperty(ref _emailInput, value))
            {
                EmailError = null;
            }
        }
    }

    public string DepartmentInput
    {
        get => _departmentInput;
        set
        {
            if (SetProperty(ref _departmentInput, value))
            {
                DepartmentError = null;
            }
        }
    }

    public string UniversityInput
    {
        get => _universityInput;
        set
        {
            if (SetProperty(ref _universityInput, value))
            {
                UniversityError = null;
            }
        }
    }

    public string SemesterInput
    {
        get => _semesterInput;
        set
        {
            if (SetProperty(ref _semesterInput, value))
            {
                SemesterError = null;
            }
        }
    }

    public string? FullNameError { get => _fullNameError; private set => SetProperty(ref _fullNameError, value); }
    public string? StudentIdError { get => _studentIdError; private set => SetProperty(ref _studentIdError, value); }
    public string? EmailError { get => _emailError; private set => SetProperty(ref _emailError, value); }
    public string? DepartmentError { get => _departmentError; private set => SetProperty(ref _departmentError, value); }
    public string? UniversityError { get => _universityError; private set => SetProperty(ref _universityError, value); }
    public string? SemesterError { get => _semesterError; private set => SetProperty(ref _semesterError, value); }

    public string? FeedbackMessage { get => _feedbackMessage; private set => SetProperty(ref _feedbackMessage, value); }
    public SemanticTone FeedbackTone { get => _feedbackTone; private set => SetProperty(ref _feedbackTone, value); }

    public IAsyncRelayCommand RefreshCommand { get; }
    public IRelayCommand BeginCreateCommand { get; }
    public IRelayCommand BeginEditCommand { get; }
    public IRelayCommand CancelFormCommand { get; }
    public IAsyncRelayCommand SaveProfileCommand { get; }
    public IAsyncRelayCommand UploadAvatarCommand { get; }
    public IAsyncRelayCommand RemoveAvatarCommand { get; }
    public IRelayCommand RequestDeleteCommand { get; }
    public IRelayCommand CancelDeleteCommand { get; }
    public IAsyncRelayCommand ConfirmDeleteCommand { get; }
    public IRelayCommand DismissFeedbackCommand { get; }

    public async Task LoadProfileAsync(CancellationToken cancellationToken = default)
    {
        var loadCts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _loadCts, loadCts);
        previous?.Cancel();
        previous?.Dispose();

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(loadCts.Token, cancellationToken);
        IsLoading = true;
        try
        {
            ActiveStudent = await _studentService.GetActiveProfileAsync(linkedCts.Token);
        }
        catch (OperationCanceledException) when (loadCts.IsCancellationRequested || cancellationToken.IsCancellationRequested)
        {
            // Superseded by a newer refresh or navigation away.
        }
        catch (DatabaseOperationException ex)
        {
            ShowError(ex.UserMessage);
        }
        finally
        {
            if (ReferenceEquals(_loadCts, loadCts) || _loadCts is null)
            {
                IsLoading = false;
            }
        }
    }

    public override void OnNavigatedFrom()
    {
        var loadCts = Interlocked.Exchange(ref _loadCts, null);
        loadCts?.Cancel();
        loadCts?.Dispose();
    }

    public void BeginCreate()
    {
        if (HasProfile)
        {
            BeginEdit();
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _pendingAvatarData = null;
        _hasPendingAvatarChange = false;
        FullNameInput = string.Empty;
        StudentIdInput = string.Empty;
        EmailInput = string.Empty;
        DepartmentInput = string.Empty;
        UniversityInput = string.Empty;
        SemesterInput = string.Empty;
        IsEditMode = false;
        IsFormOpen = true;
        NotifyFormAvatarProperties();
    }

    public void BeginEdit()
    {
        if (ActiveStudent is null)
        {
            return;
        }

        ClearValidationErrors();
        FeedbackMessage = null;
        _pendingAvatarData = ActiveStudent.AvatarData;
        _hasPendingAvatarChange = false;
        FullNameInput = ActiveStudent.FullName;
        StudentIdInput = ActiveStudent.StudentId;
        EmailInput = ActiveStudent.Email;
        DepartmentInput = ActiveStudent.Department;
        UniversityInput = ActiveStudent.University;
        SemesterInput = ActiveStudent.Semester;
        IsEditMode = true;
        IsFormOpen = true;
        NotifyFormAvatarProperties();
    }

    public void CancelForm()
    {
        ClearValidationErrors();
        _pendingAvatarData = null;
        _hasPendingAvatarChange = false;
        IsFormOpen = false;
        NotifyFormAvatarProperties();
    }

    public void RequestDelete()
    {
        if (ActiveStudent is null)
        {
            return;
        }

        OnPropertyChanged(nameof(DeleteConfirmMessage));
        IsDeleteConfirmVisible = true;
    }

    public async Task<bool> SaveProfileAsync(CancellationToken cancellationToken = default)
    {
        if (IsSaving)
        {
            return false;
        }

        ClearValidationErrors();
        var input = new StudentInput(
            FullNameInput,
            StudentIdInput,
            EmailInput,
            DepartmentInput,
            UniversityInput,
            SemesterInput);

        var validationErrors = AcademicValidators.ValidateStudent(input);
        if (validationErrors.Count > 0)
        {
            ApplyFieldErrors(validationErrors);
            ShowError("Please fix the highlighted profile fields before saving.");
            return false;
        }

        IsSaving = true;
        try
        {
            Student saved;
            if (IsEditMode && ActiveStudent is not null)
            {
                saved = await _studentService.UpdateProfileAsync(ActiveStudent.Id, input, cancellationToken);
                if (_hasPendingAvatarChange)
                {
                    saved = await _studentService.UpdateAvatarAsync(saved.Id, _pendingAvatarData, cancellationToken);
                }

                ShowSuccess($"Student profile for {saved.FullName} updated.");
            }
            else
            {
                saved = await _studentService.CreateProfileAsync(input, cancellationToken);
                if (_hasPendingAvatarChange && _pendingAvatarData is { Length: > 0 })
                {
                    saved = await _studentService.UpdateAvatarAsync(saved.Id, _pendingAvatarData, cancellationToken);
                }

                ShowSuccess($"Student profile for {saved.FullName} created and saved.");
            }

            _pendingAvatarData = null;
            _hasPendingAvatarChange = false;
            ActiveStudent = saved;
            IsFormOpen = false;
            NotifyFormAvatarProperties();
            return true;
        }
        catch (InputValidationException ex)
        {
            ApplyFieldErrors(ex.FieldErrors);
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
            IsSaving = false;
        }
    }

    public async Task<bool> DeleteProfileAsync(CancellationToken cancellationToken = default)
    {
        if (ActiveStudent is null || IsSaving)
        {
            return false;
        }

        IsSaving = true;
        try
        {
            var removedName = ActiveStudent.FullName;
            var deleted = await _studentService.DeleteProfileAsync(ActiveStudent.Id, cancellationToken);
            ActiveStudent = null;
            IsDeleteConfirmVisible = false;
            IsFormOpen = false;

            if (deleted)
            {
                ShowSuccess($"Student profile for {removedName} deleted.");
                return true;
            }

            ShowError($"Student profile for {removedName} was no longer found in SQLite. View refreshed.");
            return false;
        }
        catch (DatabaseOperationException ex)
        {
            IsDeleteConfirmVisible = false;
            ShowError(ex.UserMessage);
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    public async Task<bool> PickAndApplyAvatarAsync(CancellationToken cancellationToken = default)
    {
        if (!IsFormOpen || IsLoading || IsSaving)
        {
            return false;
        }

        if (_imagePicker is null)
        {
            ShowError("Profile image picker is unavailable.");
            return false;
        }

        ProfileAvatarPickResult? picked;
        try
        {
            picked = await _imagePicker.PickProfileImageAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            ShowError($"Could not open file picker: {ex.Message}");
            return false;
        }

        if (picked is null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(picked.ErrorMessage) || picked.ImageBytes is null)
        {
            ShowError(picked.ErrorMessage ?? "The selected image could not be loaded.");
            return false;
        }

        _pendingAvatarData = picked.ImageBytes;
        _hasPendingAvatarChange = true;
        NotifyFormAvatarProperties();
        ShowSuccess("Photo ready — click Save Changes to apply it to your profile.");
        return true;
    }

    public Task<bool> ClearAvatarAsync(CancellationToken cancellationToken = default)
    {
        if (!IsFormOpen || !HasFormAvatar || IsLoading || IsSaving)
        {
            return Task.FromResult(false);
        }

        _pendingAvatarData = null;
        _hasPendingAvatarChange = true;
        NotifyFormAvatarProperties();
        return Task.FromResult(true);
    }

    private void NotifyFormAvatarProperties()
    {
        OnPropertyChanged(nameof(FormAvatarData));
        OnPropertyChanged(nameof(HasFormAvatar));
        OnPropertyChanged(nameof(FormAvatarActionLabel));
        OnPropertyChanged(nameof(FormAvatarInitials));
        RemoveAvatarCommand.NotifyCanExecuteChanged();
    }

    private void ApplyFieldErrors(IReadOnlyDictionary<string, string> errors)
    {
        FullNameError = errors.GetValueOrDefault(nameof(Student.FullName));
        StudentIdError = errors.GetValueOrDefault(nameof(Student.StudentId));
        EmailError = errors.GetValueOrDefault(nameof(Student.Email));
        DepartmentError = errors.GetValueOrDefault(nameof(Student.Department));
        UniversityError = errors.GetValueOrDefault(nameof(Student.University));
        SemesterError = errors.GetValueOrDefault(nameof(Student.Semester));
    }

    private void ClearValidationErrors()
    {
        FullNameError = null;
        StudentIdError = null;
        EmailError = null;
        DepartmentError = null;
        UniversityError = null;
        SemesterError = null;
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

    internal static string BuildInitials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            return "ST";
        }

        var parts = fullName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 1)
        {
            return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
        }

        return string.Concat(
            char.ToUpperInvariant(parts[0][0]),
            char.ToUpperInvariant(parts[^1][0]));
    }
}