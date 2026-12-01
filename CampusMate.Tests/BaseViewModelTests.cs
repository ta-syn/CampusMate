using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CampusMate.ViewModels;

namespace CampusMate.Tests;

public class BaseViewModelTests
{
    private sealed class SampleViewModel : BaseViewModel
    {
        private string _title = "Initial";

        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }
    }

    [Fact]
    public void SetProperty_RaisesPropertyChanged_OnlyWhenValueChanges()
    {
        var vm = new SampleViewModel();
        var changedProperties = new List<string?>();
        vm.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        vm.Title = "Initial"; // same value -> should not notify
        vm.Title = "Updated"; // new value -> should notify once

        Assert.Single(changedProperties);
        Assert.Equal(nameof(SampleViewModel.Title), changedProperties[0]);
        Assert.Equal("Updated", vm.Title);
    }

    [Fact]
    public async Task FilterableQueryCoordinator_CancelsSupersededQueriesCleanly()
    {
        var coordinator = new FilterableQueryCoordinator();
        var firstWasCanceled = false;
        var secondCompleted = false;
        var startedFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var firstTask = coordinator.RunAsync(async ct =>
        {
            startedFirst.TrySetResult();
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
            catch (OperationCanceledException)
            {
                firstWasCanceled = true;
                throw;
            }
        }, _ => { });

        await startedFirst.Task;

        var secondTask = coordinator.RunAsync(ct =>
        {
            ct.ThrowIfCancellationRequested();
            secondCompleted = true;
            return Task.CompletedTask;
        }, _ => { });

        await Task.WhenAll(firstTask, secondTask);
        Assert.True(firstWasCanceled);
        Assert.True(secondCompleted);
        coordinator.Cancel();
    }
}
