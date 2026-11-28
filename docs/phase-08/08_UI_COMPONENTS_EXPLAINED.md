# 08 — Reusable UI Components Explained (English + বাংলা)

> **Phase 08 পুনর্ব্যবহারযোগ্য UI কম্পোনেন্ট পরিচিতি**  
> Details the 4 domain `UserControl` components introduced in `CampusMate/Views/Components/` styled centrally with Light/Dark theme tokens.  
> *(বাংলা সারসংক্ষেপ: একই পাতায় হাজার লাইন XAML লিখে জটিলতা না বাড়িয়ে নোট কার্ড, নোট এডিটর, স্টাডি টাস্ক কার্ড ও টাস্ক ফর্ম—এই ৪টি আলাদা কম্পোনেন্ট বানিয়ে মূল ভিউ পরিষ্কার রাখা হয়েছে।)*

---

## 1. Component Inventory (কম্পোনেন্ট তালিকা)

| Component | Exact Files | Parent Screen | Responsibility & Behavior (EN + বাংলা) |
|---|---|---|---|
| **NoteCard** | [NoteCard.axaml](../../CampusMate/Views/Components/NoteCard.axaml) / [.axaml.cs](../../CampusMate/Views/Components/NoteCard.axaml.cs) | `NotesView` | Course/Independent pill, Pinned chip, Title, 1-line preview + Read/Pin/Edit/Delete actions *(নোটের সংক্ষিপ্ত কার্ড ও এক-ক্লিক অ্যাকশন)* |
| **NoteEditor** | [NoteEditor.axaml](../../CampusMate/Views/Components/NoteEditor.axaml) / [.axaml.cs](../../CampusMate/Views/Components/NoteEditor.axaml.cs) | `NotesView` | Optional Course selector, Pin toggle, Title, multiline editor (`AcceptsReturn="True"`), inline validation & discard confirm *(লিখতে বা এডিট করতে নিরাপদ ইনলাইন ফর্ম)* |
| **StudyTaskCard** | [StudyTaskCard.axaml](../../CampusMate/Views/Components/StudyTaskCard.axaml) / [.axaml.cs](../../CampusMate/Views/Components/StudyTaskCard.axaml.cs) | `StudyPlannerView` | Priority badge, dynamic status (`Pending`/`Due Today`/`Overdue`/`Completed`), due date, Complete/Reopen, Edit & Delete *(কাজের অবস্থা ও দ্রুত টিক চিহ্ন)* |
| **StudyTaskForm** | [StudyTaskForm.axaml](../../CampusMate/Views/Components/StudyTaskForm.axaml) / [.axaml.cs](../../CampusMate/Views/Components/StudyTaskForm.axaml.cs) | `StudyPlannerView` | Title, optional `CalendarDatePicker` + **Clear Date**, Priority buttons, Description & inline errors *(তারিখসহ বা তারিখ ছাড়াই নতুন টাস্ক ফর্ম)* |

---

## 2. Two Avalonia Binding Strategies (কেন ২ ধরনের ডাটা বাইন্ডিং?)

1. **Item Cards (`NoteCard`, `StudyTaskCard`) Inside `ItemsControl.ItemTemplate`:**  
   - Every list card receives the row DTO (`NoteListItem` / `StudyTaskListItem`) as `DataContext`, which doesn't own ViewModel commands (`TogglePinCommand`, `ReadNoteCommand`). Using `StyledProperty` exposes DTO text cleanly while ancestor syntax `$parent[ItemsControl].((vm:NotesViewModel)DataContext)...` invokes parent ViewModel commands type-safely!
   - *(বাংলা: প্রতিটি কার্ডের নিজস্ব ডাটা আইটেম থাকে, কিন্তু ডিলিট/পিন কমান্ড থাকে প্যারেন্ট পেজের ViewModel-এ—তাই `StyledProperty` ও `$parent` দিয়ে নিরাপদে সংযোগ দেওয়া হয়েছে।)*
2. **Inline Forms (`NoteEditor`, `StudyTaskForm`) Directly Inside Page Layout:**  
   - Outside item templates, forms inherit page `DataContext` directly (`x:DataType="vm:NotesViewModel"`), shrinking `NotesView.axaml` & `StudyPlannerView.axaml` dramatically while preserving compiled binding checks.
   - *(বাংলা: ফর্ম সরাসরি প্যারেন্ট ভিউমডেল শেয়ার করে, ফলে মূল ভিউ ফাইলগুলো ছোট ও পড়তে সহজ থাকে।)*
