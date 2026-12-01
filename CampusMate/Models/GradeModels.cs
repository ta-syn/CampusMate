using System;
using System.Collections.Generic;

namespace CampusMate.Models;

/// <summary>
/// Single cutoff tier mapping a minimum numeric percentage to a letter grade and GPA points.
/// </summary>
public sealed record GradeScaleTier(
    string LetterGrade,
    double MinPercentage,
    double GradePoints);

/// <summary>
/// Immutable grading scale configuration used by <see cref="Services.AcademicGradesCalculator"/>.
/// </summary>
public sealed record GradeScaleDefinition(
    GradeScalePreset Preset,
    string DisplayName,
    double MaxPoints,
    IReadOnlyList<GradeScaleTier> Tiers);

/// <summary>
/// Input assessment item (from an <see cref="Exam"/> or <see cref="Assignment"/>) feeding grade calculations.
/// </summary>
public sealed record GradedAssessmentSample(
    string Title,
    double ObtainedMarks,
    double MaxMarks,
    double? WeightPercentage);

/// <summary>
/// Computed course grade projection showing current standing, GPA points, and remaining-weight advice.
/// </summary>
public sealed record CourseGradeProjection(
    int CourseId,
    double? ProjectedPercentage,
    string? LetterGrade,
    double? GradePoints,
    double CompletedWeightPercentage,
    int GradedItemsCount,
    bool IsManualOverride,
    bool IsExcludedFromGpa,
    string PercentageDisplay,
    string GradeDisplay,
    string TargetAdvice,
    SemanticTone GradeTone);

/// <summary>
/// Term or cumulative GPA summary computed weighted by course credit hours.
/// </summary>
public sealed record GpaSummaryMetrics(
    double? Gpa,
    string GpaDisplay,
    double GradedCredits,
    int GradedCoursesCount,
    int TotalCoursesCount,
    string BreakdownSummary,
    SemanticTone Tone);
