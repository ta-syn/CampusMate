# 09 — Manual End-to-End Test Checklist (Hands-On Guide — English + বাংলা)

> **সৎ যাচাই ও ম্যানুয়াল টেস্টিং চেকলিস্ট**  
> **Honest Disclosure:** Automated integration tests (`68/68`), Skia PNG pixel captures (`25`), and standalone binary launches passed cleanly (`LOG_BYTES=0`). **Live human desktop interaction (mouse clicking, trackpad scrolling, VoiceOver narration, and physical `Cmd+Q` restarts inside the window) stays marked `Not Manually Tested (Pending User Walkthrough)` until you test these `16` steps yourself.**

**বাংলা নির্দেশনা (ভাইভার আগে নিজের ম্যাক-এ যেভাবে টেস্ট করবেন):**  
নিচের কমান্ডটি চালিয়ে (অথবা `releases/CampusMate.app` ওপেন করে) প্রফেসরের সামনে দেখানোর আগে নিজে হাতে নিচের **১৬টি ধাপ** একবার মিলিয়ে দেখুন:

```bash
dotnet run --project /Users/nishan/CampusMate/CampusMate/CampusMate.csproj
```

---

## Student End-to-End Workflow Checklist (`Steps 01–16`)

| Step | Action in Live Desktop Window (লাইভ উইন্ডোতে কী করবেন?) | Expected Verified Result (কী দেখবেন?) | Current Honest Status |
|---|---|---|---|
| `01` | Launch app (`dotnet run` or `CampusMate.app`) | Main window opens to clean Dashboard (`0` fake placeholder counts; WAL + 8 tables active) *(নকল ডাটা ছাড়া পরিষ্কার ড্যাশবোর্ড খুলবে)* | Binary Launch Clean (`LOG_BYTES=0`) |
| `02` | Open **Student Profile**, enter Name, Email & ID, click Save | Profile card shows initials (`NR`), timestamps & formatted details *(প্রোফাইল কার্ড ও আদ্যক্ষর দেখাবে)* | Automated Only (`Not Manually Tested`) |
| `03` | Open **Courses**, create `CSE 3101`, `CSE 3205`, & empty `CSE 4000` | Course cards render cleanly; search, credit filter & sorts work immediately *(কোর্স কার্ড ও সার্চ-ফিল্টার কাজ করবে)* | Automated Only (`Not Manually Tested`) |
| `04` | Open **Class Routine**, test overlap vs back-to-back slots | Overlapping slot (`10:00`) shows red error; touching `10:30–12:00` saves cleanly *(কনফ্লিক্ট আটকাবে, পরপর ক্লাস সেভ হবে)* | Automated Only (`Not Manually Tested`) |
| `05` | Open **Attendance**, save Present/Absent/Late; pick same date | Duplicate `(Course, Date)` switches into Update mode; weighted `%` recalculates *(ওয়েটেড % আপডেট হবে)* | Automated Only (`Not Manually Tested`) |
| `06` | Open **Assignments**, create Pending, past-due & Submitted items | Past-due Pending shows red **Overdue** badge; Submitted stays green *(Submitted কখনো Overdue হবে না)* | Automated Only (`Not Manually Tested`) |
| `07` | Open **Exams**, add Midterm (`+5 days`) & past Quiz (`-2 days`) | Upcoming badge counts calendar days left; past quiz enters History *(আসন্ন কাউন্টডাউন ও অতীত ইতিহাস আলাদা দেখাবে)* | Automated Only (`Not Manually Tested`) |
| `08` | Open **Notes**, create Pinned + Independent note; search `"100%"` | Pinned stays on top; Reader opens full text; unsaved leave warns cleanly *(পিন, রিডার ও সেভ-সতর্কতা কাজ করবে)* | Automated Only (`Not Manually Tested`) |
| `09` | Open **Study Planner**, add Today & Next Week tasks; Complete/Reopen | `ProgressBar %` updates live; Prev/Next week switches Mon–Sun cleanly *(প্রগ্রেস বার ও সাপ্তাহিক বোর্ড কাজ করবে)* | Automated Only (`Not Manually Tested`) |
| `10` | Navigate back to **Dashboard** | All `8` KPI cards + Today classes/tasks + Notes reflect SQLite live *(সব ৮টি কার্ড লাইভ ডাটা দেখাবে)* | Automated Only (`Not Manually Tested`) |
| `11` | **Edit** saved records (Course name, Exam venue, Note body, Task date) | Edits overwrite cleanly without creating duplicate rows *(নতুন রো না বানিয়েই আপডেট সেভ হবে)* | Automated Only (`Not Manually Tested`) |
| `12` | Try deleting linked `CSE 3101` vs empty `CSE 4000` (with Note linked) | `CSE 3101` deletion safely blocked (`Restrict`); `CSE 4000` deletes keeping Note (`SetNull`)! *(সুরক্ষা কাজ করবে)* | Automated Only (`Not Manually Tested`) |
| `13` | Delete 1 Note & 1 StudyTask via confirmation modal | Selected record removes cleanly; Course stays untouched *(নিশ্চিতকরণ ডায়ালগ হয়ে ডিলিট হবে)* | Automated Only (`Not Manually Tested`) |
| `14` | Switch Light <-> Dark themes; search Bengali/wildcards; resize `920×600` | Instant smooth theme repaint, literal search matches, `0` clipped buttons *(থিম, বাংলা সার্চ ও ছোট স্ক্রিন ঠিক থাকবে)* | Automated Skia Only (`Not Manually Tested`) |
| `15` | Quit CampusMate completely (`Cmd+Q`) | App exits swiftly without hung background tasks or WAL locks *(কোনো ঝামেলা ছাড়াই অ্যাপ বন্ধ হবে)* | Not Manually Tested |
| `16` | Re-run CampusMate and inspect every section + Dashboard again | All remaining edits, pins & completions reload cleanly from SQLite *(রিস্টার্টের পরও সব তথ্য অক্ষত পাওয়া যাবে)* | Simulated Restart + Binary Verified (`Not Manually Tested`) |
