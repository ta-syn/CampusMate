using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using CampusMate.ViewModels;
using CampusMate.Views.Assignments;
using CampusMate.Views.Attendance;
using CampusMate.Views.Auth;
using CampusMate.Views.Courses;
using CampusMate.Views.Dashboard;
using CampusMate.Views.Exams;
using CampusMate.Views.Notes;
using CampusMate.Views.Profile;
using CampusMate.Views.Routine;
using CampusMate.Views.Settings;
using CampusMate.Views.StudyPlanner;

namespace CampusMate.Infrastructure;

/// <summary>
/// Resolves page ViewModels to their matching Avalonia Views using an explicit mapping table,
/// avoiding fragile reflection-based string replacement and providing clear fallback errors.
/// </summary>
public sealed class ViewLocator : IDataTemplate
{
    private static readonly Dictionary<Type, (Type ViewType, Func<Control> Factory)> ViewMappings =
        new()
        {
            [typeof(AuthViewModel)] = (typeof(AuthView), static () => new AuthView()),
            [typeof(DashboardViewModel)] = (typeof(DashboardView), static () => new DashboardView()),
            [typeof(ProfileViewModel)] = (typeof(ProfileView), static () => new ProfileView()),
            [typeof(CoursesViewModel)] = (typeof(CoursesView), static () => new CoursesView()),
            [typeof(RoutineViewModel)] = (typeof(RoutineView), static () => new RoutineView()),
            [typeof(AttendanceViewModel)] = (typeof(AttendanceView), static () => new AttendanceView()),
            [typeof(AssignmentsViewModel)] = (typeof(AssignmentsView), static () => new AssignmentsView()),
            [typeof(ExamsViewModel)] = (typeof(ExamsView), static () => new ExamsView()),
            [typeof(NotesViewModel)] = (typeof(NotesView), static () => new NotesView()),
            [typeof(StudyPlannerViewModel)] = (typeof(StudyPlannerView), static () => new StudyPlannerView()),
            [typeof(SettingsViewModel)] = (typeof(SettingsView), static () => new SettingsView())
        };

    public static Type? ResolveViewType(Type? viewModelType)
    {
        if (viewModelType is null)
        {
            return null;
        }

        return ViewMappings.TryGetValue(viewModelType, out var entry)
            ? entry.ViewType
            : null;
    }

    public static string FormatMissingViewMessage(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);
        return $"Missing View Mapping: No View is registered in ViewLocator for '{viewModelType.FullName}'.";
    }

    public Control? Build(object? param)
    {
        if (param is null)
        {
            return null;
        }

        var viewModelType = param.GetType();
        if (ViewMappings.TryGetValue(viewModelType, out var entry))
        {
            return entry.Factory();
        }

        var message = FormatMissingViewMessage(viewModelType);
        Trace.TraceWarning(message);

        return new Border
        {
            Padding = new Thickness(20),
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            [!Border.BorderBrushProperty] = new DynamicResourceExtension("DangerBrush"),
            Child = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap
            }
        };
    }

    public bool Match(object? data) => data is BaseViewModel;
}
