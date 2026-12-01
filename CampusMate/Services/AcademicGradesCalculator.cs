using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CampusMate.Models;

namespace CampusMate.Services;

/// <summary>
/// Pure, deterministic gradebook and GPA/CGPA engine supporting standard 4.0 grading scales,
/// weighted and unweighted assessments, credit-hour weighting, and target score advice.
/// </summary>
public static class AcademicGradesCalculator
{
    public static readonly GradeScaleDefinition AiubScale = new(
        Preset: GradeScalePreset.Aiub40,
        DisplayName: "AIUB 4.0 Scale (90% = A+)",
        MaxPoints: 4.0,
        Tiers:
        [
            new("A+", 90.0, 4.00),
            new("A", 85.0, 3.75),
            new("B+", 80.0, 3.50),
            new("B", 75.0, 3.25),
            new("C+", 70.0, 3.00),
            new("C", 65.0, 2.75),
            new("D+", 60.0, 2.50),
            new("D", 50.0, 2.25),
            new("F", 0.0, 0.00)
        ]);

    public static readonly GradeScaleDefinition UgcBangladeshScale = new(
        Preset: GradeScalePreset.UgcBangladesh40,
        DisplayName: "UGC 4.0 Scale (80% = A+)",
        MaxPoints: 4.0,
        Tiers:
        [
            new("A+", 80.0, 4.00),
            new("A", 75.0, 3.75),
            new("A-", 70.0, 3.50),
            new("B+", 65.0, 3.25),
            new("B", 60.0, 3.00),
            new("B-", 55.0, 2.75),
            new("C+", 50.0, 2.50),
            new("C", 45.0, 2.25),
            new("D", 40.0, 2.00),
            new("F", 0.0, 0.00)
        ]);

    public static readonly GradeScaleDefinition UsStandardScale = new(
        Preset: GradeScalePreset.UsStandard40,
        DisplayName: "Standard US 4.0 Scale (93% = A)",
        MaxPoints: 4.0,
        Tiers:
        [
            new("A", 93.0, 4.00),
            new("A-", 90.0, 3.70),
            new("B+", 87.0, 3.30),
            new("B", 83.0, 3.00),
            new("B-", 80.0, 2.70),
            new("C+", 77.0, 2.30),
            new("C", 73.0, 2.00),
            new("C-", 70.0, 1.70),
            new("D+", 67.0, 1.30),
            new("D", 60.0, 1.00),
            new("F", 0.0, 0.00)
        ]);

    public static GradeScaleDefinition GetScale(GradeScalePreset preset) => preset switch
    {
        GradeScalePreset.UgcBangladesh40 => UgcBangladeshScale,
        GradeScalePreset.UsStandard40 => UsStandardScale,
        _ => AiubScale
    };

    public static GradeScaleTier MapPercentageToTier(double percentage, GradeScaleDefinition scale)
    {
        ArgumentNullException.ThrowIfNull(scale);

        var clamped = Math.Clamp(percentage, 0.0, 150.0);
        foreach (var tier in scale.Tiers)
        {
            if (clamped + 1e-9 >= tier.MinPercentage)
            {
                return tier;
            }
        }

        return scale.Tiers[^1];
    }

    public static GradeScaleTier? FindTierByLetter(string? letterGrade, GradeScaleDefinition scale)
    {
        ArgumentNullException.ThrowIfNull(scale);

        if (string.IsNullOrWhiteSpace(letterGrade))
        {
            return null;
        }

        var normalized = letterGrade.Trim();
        var exact = scale.Tiers.FirstOrDefault(t =>
            string.Equals(t.LetterGrade, normalized, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        // Support common aliases like A+ on US scale -> top tier, or A- across scales cleanly.
        return normalized.ToUpperInvariant() switch
        {
            "A+" => scale.Tiers[0],
            "A-" => scale.Tiers.FirstOrDefault(t => t.LetterGrade == "A") ?? scale.Tiers[0],
            "B-" => scale.Tiers.FirstOrDefault(t => t.LetterGrade == "B") ?? scale.Tiers[1],
            "C-" => scale.Tiers.FirstOrDefault(t => t.LetterGrade == "C") ?? scale.Tiers[^2],
            _ => null
        };
    }

    public static CourseGradeProjection ComputeCourseGrade(
        Course course,
        IReadOnlyCollection<GradedAssessmentSample> assessments,
        GradeScaleDefinition scale)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(assessments);
        ArgumentNullException.ThrowIfNull(scale);

        var isZeroCredit = course.CreditHours <= 0.0;

        // 1. Explicit manual grade override (useful for past terms or final official transcript grades)
        if (course.FinalNumericScore is { } finalScore)
        {
            var tier = FindTierByLetter(course.FinalLetterGrade, scale) ?? MapPercentageToTier(finalScore, scale);
            var pct = Math.Round(finalScore, 1);
            return new CourseGradeProjection(
                CourseId: course.Id,
                ProjectedPercentage: pct,
                LetterGrade: tier.LetterGrade,
                GradePoints: tier.GradePoints,
                CompletedWeightPercentage: 100.0,
                GradedItemsCount: assessments.Count,
                IsManualOverride: true,
                IsExcludedFromGpa: isZeroCredit,
                PercentageDisplay: $"{pct:0.#}%",
                GradeDisplay: isZeroCredit
                    ? $"{tier.LetterGrade} ({pct:0.#}% · P/F)"
                    : $"{tier.LetterGrade} · {tier.GradePoints:0.00}",
                TargetAdvice: isZeroCredit
                    ? $"Final override {pct:0.#}% · 0-credit (excluded from GPA)"
                    : $"Final recorded score: {pct:0.#}% ({tier.LetterGrade})",
                GradeTone: ClassifyGradeTone(tier, scale));
        }

        if (!string.IsNullOrWhiteSpace(course.FinalLetterGrade))
        {
            var tier = FindTierByLetter(course.FinalLetterGrade, scale);
            var letter = tier?.LetterGrade ?? course.FinalLetterGrade.Trim().ToUpperInvariant();
            var points = tier?.GradePoints;
            var pctDisplay = tier is not null ? $"{tier.MinPercentage:0.#}%+" : letter;

            return new CourseGradeProjection(
                CourseId: course.Id,
                ProjectedPercentage: tier?.MinPercentage,
                LetterGrade: letter,
                GradePoints: points,
                CompletedWeightPercentage: 100.0,
                GradedItemsCount: assessments.Count,
                IsManualOverride: true,
                IsExcludedFromGpa: isZeroCredit || !points.HasValue,
                PercentageDisplay: pctDisplay,
                GradeDisplay: points.HasValue && !isZeroCredit
                    ? $"{letter} · {points.Value:0.00}"
                    : letter,
                TargetAdvice: isZeroCredit
                    ? $"Final grade {letter} · 0-credit (excluded from GPA)"
                    : $"Final transcript grade recorded ({letter})",
                GradeTone: tier is not null ? ClassifyGradeTone(tier, scale) : SemanticTone.Neutral);
        }

        // 2. Live assessment projection from scored Exams & Assignments
        var validItems = assessments.Where(a => a.MaxMarks > 0 && a.ObtainedMarks >= 0).ToList();
        if (validItems.Count == 0)
        {
            return new CourseGradeProjection(
                CourseId: course.Id,
                ProjectedPercentage: null,
                LetterGrade: null,
                GradePoints: null,
                CompletedWeightPercentage: 0.0,
                GradedItemsCount: 0,
                IsManualOverride: false,
                IsExcludedFromGpa: true,
                PercentageDisplay: "N/A",
                GradeDisplay: "Ungraded",
                TargetAdvice: isZeroCredit
                    ? "0-credit pass/fail course (excluded from GPA)"
                    : "Record marks & weights on Assignments or Exams to project grade.",
                GradeTone: SemanticTone.Neutral);
        }

        var weightedItems = validItems.Where(a => a.WeightPercentage is > 0).ToList();
        if (weightedItems.Count > 0)
        {
            var completedWeight = weightedItems.Sum(a => a.WeightPercentage!.Value);
            var weightedEarned = weightedItems.Sum(a => (a.ObtainedMarks / a.MaxMarks) * a.WeightPercentage!.Value);
            var projectedPct = Math.Round((weightedEarned / completedWeight) * 100.0, 2);
            var currentTier = MapPercentageToTier(projectedPct, scale);
            var advice = BuildRemainingWeightAdvice(weightedEarned, completedWeight, currentTier, scale, isZeroCredit);

            return new CourseGradeProjection(
                CourseId: course.Id,
                ProjectedPercentage: projectedPct,
                LetterGrade: currentTier.LetterGrade,
                GradePoints: currentTier.GradePoints,
                CompletedWeightPercentage: Math.Round(completedWeight, 1),
                GradedItemsCount: validItems.Count,
                IsManualOverride: false,
                IsExcludedFromGpa: isZeroCredit,
                PercentageDisplay: $"{projectedPct:0.#}%",
                GradeDisplay: isZeroCredit
                    ? $"{currentTier.LetterGrade} ({projectedPct:0.#}%)"
                    : $"{currentTier.LetterGrade} · {currentTier.GradePoints:0.00} ({projectedPct:0.#}%)",
                TargetAdvice: advice,
                GradeTone: ClassifyGradeTone(currentTier, scale));
        }

        // Unweighted average across all scored assessments
        var avgPct = Math.Round(validItems.Average(a => (a.ObtainedMarks / a.MaxMarks) * 100.0), 2);
        var avgTier = MapPercentageToTier(avgPct, scale);
        return new CourseGradeProjection(
            CourseId: course.Id,
            ProjectedPercentage: avgPct,
            LetterGrade: avgTier.LetterGrade,
            GradePoints: avgTier.GradePoints,
            CompletedWeightPercentage: 0.0,
            GradedItemsCount: validItems.Count,
            IsManualOverride: false,
            IsExcludedFromGpa: isZeroCredit,
            PercentageDisplay: $"{avgPct:0.#}%",
            GradeDisplay: isZeroCredit
                ? $"{avgTier.LetterGrade} ({avgPct:0.#}%)"
                : $"{avgTier.LetterGrade} · {avgTier.GradePoints:0.00} ({avgPct:0.#}%)",
            TargetAdvice: isZeroCredit
                ? $"Average across {validItems.Count} item(s): {avgPct:0.#}% (0-credit)"
                : $"Average across {validItems.Count} item(s) · add % weights for final forecast.",
            GradeTone: ClassifyGradeTone(avgTier, scale));
    }

    public static GpaSummaryMetrics CalculateGpaSummary(
        IReadOnlyCollection<(Course Course, CourseGradeProjection Projection)> items,
        string scopeLabel = "GPA")
    {
        ArgumentNullException.ThrowIfNull(items);

        var gradedItems = items
            .Where(x => !x.Projection.IsExcludedFromGpa &&
                        x.Projection.GradePoints.HasValue &&
                        x.Course.CreditHours > 0.0)
            .ToList();

        if (gradedItems.Count == 0)
        {
            return new GpaSummaryMetrics(
                Gpa: null,
                GpaDisplay: "N/A",
                GradedCredits: 0.0,
                GradedCoursesCount: 0,
                TotalCoursesCount: items.Count,
                BreakdownSummary: items.Count == 0
                    ? "No courses enrolled yet"
                    : $"0 of {items.Count} courses graded yet",
                Tone: SemanticTone.Neutral);
        }

        var gradedCredits = gradedItems.Sum(x => x.Course.CreditHours);
        var weightedPoints = gradedItems.Sum(x => x.Course.CreditHours * x.Projection.GradePoints!.Value);
        var gpa = Math.Round(weightedPoints / gradedCredits, 2);

        var tone = gpa >= 3.50
            ? SemanticTone.Success
            : gpa >= 2.75
                ? SemanticTone.Primary
                : SemanticTone.Warning;

        return new GpaSummaryMetrics(
            Gpa: gpa,
            GpaDisplay: gpa.ToString("0.00", CultureInfo.InvariantCulture),
            GradedCredits: Math.Round(gradedCredits, 2),
            GradedCoursesCount: gradedItems.Count,
            TotalCoursesCount: items.Count,
            BreakdownSummary: $"{scopeLabel}: {gradedItems.Count}/{items.Count} courses · {gradedCredits:0.#} cr",
            Tone: tone);
    }

    private static string BuildRemainingWeightAdvice(
        double weightedEarned,
        double completedWeight,
        GradeScaleTier currentTier,
        GradeScaleDefinition scale,
        bool isZeroCredit)
    {
        if (isZeroCredit)
        {
            return $"{completedWeight:0.#}% graded · 0-credit pass/fail (excluded from GPA)";
        }

        var remainingWeight = 100.0 - completedWeight;
        if (remainingWeight <= 0.01)
        {
            return $"{completedWeight:0.#}% syllabus weight complete · {currentTier.LetterGrade} ({currentTier.GradePoints:0.00})";
        }

        // Target the next higher grade tier above current, or hold the top tier cleanly.
        var currentIndex = -1;
        for (var i = 0; i < scale.Tiers.Count; i++)
        {
            if (scale.Tiers[i].LetterGrade == currentTier.LetterGrade)
            {
                currentIndex = i;
                break;
            }
        }

        var targetTier = currentIndex > 0 ? scale.Tiers[currentIndex - 1] : scale.Tiers[0];
        var requiredRemainingPct = ((targetTier.MinPercentage - weightedEarned) / remainingWeight) * 100.0;

        if (requiredRemainingPct <= 0.0)
        {
            return $"{completedWeight:0.#}% graded · {targetTier.LetterGrade} locked (even at 0% on remaining {remainingWeight:0.#}%)";
        }

        if (requiredRemainingPct <= 100.0)
        {
            return $"{completedWeight:0.#}% graded · Need {requiredRemainingPct:0.#}% on remaining {remainingWeight:0.#}% for {targetTier.LetterGrade}";
        }

        // If next tier isn't reachable within 100%, tell student what maintains current tier cleanly!
        var holdCurrentPct = Math.Max(0.0, ((currentTier.MinPercentage - weightedEarned) / remainingWeight) * 100.0);
        return $"{completedWeight:0.#}% graded · Need {holdCurrentPct:0.#}% on remaining {remainingWeight:0.#}% to keep {currentTier.LetterGrade}";
    }

    private static SemanticTone ClassifyGradeTone(GradeScaleTier tier, GradeScaleDefinition scale)
    {
        if (tier.GradePoints >= scale.MaxPoints - 0.50)
        {
            return SemanticTone.Success;
        }

        if (tier.GradePoints >= 2.75)
        {
            return SemanticTone.Primary;
        }

        return tier.GradePoints > 0.0 ? SemanticTone.Warning : SemanticTone.Danger;
    }
}
