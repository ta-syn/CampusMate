using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CampusMate.Models;
using CampusMate.ViewModels;

namespace CampusMate.Views.StudyPlanner;

public partial class StudyPlannerView : UserControl
{
    public StudyPlannerView()
    {
        InitializeComponent();
    }

    private void OnWeeklyStripKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not StudyPlannerViewModel vm)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Left:
                vm.StepSelectedDay(-1);
                break;
            case Key.Right:
                vm.StepSelectedDay(1);
                break;
            case Key.Home:
                vm.SelectWeekBoundaryDay(endOfWeek: false);
                break;
            case Key.End:
                vm.SelectWeekBoundaryDay(endOfWeek: true);
                break;
            default:
                return;
        }

        e.Handled = true;
        Dispatcher.UIThread.Post(FocusSelectedDayButton, DispatcherPriority.Input);
    }

    private void FocusSelectedDayButton()
    {
        if (WeeklyDaysStrip is null)
        {
            return;
        }

        foreach (var button in WeeklyDaysStrip.GetVisualDescendants().OfType<Button>())
        {
            if (button.DataContext is StudyPlannerDayColumn column && column.IsSelected)
            {
                button.Focus();
                return;
            }
        }
    }
}
