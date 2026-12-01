using System;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Manages local offline student authentication (Registration, Sign In,
/// password setup for legacy profiles, and explicit Logout/Lock).
/// </summary>
public interface IAuthService
{
    Student? CurrentStudent { get; }
    bool IsAuthenticated { get; }

    event Action<Student?>? AuthStateChanged;

    Task<AuthStartupState> GetStartupStateAsync(CancellationToken cancellationToken = default);
    Task<bool> TryRestoreSessionAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);
    Task<Student> RegisterAsync(RegisterStudentInput input, CancellationToken cancellationToken = default);
    Task<Student> CompletePasswordSetupAsync(int studentId, string password, string confirmPassword, CancellationToken cancellationToken = default);
    Task<LoginResult> LoginAsync(string identifier, string password, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(int studentId, string currentPassword, string newPassword, string confirmPassword, CancellationToken cancellationToken = default);
    Task<string> RegenerateRecoveryKeyAsync(int studentId, string currentPassword, CancellationToken cancellationToken = default);
    Task ResetPasswordWithRecoveryKeyAsync(string identifier, string recoveryKey, string newPassword, string confirmPassword, CancellationToken cancellationToken = default);
    void PersistCurrentSession() { }
    void ClearSavedSession() { }
    string? ConsumeNewlyGeneratedRecoveryKey();
    void SyncAuthenticatedStudent(Student student);
    void Logout(string? noticeMessage = null);
    string? ConsumePostLogoutNotice();
}
