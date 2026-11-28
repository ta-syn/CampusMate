# 06 — Live Dashboard Integration (CampusMate)

এই ডকুমেন্টে কীভাবে **Dashboard** Phase 03-এর নমুনা ডাটা (`DashboardPreviewService`) থেকে সম্পূর্ণ **SQLite-চালিত রিয়েল একাডেমিক ড্যাশবোর্ডে** (`DashboardService` + `DashboardViewModel`) রূপান্তরিত হয়েছে তা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Real SQLite Metrics Integrated ([DashboardService.cs](../../CampusMate/Services/DashboardService.cs))

ড্যাশবোর্ডে এখন কোনো হার্ডকোড নমুনা সংখ্যা বা নকল টাস্ক দেখানো হয় না; প্রতিটি সংখ্যা সরাসরি SQLite থেকে আসে:

1. **Welcome & Identity Banner:** সক্রিয় ছাত্র প্রোফাইল (`Nishan Rahman · StudentId · Department · Semester`) এবং `IDatabaseInitializer.LastStatus` (`Connected · 8 tables · 1 migration(s)`) দেখায়।
2. **4 Live Summary KPI Cards (`SummaryCard`):**
   - `Enrolled Courses`: মোট কোর্স সংখ্যা ও মোট ক্রেডিট।
   - `Today's Classes`: আজকের মোট ক্লাস ও লাইভ স্ট্যাটাস (`In Progress`, `Next: CSE 3101...`, `All finished`, বা `No classes scheduled today`)।
   - `Overall Attendance`: `AttendanceCalculator`-এর weighted শতকরা (`80%` বা `N/A`)।
   - `Recorded Sessions`: মোট হাজিরা সেশন এবং সাপ্তাহিক রুটিন স্লটের সংখ্যা।
3. **Today's Schedule Card:** প্রকৃত `DateTime.Now` অনুসারে আজকের ক্লাস (`StartTime` অনুযায়ী সাজানো) ও empty state (`No Classes Today`)।
4. **Attendance Overview Card:** প্রতিটি কোর্সের `AttendanceSummaryCard` + progress bar + empty state (`No Attendance Logged Yet`)।
5. **Enrolled Courses & Honest Roadmap Cards:** যুক্ত কোর্সগুলোর তালিকা ও Phase 07/08 রোডম্যাপ স্ট্যাটাস (কোনো কাল্পনিক Assignments বা Activity দেখানো হয়নি)।

---

## 2. How Dashboard Stays Synchronized

- `ServiceRegistration.cs`-এ `DashboardViewModel` **Transient** হিসেবে রেজিস্টার্ড — তাই ব্যবহারকারী `Courses`, `Class Routine`, বা `Attendance` আপডেট করে যখনই সাইডবার থেকে `Dashboard`-এ ফেরেন, `DashboardViewModel` স্বয়ংক্রিয়ভাবে `LoadDashboardAsync()` চালিয়ে তাজা SQLite ডাটা দেখায়।
- এছাড়া ড্যাশবোর্ডের ওপরে একটি **`Refresh Dashboard`** বাটন (`RefreshCommand`) রয়েছে।

---

## 3. Visual Previews (Light & Dark Themes)

![Dashboard Live Light Theme](../screenshots/dashboard-light.png)
![Dashboard Live Dark Theme](../screenshots/dashboard-dark.png)
