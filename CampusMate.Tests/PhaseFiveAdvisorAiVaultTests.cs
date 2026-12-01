using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

/// <summary>
/// Phase V verification suite covering:
/// - E1 Offline Academic Risk Radar &amp; Routine Gap Study Suggester
/// - E2 Strictly Opt-In Local Ollama / BYOK AI Study Assistant + Encrypted Credential Keystore
/// - G3/H1 AES-256-GCM Encrypted `.cmvault` Vault Export/Restore + E2EE Sync
/// - H2 Multi-Profile Isolated SQLite Workspace Switcher
/// </summary>
public sealed class PhaseFiveAdvisorAiVaultTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public PhaseFiveAdvisorAiVaultTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CampusMateTests", $"phase5_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _tempDbPath = Path.Combine(_tempDir, "campusmate_p5.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _tempDbPath);
        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _provider.Dispose();
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore temp cleanup locks on CI.
        }
    }

    [Fact]
    public async Task AcademicAdvisor_DetectsClusters_AttendanceMargin_And_SchedulesOpenGapBlock()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var routineSvc = _provider.GetRequiredService<IClassRoutineService>();
        var assignmentSvc = _provider.GetRequiredService<IAssignmentService>();
        var examSvc = _provider.GetRequiredService<IExamService>();
        var attendanceSvc = _provider.GetRequiredService<IAttendanceService>();
        var advisorSvc = _provider.GetRequiredService<IAcademicAdvisorService>();
        var plannerSvc = _provider.GetRequiredService<IStudyPlannerService>();

        var course = await courseSvc.CreateCourseAsync(new CourseInput(
            "CSE 4105",
            "Distributed Systems",
            3.0,
            "Dr. Rahman",
            null,
            ColorHex: "#2563EB"), ct);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var targetExamDate = today.AddDays(2);
        await routineSvc.CreateScheduleAsync(new ClassScheduleInput(
            course.Id, today.DayOfWeek, new TimeOnly(9, 0), new TimeOnly(10, 30), "Room 401"), ct);

        // Log attendance below threshold (60% < 75%)
        await attendanceSvc.QuickMarkAttendanceAsync(course.Id, today.AddDays(-5), AttendanceStatus.Present, cancellationToken: ct);
        await attendanceSvc.QuickMarkAttendanceAsync(course.Id, today.AddDays(-4), AttendanceStatus.Present, cancellationToken: ct);
        await attendanceSvc.QuickMarkAttendanceAsync(course.Id, today.AddDays(-3), AttendanceStatus.Present, cancellationToken: ct);
        await attendanceSvc.QuickMarkAttendanceAsync(course.Id, today.AddDays(-2), AttendanceStatus.Absent, cancellationToken: ct);
        await attendanceSvc.QuickMarkAttendanceAsync(course.Id, today.AddDays(-1), AttendanceStatus.Absent, cancellationToken: ct);

        // Create urgent assignment + exam within 48 hours of each other with no study tasks yet
        await assignmentSvc.CreateAssignmentAsync(new AssignmentInput(
            course.Id,
            "Raft Consensus Lab",
            "Implement leader election",
            today.AddDays(1),
            TaskPriority.High,
            AssignmentStatus.Pending,
            DueTime: new TimeOnly(23, 59)), ct);
        await examSvc.CreateExamAsync(new ExamInput(
            course.Id,
            "Distributed Midterm",
            ExamType.Midterm,
            targetExamDate,
            "Hall B",
            "Consensus & replication",
            StartTime: new TimeOnly(10, 0),
            DurationMinutes: 90), ct);

        var snapshot = await advisorSvc.AnalyzeWorkspaceAsync(today, ct);
        Assert.True(snapshot.HasSignals);
        Assert.True(snapshot.HasSuggestions);
        Assert.Contains(snapshot.RiskSignals, s => s.CategoryLabel.Contains("Spike", StringComparison.OrdinalIgnoreCase) || s.CategoryLabel.Contains("Unprepped", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(snapshot.RiskSignals, s => s.CategoryLabel.Contains("Attendance", StringComparison.OrdinalIgnoreCase));

        // DashboardViewModel surfaces advisor signals & schedules cleanly before applying
        var dashboardVm = _provider.GetRequiredService<DashboardViewModel>();
        await dashboardVm.OnNavigatedToAsync();
        Assert.True(dashboardVm.HasAdvisorSignals);
        Assert.True(dashboardVm.HasAdvisorSuggestions);

        var firstSuggestion = snapshot.StudySuggestions[0];
        Assert.Equal(course.Id, firstSuggestion.CourseId);
        Assert.True(firstSuggestion.EstimatedMinutes >= 30);

        // 1-click Schedule Block via DashboardViewModel creates real SQLite StudyTask and shows feedback
        Assert.True(await dashboardVm.ApplyAdvisorSuggestionAsync(firstSuggestion, ct));
        Assert.True(dashboardVm.HasAdvisorFeedback);

        var (_, allTasks) = await plannerSvc.GetPlannerOverviewAsync(null, null, ct);
        Assert.Contains(allTasks, t => t.Title == firstSuggestion.DraftTitle);
    }

    [Fact]
    public async Task SecureCredentialStore_EncryptsApiKeysOnDisk_NeverPlaintext_And_DeletesCleanly()
    {
        var ct = TestContext.Current.CancellationToken;
        var store = _provider.GetRequiredService<ISecureCredentialStore>();
        const string secret = "sk-byok-secret-test-987654321";

        await store.SaveSecretAsync(AiStudyAssistantService.ApiKeySecretName, secret, ct);
        var loaded = await store.LoadSecretAsync(AiStudyAssistantService.ApiKeySecretName, ct);
        Assert.Equal(secret, loaded);

        var secretsFile = Path.Combine(_tempDir, $"{Path.GetFileName(_tempDbPath)}.secrets.json");
        Assert.True(File.Exists(secretsFile));
        var rawContents = await File.ReadAllTextAsync(secretsFile, ct);
        Assert.DoesNotContain(secret, rawContents, StringComparison.Ordinal);
        Assert.Contains("CMSEC1:", rawContents, StringComparison.Ordinal);

        await store.DeleteSecretAsync(AiStudyAssistantService.ApiKeySecretName, ct);
        Assert.Null(await store.LoadSecretAsync(AiStudyAssistantService.ApiKeySecretName, ct));
    }

    [Fact]
    public async Task AiStudyAssistant_WhenDisabled_BlocksNetwork_And_UsesOfflineHeuristics()
    {
        var ct = TestContext.Current.CancellationToken;
        var prefs = _provider.GetRequiredService<IAppPreferencesService>();
        var credStore = _provider.GetRequiredService<ISecureCredentialStore>();
        prefs.SaveAiAssistantEnabled(false);

        var handler = new CountingStubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var aiService = new AiStudyAssistantService(prefs, credStore, handler);

        Assert.False(aiService.IsAiEndpointEnabled);

        var cards = await aiService.GenerateFlashcardsAsync(
            "Operating Systems Notes",
            """
            # Deadlock Conditions
            - Mutual Exclusion: At least one resource must be held in a non-shareable mode.
            - Hold and Wait: A process holding at least one resource is waiting to acquire additional resources.
            - Circular Wait: A closed chain of processes waits for each other.
            """,
            useOfflineHeuristicFallback: true,
            cancellationToken: ct);

        Assert.Equal(0, handler.RequestCount);
        Assert.True(cards.Count >= 3);

        var drafts = await aiService.ParseSyllabusToDraftsAsync(
            """
            Week 3: TCP Congestion Control Assignment - Due 2026-12-09
            Week 4: Final Exam Review Sheet - 2026-12-14
            """,
            anchorDate: new DateOnly(2026, 12, 1),
            useOfflineHeuristicFallback: true,
            cancellationToken: ct);

        Assert.Equal(0, handler.RequestCount);
        Assert.Equal(2, drafts.Count);
        Assert.Equal(AiDraftKind.Assignment, drafts[0].Kind);
        Assert.Equal(new DateOnly(2026, 12, 9), drafts[0].SuggestedDate);
    }

    [Fact]
    public async Task AiStudyAssistant_WhenOptedIn_EnforcesEndpointSafety_And_ParsesOpenAiJson()
    {
        var ct = TestContext.Current.CancellationToken;
        var prefs = _provider.GetRequiredService<IAppPreferencesService>();
        var credStore = _provider.GetRequiredService<ISecureCredentialStore>();

        // Reject insecure remote HTTP (non-loopback)
        Assert.False(AiStudyAssistantService.IsSafeAiEndpointUri(new Uri("http://api.example.com/v1/chat/completions")));
        Assert.True(AiStudyAssistantService.IsSafeAiEndpointUri(new Uri("https://api.openai.com/v1/chat/completions")));
        Assert.True(AiStudyAssistantService.IsSafeAiEndpointUri(new Uri("http://localhost:11434/v1/chat/completions")));
        Assert.True(AiStudyAssistantService.IsSafeAiEndpointUri(new Uri("http://127.0.0.1:11434/v1/chat/completions")));

        prefs.SaveAiAssistantEnabled(true);
        prefs.SaveAiEndpointUrl("http://127.0.0.1:11434/v1/chat/completions");
        prefs.SaveAiModelName("llama3.2");
        await credStore.SaveSecretAsync(AiStudyAssistantService.ApiKeySecretName, "byok-local-test", ct);

        var openAiEnvelope = """
        {
          "choices": [
            {
              "message": {
                "content": "{\"flashcards\":[{\"question\":\"What is Paxos?\",\"answer\":\"A family of protocols for solving consensus in unreliable networks.\"}]}"
              }
            }
          ]
        }
        """;

        string? capturedAuthHeader = null;
        var handler = new CountingStubHandler(req =>
        {
            capturedAuthHeader = req.Headers.Authorization?.ToString();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(openAiEnvelope, Encoding.UTF8, "application/json")
            };
        });

        using var aiService = new AiStudyAssistantService(prefs, credStore, handler);
        var cards = await aiService.GenerateFlashcardsAsync("Consensus", "Paxos overview", useOfflineHeuristicFallback: false, ct);

        Assert.Equal(1, handler.RequestCount);
        Assert.Equal("Bearer byok-local-test", capturedAuthHeader);
        Assert.Single(cards);
        Assert.Equal("What is Paxos?", cards[0].Question);
    }

    [Fact]
    public async Task EncryptedVaultService_RoundTripsAes256GcmSnapshot_And_RejectsWrongPassphrase()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseSvc = _provider.GetRequiredService<ICourseService>();
        var vaultSvc = _provider.GetRequiredService<IEncryptedVaultService>();

        await courseSvc.CreateCourseAsync(new CourseInput("MATH 3201", "Linear Algebra", 3.0, "Prof. Ali", null), ct);

        var vaultPath = Path.Combine(_tempDir, "campusmate-sync.cmvault");
        var exportSummary = await vaultSvc.ExportEncryptedVaultAsync(vaultPath, "CampusVault#2026", ct);
        Assert.True(File.Exists(exportSummary.FilePath));
        Assert.True(exportSummary.EncryptedBytes > 64);

        var rawVaultBytes = await File.ReadAllBytesAsync(vaultPath, ct);
        var asciiPrefix = Encoding.ASCII.GetString(rawVaultBytes, 0, 8);
        Assert.Equal("CMVAULT1", asciiPrefix);
        Assert.DoesNotContain("MATH 3201", Encoding.UTF8.GetString(rawVaultBytes), StringComparison.Ordinal);

        // Wrong passphrase must fail with InputValidationException
        await Assert.ThrowsAsync<InputValidationException>(() =>
            vaultSvc.ImportEncryptedVaultAsync(vaultPath, "WrongPassphrase99", ct));

        // Restore into a second isolated workspace DB and verify course exists
        var restoreDir = Path.Combine(_tempDir, "restored");
        Directory.CreateDirectory(restoreDir);
        var restoredDbPath = Path.Combine(restoreDir, "restored.db");

        var services2 = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services2, restoredDbPath);
        await using var provider2 = services2.BuildServiceProvider();
        await provider2.GetRequiredService<IDatabaseInitializer>().InitializeAsync(ct);

        var vaultSvc2 = provider2.GetRequiredService<IEncryptedVaultService>();
        var restoreSummary = await vaultSvc2.ImportEncryptedVaultAsync(vaultPath, "CampusVault#2026", ct);
        Assert.True(restoreSummary.TableCount >= 8);

        var restoredCourses = await provider2.GetRequiredService<ICourseService>().GetCoursesAsync(cancellationToken: ct);
        Assert.Contains(restoredCourses, c => c.CourseCode == "MATH 3201");
    }

    [Fact]
    public void WorkspaceProfileService_CreatesListsSwitches_And_ResolvesIsolatedPaths()
    {
        var profileRootDir = Path.Combine(_tempDir, "profile_host");
        Directory.CreateDirectory(profileRootDir);
        var defaultPathProvider = new DatabasePathProvider(Path.Combine(profileRootDir, "campusmate.db"));
        var svc = new WorkspaceProfileService(defaultPathProvider);

        var initial = svc.GetProfiles();
        Assert.Single(initial);
        Assert.True(initial[0].IsActive);

        var labProfile = svc.CreateProfile("Research Lab");
        Assert.False(labProfile.IsActive);
        Assert.Contains("profiles", labProfile.RelativeDatabasePath, StringComparison.OrdinalIgnoreCase);

        Assert.True(svc.SetActiveProfile(labProfile.Id));
        var updated = svc.GetProfiles();
        Assert.Equal(2, updated.Count);
        Assert.True(updated.Single(p => p.Id == labProfile.Id).IsActive);
    }

    [Fact]
    public async Task PhaseFiveViewModels_Settings_StudyPlanner_And_Notes_Commands_Work()
    {
        var ct = TestContext.Current.CancellationToken;
        var noteSvc = _provider.GetRequiredService<INoteService>();
        var plannerSvc = _provider.GetRequiredService<IStudyPlannerService>();

        // Notes flashcard command
        var note = await noteSvc.CreateNoteAsync(new NoteInput(
            null,
            "Database Indexing",
            "B+ Tree: Balanced tree optimized for disk block range scans.",
            IsPinned: false,
            Tags: "db,exam"), ct);
        var notesVm = _provider.GetRequiredService<NotesViewModel>();
        await notesVm.OnNavigatedToAsync();
        await notesVm.GenerateFlashcardsAsync(new NoteListItem(note), ct);
        Assert.True(notesVm.IsFlashcardsOpen);
        Assert.NotEmpty(notesVm.GeneratedFlashcards);

        // StudyPlanner syllabus importer preview & checked save
        var plannerVm = _provider.GetRequiredService<StudyPlannerViewModel>();
        await plannerVm.OnNavigatedToAsync();
        plannerVm.SyllabusTextInput = "Week 2: Query Optimizer Essay - Due 2026-12-10";
        await plannerVm.ParseSyllabusAsync(ct);
        Assert.True(plannerVm.HasSyllabusDrafts);
        await plannerVm.ImportSelectedDraftsAsync(ct);
        Assert.False(plannerVm.IsSyllabusImporterOpen);
        var (_, allTasks) = await plannerSvc.GetPlannerOverviewAsync(null, null, ct);
        Assert.NotEmpty(allTasks);

        // SettingsViewModel AI settings + Vault + Workspace profiles
        var settingsVm = _provider.GetRequiredService<SettingsViewModel>();
        settingsVm.AiAssistantEnabled = true;
        settingsVm.AiEndpointUrlInput = "http://localhost:11434/v1/chat/completions";
        settingsVm.AiModelNameInput = "llama3.2";
        settingsVm.AiApiKeyInput = "byok-vm-test";
        Assert.True(await settingsVm.SaveAiSettingsAsync(ct));
        Assert.True(settingsVm.HasSavedAiApiKey);
        await settingsVm.ClearAiApiKeyAsync(ct);
        Assert.False(settingsVm.HasSavedAiApiKey);

        var vmVaultPath = Path.Combine(_tempDir, "vm-vault.cmvault");
        settingsVm.VaultPassphraseInput = "StrongVault#99";
        Assert.True(await settingsVm.ExportEncryptedVaultAsync(vmVaultPath, ct));
        Assert.True(File.Exists(vmVaultPath));

        settingsVm.NewProfileNameInput = "Fall Honors";
        settingsVm.CreateWorkspaceProfile();
        Assert.Contains(settingsVm.WorkspaceProfiles, p => p.DisplayName == "Fall Honors");
    }

    private sealed class CountingStubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public CountingStubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(_responder(request));
        }
    }
}
