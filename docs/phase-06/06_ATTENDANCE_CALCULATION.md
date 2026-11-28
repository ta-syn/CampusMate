# 06 — Attendance Percentage Calculation Guide (CampusMate)

এই ডকুমেন্টে **Course-wise Attendance Percentage** এবং **Weighted Overall Attendance Percentage** কীভাবে এক জায়গা থেকে নির্ভুলভাবে গণনা করা হয়েছে তা **CampusMate**-এর প্রকৃত কোড লাইন-বাই-লাইন বিশ্লেষণসহ **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Per-Course Attendance Formula

প্রতিটি কোর্সের জন্য:

$$\text{Attendance Percentage} = \left(\frac{\text{Present Count}}{\text{Present Count} + \text{Absent Count} + \text{Late Count}}\right) \times 100$$

- **`Present`** গণনার লব (Numerator) ও হর (Denominator) উভয়েই যোগ হয়।
- **`Absent`** কেবল হরে (Denominator) যোগ হয় (অর্থাৎ মোট ক্লাস বাড়ায় কিন্তু উপস্থিতি বাড়ায় না)।
- **`Late`**-ও কেবল হরে (Denominator) যোগ হয় — কোনো কাল্পনিক half-credit বা Present হিসেবে ধরা হয়নি।
- **Zero-Class Rule:** মোট রেকর্ড `0` হলে শূন্য দিয়ে ভাগ (`DivideByZeroException`) এড়িয়ে `null` ও UI-তে **`"N/A"`** দেখানো হয়!
- কোনো ম্যানুয়াল/editable percentage কলাম ডাটাবেসে রাখা হয়নি — সবসময় প্রকৃত `Attendances` টেবিল থেকে হিসাব হয়।

---

## 2. Weighted Overall Attendance (কেন গড় Percentage ভুল হয়?)

অনেকে ভুল করে প্রতিটি কোর্সের percentage যোগ করে কোর্সের সংখ্যা দিয়ে ভাগ করেন (**Unweighted Mean**)। এতে কম ক্লাস হওয়া কোর্স আর বেশি ক্লাস হওয়া কোর্স সমান ওজন পেয়ে ভুল ফলাফল দেয়!

**ভুল উদাহরণ (Simple Average — আমরা ব্যবহার করিনি):**
- Course A: 9/10 = `90%`
- Course B: 1/2 = `50%`
- গড় করলে: `(90 + 50) / 2 = 70%` ❌ (ভুল!)

**সঠিক Weighted Formula (CampusMate ব্যবহার করে):**
$$\text{Overall Attendance Percentage} = \left(\frac{\sum \text{Present Across All Courses}}{\sum (\text{Present} + \text{Absent} + \text{Late})}\right) \times 100$$
- হিসাব: `(9 + 1) / (10 + 2) × 100 = 10 / 12 × 100 = 83.33%` ✅

---

## 3. Shared Calculator Implementation ([AttendanceCalculator.cs](../../CampusMate/Services/AttendanceCalculator.cs))

যাতে `AttendanceViewModel` ও `DashboardViewModel` কোথাও সূত্র ডুপ্লিকেট না করে, তাই একটি কেন্দ্রীয় pure মেথড তৈরি করা হয়েছে:

```csharp
public static double? CalculatePercentage(int presentCount, int absentCount, int lateCount)
{
    var total = presentCount + absentCount + lateCount;
    if (total <= 0)
    {
        return null; // Divide-by-zero prevention -> UI displays "N/A"
    }

    return Math.Round((double)presentCount / total * 100.0, 2);
}

public static string FormatPercentage(double? percentage) =>
    percentage.HasValue
        ? $"{percentage.Value.ToString("0.##", CultureInfo.InvariantCulture)}%"
        : "N/A";
```

### Line-by-Line Walkthrough (`CalculateOverallSummary`):
1. `totalPresent = courseSummaries.Sum(s => s.PresentCount);` — সব কোর্সের মোট Present যোগ করে।
2. `totalRecorded = totalPresent + totalAbsent + totalLate;` — সব কোর্সের মোট ক্লাস সেশন যোগ করে।
3. `CalculatePercentage(totalPresent, totalAbsent, totalLate)` — weighted শতকরা বের করে `Math.Round(..., 2)` দিয়ে ২ দশমিক স্থান পর্যন্ত রাখে (`70%`, `83.33%`, `50%`)।
4. `SemanticTone` নির্ধারণ: `>= 80%` হলে `Success` (`Safe`), `65%–79.99%` হলে `Warning` (`Below 80%`), `< 65%` হলে `Danger`, এবং `0` রেকর্ড হলে `Neutral` (`N/A`)।
