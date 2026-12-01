using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CampusMate.Data;
using CampusMate.Infrastructure;
using CampusMate.Models;
using CampusMate.Services;
using CampusMate.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMate.Tests;

public sealed class NotesManagementTests : IDisposable
{
    private readonly string _tempDbPath;
    private readonly ServiceProvider _provider;

    public NotesManagementTests()
    {
        _tempDbPath = Path.Combine(
            Path.GetTempPath(),
            "CampusMateTests",
            $"notes_{Guid.NewGuid():N}.db");

        var services = new ServiceCollection();
        ServiceRegistration.ConfigureServices(services, _tempDbPath);
        _provider = services.BuildServiceProvider();
        _provider.GetRequiredService<IDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        _provider.Dispose();
        var dir = Path.GetDirectoryName(_tempDbPath);
        if (dir is not null && Directory.Exists(dir))
        {
            foreach (var file in Directory.GetFiles(dir, $"{Path.GetFileName(_tempDbPath)}*"))
            {
                try { File.Delete(file); } catch { /* ignore cleanup races */ }
            }
        }
    }

    [Fact]
    public async Task NoteService_CrudCourseFilteringPinningSearchSortingAndPersistence_WorkWithSqlite()
    {
        var ct = TestContext.Current.CancellationToken;
        var courseService = _provider.GetRequiredService<ICourseService>();
        var noteService = _provider.GetRequiredService<INoteService>();

        var cse3101 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3101", "Software Engineering", 3.0, "Dr. Rahman", null), ct);
        var cse3205 = await courseService.CreateCourseAsync(
            new CourseInput("CSE 3205", "Database Systems", 3.0, "Prof. Karim", null), ct);

        // Create course-linked and standalone (independent) notes
        var n1 = await noteService.CreateNoteAsync(new NoteInput(
            cse3101.Id, "MVVM Patterns Cheat Sheet", "# MVVM\n- ViewModel exposes commands", true), ct);
        await Task.Delay(20, ct);
        var n2 = await noteService.CreateNoteAsync(new NoteInput(
            null, "Semester Study Tips", "Review lecture notes every weekend cleanly.", false), ct);
        await Task.Delay(20, ct);
        var n3 = await noteService.CreateNoteAsync(new NoteInput(
            cse3205.Id, "B-Tree Indexing Notes", "Clustered vs unclustered B-Tree leaf nodes.", false), ct);

        // Retrieve single & course-filtered vs independent notes
        var fetched = await noteService.GetNoteByIdAsync(n1.Id, ct);
        Assert.NotNull(fetched);
        Assert.True(fetched.IsPinned);
        Assert.Equal("CSE 3101", fetched.CourseCode);

        Assert.Single(await noteService.GetNotesAsync(courseFilter: cse3101.Id, cancellationToken: ct));
        var standalone = await noteService.GetNotesAsync(courseFilter: 0, cancellationToken: ct);
        Assert.Single(standalone);
        Assert.Null(standalone[0].CourseId);
        Assert.Equal("Semester Study Tips", standalone[0].Title);

        // Pin / Unpin persisted in SQLite (+ UnpinnedOnly filter)
        Assert.Single(await noteService.GetNotesAsync(pinFilter: NotePinFilter.PinnedOnly, cancellationToken: ct));
        Assert.Equal(2, (await noteService.GetNotesAsync(pinFilter: NotePinFilter.UnpinnedOnly, cancellationToken: ct)).Count);
        await noteService.SetNotePinnedAsync(n2.Id, true, ct);
        Assert.Equal(2, (await noteService.GetNotesAsync(pinFilter: NotePinFilter.PinnedOnly, cancellationToken: ct)).Count);
        await noteService.SetNotePinnedAsync(n2.Id, false, ct);
        Assert.Single(await noteService.GetNotesAsync(pinFilter: NotePinFilter.PinnedOnly, cancellationToken: ct));

        // Search across Title, Content, CourseCode & CourseName + empty result
        Assert.Single(await noteService.GetNotesAsync(searchText: "MVVM", cancellationToken: ct));
        Assert.Single(await noteService.GetNotesAsync(searchText: "clustered", cancellationToken: ct));
        Assert.Single(await noteService.GetNotesAsync(searchText: "CSE 3205", cancellationToken: ct));
        Assert.Single(await noteService.GetNotesAsync(searchText: "Database Systems", cancellationToken: ct));
        Assert.Empty(await noteService.GetNotesAsync(searchText: "nonexistent_keyword", cancellationToken: ct));

        // Update note advances UpdatedAt cleanly & saves same identity
        await Task.Delay(25, ct);
        var updated = await noteService.UpdateNoteAsync(n1.Id, new NoteInput(
            cse3101.Id, "Alpha MVVM Summary", "Updated concise architecture overview.", true), ct);
        Assert.Equal(n1.Id, updated.Id);
        Assert.True(updated.UpdatedAt >= n1.UpdatedAt);

        // Sorting: all 5 deterministic NoteSortOption modes verified
        var byRecentUpdated = await noteService.GetNotesAsync(sortBy: NoteSortOption.RecentlyUpdated, cancellationToken: ct);
        Assert.Equal(n1.Id, byRecentUpdated[0].Id);

        var byRecentCreated = await noteService.GetNotesAsync(sortBy: NoteSortOption.RecentlyCreated, cancellationToken: ct);
        Assert.Equal([n3.Id, n2.Id, n1.Id], byRecentCreated.Select(x => x.Id).ToArray());

        var byOldest = await noteService.GetNotesAsync(sortBy: NoteSortOption.OldestFirst, cancellationToken: ct);
        Assert.Equal([n1.Id, n2.Id, n3.Id], byOldest.Select(x => x.Id).ToArray());

        var byTitleAsc = await noteService.GetNotesAsync(sortBy: NoteSortOption.TitleAsc, cancellationToken: ct);
        Assert.Equal(["Alpha MVVM Summary", "B-Tree Indexing Notes", "Semester Study Tips"],
            byTitleAsc.Select(x => x.Title).ToArray());

        var byTitleDesc = await noteService.GetNotesAsync(sortBy: NoteSortOption.TitleDesc, cancellationToken: ct);
        Assert.Equal(["Semester Study Tips", "B-Tree Indexing Notes", "Alpha MVVM Summary"],
            byTitleDesc.Select(x => x.Title).ToArray());

        // Deleting a course with only Notes preserves the Note via DeleteBehavior.SetNull (CourseId becomes null)
        Assert.True(await courseService.DeleteCourseAsync(cse3205.Id, ct));
        var detachedNote = await noteService.GetNoteByIdAsync(n3.Id, ct);
        Assert.NotNull(detachedNote);
        Assert.Null(detachedNote.CourseId);
        Assert.Equal("Independent Note (No Course)", detachedNote.CourseDisplay);

        // Persistence across fresh DbContext
        var factory = _provider.GetRequiredService<IDbContextFactory<CampusMateDbContext>>();
        await using (var verifyCtx = await factory.CreateDbContextAsync(ct))
        {
            Assert.Equal(3, await verifyCtx.Notes.CountAsync(ct));
            Assert.True((await verifyCtx.Notes.SingleAsync(x => x.Id == n1.Id, ct)).IsPinned);
            Assert.Null((await verifyCtx.Notes.SingleAsync(x => x.Id == n3.Id, ct)).CourseId);
        }

        // Delete note deletes ONLY that note and preserves parent Course
        Assert.True(await noteService.DeleteNoteAsync(n1.Id, ct));
        Assert.NotNull(await courseService.GetCourseByIdAsync(cse3101.Id, ct));
        Assert.Equal(2, (await noteService.GetNotesAsync(cancellationToken: ct)).Count);
    }

    [Fact]
    public async Task NoteService_And_ViewModel_ValidateInputsAndGuardUnsavedChanges()
    {
        var ct = TestContext.Current.CancellationToken;
        var noteService = _provider.GetRequiredService<INoteService>();

        // Reject missing title, empty content, meaningless punctuation-only content, nonexistent course
        await Assert.ThrowsAsync<InputValidationException>(() =>
            noteService.CreateNoteAsync(new NoteInput(null, "  ", "Valid content", false), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            noteService.CreateNoteAsync(new NoteInput(null, "Valid Title", "   ", false), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            noteService.CreateNoteAsync(new NoteInput(null, "Valid Title", "---...", false), ct));
        await Assert.ThrowsAsync<InputValidationException>(() =>
            noteService.CreateNoteAsync(new NoteInput(99999, "Valid Title", "Valid body", false), ct));

        var vm = _provider.GetRequiredService<NotesViewModel>();
        await vm.InitializationTask;
        Assert.True(vm.ShowEmptyNotesState);

        vm.BeginCreateNote();
        vm.TitleInput = "Exam Formula Sheet";
        vm.ContentInput = "Weighted = Sum(Present) / Sum(Total)";
        Assert.True(vm.HasUnsavedChanges);

        // Requesting Cancel with dirty editor triggers discard confirmation instead of wiping data
        vm.RequestCancelEditor();
        Assert.True(vm.IsDiscardConfirmVisible);
        vm.CancelDiscardCommand.Execute(null);
        Assert.True(vm.IsEditorOpen);
        Assert.Equal("Exam Formula Sheet", vm.TitleInput);

        // Save note -> opens cleanly, toggle pin, read note, confirm delete
        vm.IsPinnedInput = true;
        Assert.True(await vm.SaveNoteAsync(ct));
        Assert.Single(vm.FilteredNotes);
        Assert.Single(vm.PinnedNotes);

        vm.ToggleOrShowReader(vm.FilteredNotes[0]);
        Assert.True(vm.IsReaderOpen);

        vm.RequestDeleteNote(vm.FilteredNotes[0]);
        Assert.True(vm.IsDeleteConfirmVisible);
        Assert.True(await vm.ConfirmDeleteAsync(ct));
        Assert.Empty(vm.FilteredNotes);
    }

    [Fact]
    public async Task NoteService_SetNotePinnedAsync_PreservesUpdatedAtTimestamp()
    {
        var ct = TestContext.Current.CancellationToken;
        var noteService = _provider.GetRequiredService<INoteService>();

        var created = await noteService.CreateNoteAsync(
            new NoteInput(null, "Immutable Edit Timestamp", "Original body text", false), ct);

        await Task.Delay(25, ct);
        var pinned = await noteService.SetNotePinnedAsync(created.Id, true, ct);

        Assert.True(pinned.IsPinned);
        Assert.Equal(created.UpdatedAt, pinned.UpdatedAt);
    }

    [Fact]
    public async Task NotesViewModel_TryLeavePage_PromptsDiscardConfirmationWhenDirty_AndPreservesOnCancel()
    {
        var vm = _provider.GetRequiredService<NotesViewModel>();
        await vm.InitializationTask;

        vm.BeginCreateNote();
        vm.TitleInput = "Draft Unsaved Lecture Summary";
        vm.ContentInput = "Important midterm theorem notes.";
        Assert.True(vm.HasUnsavedChanges);
        Assert.True(vm.HasPendingUnsavedChanges);

        var navigationCount = 0;
        var canLeaveImmediately = vm.TryLeavePage(() => navigationCount++);
        Assert.False(canLeaveImmediately);
        Assert.True(vm.IsDiscardConfirmVisible);
        Assert.Equal(0, navigationCount);

        vm.CancelDiscardCommand.Execute(null);
        Assert.False(vm.IsDiscardConfirmVisible);
        Assert.True(vm.HasUnsavedChanges);
        Assert.Equal("Draft Unsaved Lecture Summary", vm.TitleInput);
        Assert.Equal(0, navigationCount);

        Assert.False(vm.TryLeavePage(() => navigationCount++));
        Assert.True(vm.IsDiscardConfirmVisible);

        vm.ConfirmDiscardCommand.Execute(null);
        Assert.False(vm.IsDiscardConfirmVisible);
        Assert.False(vm.HasUnsavedChanges);
        Assert.Equal(1, navigationCount);
    }
}
