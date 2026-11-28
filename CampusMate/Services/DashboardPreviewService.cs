using System.Collections.Generic;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Supplies realistic sample academic preview data for Phase 03 UI validation.
/// No database or fake persistence is performed here.
/// </summary>
public sealed class DashboardPreviewService : IDashboardPreviewService
{
    public IReadOnlyList<DashboardMetric> GetSummaryMetrics() =>
    [
        new("Total Courses", "5", "Fall 2026 (Sample)", "IconCourses", SemanticTone.Primary),
        new("Attendance Rate", "91.4%", "Above 80% target", "IconAttendance", SemanticTone.Success),
        new("Pending Assignments", "4", "2 due this week", "IconAssignments", SemanticTone.Warning),
        new("Upcoming Exams", "2", "Midterm prep active", "IconExams", SemanticTone.Accent)
    ];

    public IReadOnlyList<ScheduleItem> GetTodaysSchedule() =>
    [
        new("CSE 3101", "Software Engineering", "09:00 AM - 10:20 AM", "Room 402 · Academic Bldg A", "Lecture"),
        new("CSE 3105", "Computer Networks Lab", "11:00 AM - 12:50 PM", "Lab 204 · Engineering Wing", "Lab"),
        new("MAT 2201", "Probability & Statistics", "02:00 PM - 03:20 PM", "Room 315 · Science Hall", "Lecture")
    ];

    public IReadOnlyList<TaskItem> GetUpcomingTasks() =>
    [
        new("MVVM Architecture Diagram & Report", "CSE 3101", "Due Tomorrow · 11:59 PM", "Due Soon", SemanticTone.Warning),
        new("Subnetting & Packet Analysis Sheet", "CSE 3105", "Due in 3 days", "In Progress", SemanticTone.Primary),
        new("Hypothesis Testing Problem Set 04", "MAT 2201", "Due in 5 days", "Scheduled", SemanticTone.Neutral),
        new("ER Schema Normalization Draft", "CSE 3109", "Due next Monday", "On Track", SemanticTone.Success)
    ];

    public IReadOnlyList<AttendancePreviewItem> GetAttendanceOverview() =>
    [
        new("CSE 3101", "Software Engineering", 22, 23, 95.7, "Safe", SemanticTone.Success),
        new("CSE 3105", "Computer Networks", 18, 20, 90.0, "Safe", SemanticTone.Success),
        new("MAT 2201", "Probability & Statistics", 16, 19, 84.2, "Watch", SemanticTone.Warning),
        new("CSE 3109", "Database Systems", 20, 21, 95.2, "Safe", SemanticTone.Success)
    ];

    public IReadOnlyList<ActivityItem> GetRecentActivity() =>
    [
        new("Completed Lab 03 Submission", "CSE 3105 · Computer Networks", "2h ago", SemanticTone.Success),
        new("Added Midterm Formula Notes", "MAT 2201 · Probability & Statistics", "Yesterday", SemanticTone.Primary),
        new("Updated Weekly Study Goal", "Study Planner Preview", "2 days ago", SemanticTone.Accent),
        new("Attendance Alert Checked", "MAT 2201 threshold review", "3 days ago", SemanticTone.Warning)
    ];
}
