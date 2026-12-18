# SlimBrave Neo — WinUI 3

## العربي

واجهة أصلية بـ WinUI 3 لتطبيق SlimBrave Neo، بشكل ويندوز 11 وشريط عنوان متناسق مع الواجهة.
اللغة حسب لغة الجهاز افتراضيًا، وتقدر تختار عربي أو إنجليزي من داخل التطبيق ويحفظ اختيارك. العربي RTL كامل والإنجليزي LTR كامل.
تقرأ السياسات والبريسيتات من بيانات المشروع الأصلية، وتطبق على الريجستري مباشرة بدون PowerShell.
فيها قائمة جانبية مثل واجهة المطور: إعدادات جاهزة، وكل الخيارات، والتصنيفات السبعة، وDNS المشفر، وحول. وفيها بحث يشمل كل السياسات، ومفاتيح تبديل لكل سياسة مع وصفها وحالتها الحالية، وزر تطبيق وزر إزالة.

السياسات تنكتب في `HKLM\SOFTWARE\Policies\BraveSoftware\Brave`، فالتطبيق يطلب صلاحية مسؤول عند التطبيق أو الإزالة.
القوائم اللي مو من SlimBrave تنترك مثل ما هي.

### البناء

يحتاج .NET 8 SDK وأدوات C++ من Visual Studio على ويندوز:

```powershell
.\Build.ps1
```

الناتج ملف واحد `publish\win-x64\SlimBraveNeo.exe` بأيقونة التطبيق، أصغر بكثير من 153 ميجا. ملفات التطبيق كلها محزومة داخله ويفكها المشغّل عند أول تشغيل في مجلد المستخدم. بيئة .NET وWindows App SDK ما هي مضمنة فيه؛ المشغّل يفحصها ويثبت الناقص رسميًا من مايكروسوفت، وبعدها يشتغل التطبيق. الإصدارات الجاهزة في Releases تنزل الـexe لحاله.

---

## English

Native WinUI 3 interface for SlimBrave Neo, Windows 11 look, title bar matching the app.
Language follows the device by default; pick Arabic or English inside the app and it remembers your choice. Arabic is full RTL, English is full LTR.
Reads policies and presets from the project's own data and applies them straight to the registry, no PowerShell.
Sidebar like the developer's interface: Quick Presets, All Options, the seven categories, DNS Over HTTPS, and About. Search spans every policy; a toggle per policy with its description and live state, Apply and Remove.

Policies are written to `HKLM\SOFTWARE\Policies\BraveSoftware\Brave`, so the app asks for administrator rights on Apply or Remove.
List policies SlimBrave did not write are left alone.

### Build

Needs the .NET 8 SDK and Visual Studio C++ tools on Windows:

```powershell
.\Build.ps1
```

Output is one `publish\win-x64\SlimBraveNeo.exe` with the app icon, much smaller than 153 MB. All app files are packed inside it and the launcher extracts them into the user folder on first run. The .NET and Windows App SDK runtimes are not bundled; the launcher checks for them and installs anything missing officially from Microsoft, then starts the app. Releases ship the exe alone.
