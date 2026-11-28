using System.Collections.Generic;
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
}
