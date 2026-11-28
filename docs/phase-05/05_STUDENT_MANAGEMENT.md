# 05 — Student Profile Management (CampusMate)

এই ডকুমেন্টে **Phase 05 Student Profile Management** মডিউলটি কীভাবে কাজ করে, কেন এটি single active student profile হিসেবে ডিজাইন করা হয়েছে, এবং View, ViewModel, Service ও SQLite লেয়ার কীভাবে একসাথে কাজ করে তা **English + বাংলা**-তে বর্ণনা করা হয়েছে।

---

## 1. Module Overview & Single Active Profile Rule

CampusMate ব্যবহারকারীর নিজস্ব বিশ্ববিদ্যালয় প্রোফাইল সংরক্ষণ করে — এটি কোনো multi-user ডিরেক্টরি বা অ্যাডমিন লিস্ট নয়।
- **Entity & Additive Avatar Migration:** মূল কলামগুলো Phase 04-এর [Student.cs](../../CampusMate/Models/Student.cs) থেকে পুনর্ব্যবহৃত, এবং `v1.0.0`-এ অফলাইন প্রোফাইল পিকচার (`AvatarData BLOB`) ও পাসওয়ার্ড হ্যাশের জন্য `AddStudentAuthentication` ও `AddStudentAvatar` মাইগ্রেশন যুক্ত হয়েছে।
- **Single Profile Rule (`StudentService`):**
  - `GetActiveProfileAsync()` `Students` টেবিল থেকে `OrderBy(s => s.Id).FirstOrDefaultAsync()` করে একটিমাত্র active profile পড়ে।
  - কোনো প্রোফাইল না থাকলে UI-তে পরিষ্কার Empty State (`Create Student Profile`) দেখায়।
  - `CreateProfileAsync(...)` চালালে প্রথমেই `await context.Students.AnyAsync(...)` পরীক্ষা করে — ইতিমধ্যে প্রোফাইল থাকলে নতুন ডুপ্লিকেট প্রোফাইল তৈরি করতে দেয় না (`InputValidationException`)।

---

## 2. Key Files & Responsibilities

| Component | Exact Path | Role (কাজ) |
|---|---|---|
| Input DTO | [AcademicInputs.cs](../../CampusMate/Models/AcademicInputs.cs) | `StudentInput` immutable record যা ফর্ম ডাটা সার্ভিসে পৌঁছে দেয় |
| Validation Helper | [AcademicValidators.AuthAndProfile.cs](../../CampusMate/Services/AcademicValidators.AuthAndProfile.cs) | `ValidateStudent` ও `NormalizeStudent` (whitespace trim, email, format) |
| Service Contract | [IStudentService.cs](../../CampusMate/Services/IStudentService.cs) | `GetActiveProfileAsync`, `CreateProfileAsync`, `UpdateProfileAsync`, `DeleteProfileAsync` |
| SQLite Service | [StudentService.cs](../../CampusMate/Services/StudentService.cs) | `IDbContextFactory<CampusMateDbContext>` দিয়ে CRUD, unique conflict চেক ও `UpdateAvatarAsync` (`AvatarData BLOB`) |
| Avatar Picker & Codec | [ProfileImagePickerService.cs](../../CampusMate/Services/ProfileImagePickerService.cs), [AvatarImageCodec.cs](../../CampusMate/Services/AvatarImageCodec.cs) | ডিভাইস থেকে `PNG`/`JPG`/`WEBP`/`BMP` ছবি বেছে নিরাপদ `<= 256px` PNG বাইটে রূপান্তর |
| ViewModel | [ProfileViewModel.cs](../../CampusMate/ViewModels/ProfileViewModel.cs) | স্টেট, ফর্ম প্রপার্টি, কমান্ড, ছবি আপলোড/রিমুভ (শুধুমাত্র Edit Mode-এ), ইনলাইন ভ্যালিডেশন ও delete confirmation |
| Page View | [ProfileView.axaml](../../CampusMate/Views/Profile/ProfileView.axaml) | হেডার, ফিডব্যাক ব্যানার, লোডিং, এম্পটি স্টেট, কার্ড, ফর্ম ও কনফার্মেশন মডাল |
| Card Component | [StudentProfileCard.axaml](../../CampusMate/Views/Components/StudentProfileCard.axaml), [StudentAvatar.axaml](../../CampusMate/Views/Components/StudentAvatar.axaml) | Active প্রোফাইলের তথ্য, ছবি বা Initials ব্যাজ, Timestamps ও Edit/Delete বাটন |
| Form Component | [StudentProfileForm.axaml](../../CampusMate/Views/Components/StudentProfileForm.axaml) | Create/Edit মোড অনুসারে `Choose Photo...` / `Remove` অবতার কন্ট্রোল ও ৬টি `FormField` (সাবমিট সুরক্ষাসহ) |

---

## 3. UI States & User Workflow

1. **Initial Load:** `ProfileViewModel` চালু হওয়ার সাথে `LoadProfileAsync()` চালায় (`IsLoading = true` -> `<components:LoadingState />`)।
2. **Empty State (`ShowEmptyState`):** ডাটাবেসে প্রোফাইল না থাকলে `<components:EmptyState>` ও `"Create Student Profile"` বাটন দেখায়।
3. **Create Mode (`BeginCreate`):** খালি ফর্ম খোলে; সফল সেভের পর প্রোফাইল SQLite-এ সেভ হয় ও সবুজ ফিডব্যাক ব্যানার দেখায়।
4. **View Mode (`ShowProfileCard`):** প্রোফাইলের initials (যেমন `"NR"`), `Active Student` ব্যাজ, ৬টি মেটাডাটা রো এবং `CreatedAt` / `UpdatedAt` দেখায়।
5. **Edit Mode (`BeginEdit`):** ফর্মে বিদ্যমান তথ্য prefill করে (`IsEditMode = true`) এবং একই `Id`-তে `UpdatedAt` সহ আপডেট করে।
6. **Delete Confirmation (`RequestDelete` -> `ConfirmationDialog`):** সরাসরি ডিলিট না করে স্পষ্ট কনফার্মেশন চায়; `"Delete Profile"` দিলে তবেই SQLite থেকে মুছে Empty State-এ ফেরে।

---

## 4. Visual Preview (Light Theme)
![Student Profile Light Theme](../screenshots/profile-light.png)
