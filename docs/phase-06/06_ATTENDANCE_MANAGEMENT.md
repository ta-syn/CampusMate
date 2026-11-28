# 06 — Attendance Management (CampusMate)

এই ডকুমেন্টে **Phase 06 Attendance Management** মডিউলের ডাটা মডেল, ডুপ্লিকেট সুরক্ষা (duplicate prevention), Update/Delete ওয়েব-মুক্ত ডেস্কটপ ফ্লো এবং ফিল্টারিং ব্যবস্থা **English + বাংলা**-তে বোঝানো হয়েছে।

---

## 1. Entity Reused & Supported Statuses

Phase 04-এর [Attendance.cs](../../CampusMate/Models/Attendance.cs) এবং [DatabaseEnums.cs](../../CampusMate/Models/DatabaseEnums.cs) পুনর্ব্যবহার করা হয়েছে (কোনো স্কিমা পরিবর্তন বা মাইগ্রেশনের প্রয়োজন হয়নি):
- **`CourseId` (`int` FK):** `Courses.Id`-এর সাথে `DeleteBehavior.Restrict`-এ যুক্ত।
- **`ClassDate` (`DateOnly`):** SQLite-এ `YYYY-MM-DD` `TEXT` হিসেবে থাকে।
- **`Status` (`AttendanceStatus`):** UI ও Phase 06 ভ্যালিডেশনে **`Present`**, **`Absent`** এবং **`Late`** সাপোর্ট করে (এবং Phase 04 `Excused = 4` backward compatibility-র জন্য enum-এ অক্ষত আছে)।
- **Composite Unique Index:** `IX_Attendances_CourseId_ClassDate` নিশ্চিত করে SQLite লেভেলেই একই কোর্স ও তারিখে দুটি সারি তৈরি হতে পারবে না।

---

## 2. How Duplicate Course + Date Entries Are Prevented (ডাবল সুরক্ষা)

1. **Smart Auto-Detection in `AttendanceViewModel`:** ব্যবহারকারী যখন `Course` বা `ClassDate` নির্বাচন করেন, `TriggerExistingRecordLookup()` পূর্বের অসমাপ্ত লুকআপ নিরাপদে বাতিল (`_lookupCts`) করে `_attendanceService.GetAttendanceForCourseAndDateAsync(courseId, date)` চালায়। রেকর্ড পাওয়া গেলে ফর্ম স্বয়ংক্রিয়ভাবে **Update Mode**-এ (`FormModeBadge = "Update Mode"`) চলে যায়, আগের Status ও Remarks লোড করে এবং `"Save Attendance"` বাটনটি `"Update Attendance"` হয়ে যায়!
2. **Repeated Save Click Safety:** প্রথমবার `CreateAttendanceAsync` সফল হওয়ার পর ViewModel `_editingAttendanceId` সেট করে `IsExistingRecordLoaded = true` করে দেয় — ফলে ব্যবহারকারী পরপর দুবার Save চাপলেও দ্বিতীয় ক্লিকে Update হয়, ডুপ্লিকেট INSERT ঘটে না।
3. **Database & Service Guard:** সরাসরি সার্ভিস API দিয়ে ডুপ্লিকেট পাঠালেও `AttendanceService.CreateAttendanceAsync` আগে `AnyAsync` চেক ও `IX_Attendances_CourseId_ClassDate` দিয়ে `DatabaseOperationException(DatabaseErrorKind.DuplicateRecord)` ছোঁড়ে।

---

## 3. Attendance History Filtering, Search & Actions

[AttendanceView.axaml](../../CampusMate/Views/Attendance/AttendanceView.axaml)-এ ইতিহাস দেখার জন্য রয়েছে:
- **Search (`HistorySearchText`):** CourseCode, CourseName, বা Remarks-এ `EF.Functions.Like` সার্চ।
- **Course Filter:** `"All Courses"` বা নির্দিষ্ট একটি কোর্স।
- **Status Filter (`AttendanceStatusFilter`):** `All`, `Present Only`, `Absent Only`, `Late Only`।
- **Date Filter (`CalendarDatePicker`):** নির্দিষ্ট দিনের হাজিরা দেখা (`PlaceholderText="Filter date"`)।
- **Sort Toggle:** `Date: Newest First` ↔ `Date: Oldest First`।
- **Edit & Delete:** `Edit` চাপলে রেকর্ডটি ওপরের ফর্মে লোড হয়; `Delete` চাপলে `<components:ConfirmationDialog>` নিশ্চিতকরণ নিয়ে কেবল `Attendance` row মুছে দিয়ে সাথে সাথে course-wise ও overall summary আপডেট করে (কোর্স অক্ষত থাকে)।

---

## 4. Visual Previews

![Attendance Tracker Light Theme](../screenshots/attendance-light.png)
![Attendance Tracker Dark Theme](../screenshots/attendance-dark.png)
