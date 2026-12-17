# SlimBrave Neo — WinUI 3

## العربي

واجهة أصلية بـ WinUI 3 لتطبيق SlimBrave Neo، بشكل ويندوز 11 وشريط عنوان متناسق مع الواجهة.
اللغة حسب لغة الجهاز افتراضيًا، وتقدر تختار عربي أو إنجليزي من داخل التطبيق ويحفظ اختيارك. العربي RTL كامل والإنجليزي LTR كامل.
تقرأ السياسات والبريسيتات من بيانات المشروع الأصلية، وتطبق على الريجستري مباشرة بدون PowerShell.
فيها بحث، واختيار بريسيت، ومفاتيح تبديل لكل سياسة مع وصفها وحالتها الحالية، وDNS مشفر، وزر تطبيق وزر إزالة.

السياسات تنكتب في `HKLM\SOFTWARE\Policies\BraveSoftware\Brave`، فالتطبيق يطلب صلاحية مسؤول عند التطبيق أو الإزالة.
القوائم اللي مو من SlimBrave تنترك مثل ما هي.

### البناء

يحتاج .NET 8 SDK على ويندوز:

```powershell
.\Build.ps1
```

الناتج ملف واحد `publish\win-x64\SlimBraveNeo.exe` بأيقونة التطبيق، يشتغل بضغطة ويفك احتياجاته في مجلد مؤقت أول مرة. الإصدارات الجاهزة في Releases تنزل الـexe لحاله.

---

## English

Native WinUI 3 interface for SlimBrave Neo, Windows 11 look, title bar matching the app.
Language follows the device by default; pick Arabic or English inside the app and it remembers your choice. Arabic is full RTL, English is full LTR.
Reads policies and presets from the project's own data and applies them straight to the registry, no PowerShell.
Search, preset picker, a toggle per policy with its description and live state, encrypted DNS, Apply and Remove.

Policies are written to `HKLM\SOFTWARE\Policies\BraveSoftware\Brave`, so the app asks for administrator rights on Apply or Remove.
List policies SlimBrave did not write are left alone.

### Build

Needs the .NET 8 SDK on Windows:

```powershell
.\Build.ps1
```

Output is a single `publish\win-x64\SlimBraveNeo.exe` with the app icon; it extracts its dependencies to a temp folder on first launch. Releases ship the exe alone.
