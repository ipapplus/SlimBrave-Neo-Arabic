# Arabic localization

`ar.json` contains all user-visible Arabic text. Policy names, registry value
names, preset JSON fields, DNS modes, and state keys remain in the upstream
English form and are used only as lookup keys or technical values.

## Writing and terminology

- Use concise, clear Modern Standard Arabic with action-oriented labels.
- Use **سياسة** for policy, **إعداد جاهز** for preset, and **غير مُدار** for
  unmanaged state throughout the interface.
- Keep product and technical names such as Brave, Chromium, DNS, HTTPS, URL,
  and registry identifiers readable in Latin script.
- Prefer natural Arabic phrasing over literal translations of English syntax.
- Keep button labels short; place detail and recovery guidance in descriptions,
  status text, or dialogs.

## Right-to-left and technical text

The Windows Forms layout places navigation on the right and settings controls
on the left. Arabic drawing uses right-to-left string formats. Technical words,
policy identifiers, URLs, file names, and registry paths receive Unicode
directional marks so mixed Arabic/English text remains readable. DNS input
stays left-to-right.

## Quality checks

Run `python -m pytest -q` from the project directory. The localization tests
verify complete policy/category/choice coverage, compare all six preset values
with the upstream source, ensure internal policy data matches upstream, and
check RTL and LTR presentation wiring. `SlimBrave.ps1` stays ASCII for Windows
PowerShell 5.1; Arabic glyphs are loaded from this UTF-8 catalog.

UX-ARABY guided Arabic UX writing, terminology, mixed-direction text, and RTL
review. AMS-LOCALIZATION guided consistent terminology and linguistic QA; its
subtitle timing and subtitle-file tools do not apply to this settings
application. Craft Anything was inspected separately; its Windows package
checks informed the x64 PE and GUI-subsystem verification in the build script.
