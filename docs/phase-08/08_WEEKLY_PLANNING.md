# 08 — Weekly Planning & Calendar Navigation Explained (English + বাংলা)

> **সাপ্তাহিক পড়াশোনা পরিকল্পনা ও ক্যালেন্ডার নেভিগেশন (সোমবার–রবিবার)**  
> Explains CampusMate's interactive **Monday through Sunday (`7`-day)** board stepping cleanly across week borders, month ends (`Nov 30 -> Dec 6`), and year boundaries (`Dec 28, 2026 -> Jan 3, 2027`).  
> *(বাংলা সারসংক্ষেপ: .NET-এ সাধারণত `Sunday = 0` ধরা হয়, তাই সরাসরি বিয়োগ করলে রবিবার এলেই সপ্তাহ গোলমাল হয়ে যায়। এখানে গাণিতিক মডুলো সূত্র `((int)day + 6) % 7` দিয়ে মাস ও বছর বদলালেও সবসময় সোমবার থেকে রবিবার ঠিক রাখা হয়েছে।)*

---

## 1. Modulo Monday Anchor (`ProductivityCalculator.GetMondayOfWeek`)

```csharp
public static DateOnly GetMondayOfWeek(DateOnly referenceDate)
{
    var daysSinceMonday = ((int)referenceDate.DayOfWeek + 6) % 7;
    return referenceDate.AddDays(-daysSinceMonday);
}
```

### Verification Across Month & Year Boundaries (বাস্তব উদাহরণ ও প্রমাণ)

| Input `referenceDate` | `(int)DayOfWeek` | `(+6) % 7` Offset | Computed `Monday` | বাংলা ব্যাখ্যা |
|---|---|---|---|---|
| Mon `2026-11-30` | `1` | `0` | Mon `2026-11-30` | সোমবারই সপ্তাহের শুরু (`0` দিন বিয়োগ) |
| Thu `2026-12-03` | `4` | `3` | Mon `2026-11-30` *(Nov -> Dec crossing!)* | নতুন মাসেও নিখুঁতভাবে আগের মাসে সোমবারে পৌঁছায় |
| Sat `2027-01-02` | `6` | `5` | Mon `2026-12-28` *(Dec -> Jan crossing!)* | নতুন বছর ২০২৭-এ গিয়েও সঠিক ২০২৬-এর সোমবার পায় |
| Sun `2027-01-03` | `0` | `6` | Mon `2026-12-28` *(Sunday end of week!)* | `Sunday = 0` হলেও ঠিক ৬ দিন পেছনে সোমবারে যায় |

---

## 2. Week Switching & Interactive Column Cards (সপ্তাহ বদলানো ও ক্লিকেবল দিন)

- **`PreviousWeekCommand`:** Steps cleanly backward (`_currentWeekStartMonday.AddDays(-7)`). *(আগের সপ্তাহ)*
- **`NextWeekCommand`:** Steps cleanly forward (`_currentWeekStartMonday.AddDays(7)`). *(পরের সপ্তাহ)*
- **`CurrentWeekCommand`:** Snaps back to `GetMondayOfWeek(today)` and focuses `today`. *(আজকের চলতি সপ্তাহে ফেরা)*
- **`BuildWeeklyPlannerDays` ($O(N)$ Single Pass):** Groups tasks once by `DueDate` via `.GroupBy(...)` dictionary rather than querying 7 loops, displays `TODAY` & active highlight chips (`IsToday`, `IsSelected`), calculates `"{completed}/{total} done"` per day, and pre-fills `DueDateInput` cleanly when adding a task for a clicked day card! *(বাংলা: লুপে ৭ বার কুয়েরি না করে এক পাসেই সব দিনের কাজের সংখ্যা বের করে এবং কোনো দিনে ক্লিক করে টাস্ক যোগ করলে তারিখ নিজেই বসে যায়।)*
