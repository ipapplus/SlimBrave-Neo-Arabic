"""Regression coverage for the Arabic Windows presentation layer.

These checks compare the localized adapter against upstream policy tables and
the six shipped presets so display text cannot change persisted behavior.
"""

import json
import pathlib
import re
import subprocess
import xml.etree.ElementTree as ET

from test_slimbrave import (
    ROOT,
    _PS1_FEATURE_RE,
    _PS1_PRESET_RE,
    _PS1_PRESETS_MARKER,
    _parse_ps1_choices,
    _parse_ps1_value,
    _ps1_embedded_presets,
    _ps1_feature_rows,
)


PS1 = ROOT / "SlimBrave.ps1"
CATALOG = ROOT / "Localization" / "ar.json"


def _source_rows(text):
    rows = {}
    for match in _PS1_FEATURE_RE.finditer(text):
        rows[(match.group(1), match.group(2))] = (
            _parse_ps1_value(match.group(3)),
            match.group(4),
            _parse_ps1_choices(match.group(5)),
        )
    return rows


def _source_presets(text):
    start = text.index(_PS1_PRESETS_MARKER)
    return {name: json.loads(body) for name, body in _PS1_PRESET_RE.findall(text[start:])}


def _upstream_ps1():
    return subprocess.run(
        ["git", "show", "HEAD:SlimBrave.ps1"],
        cwd=ROOT,
        check=True,
        capture_output=True,
        text=True,
        encoding="utf-8",
    ).stdout


def _lookup(tree, key):
    if key in tree:
        return tree[key]
    value = tree
    for part in key.split("."):
        if not isinstance(value, dict) or part not in value:
            return None
        value = value[part]
    return value


def test_arabic_catalog_covers_every_windows_policy_and_choice():
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    rows = _ps1_feature_rows()
    assert set(catalog["features"]) == {name for name, _ in rows}
    for name, translation in catalog["features"].items():
        assert translation["label"].strip()
        assert translation["description"].strip()
        assert re.search(r"[\u0600-\u06ff]", translation["label"]), name
        assert re.search(r"[\u0600-\u06ff]", translation["description"]), name

    choice_labels = {
        label
        for _, _, choices in rows.values()
        if choices
        for label, _ in choices
    }
    assert choice_labels <= set(catalog["choices"])
    assert all(re.search(r"[\u0600-\u06ff]", catalog["choices"][label]) for label in choice_labels)


def test_all_six_presets_keep_upstream_names_and_policy_values():
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    current = _ps1_embedded_presets()
    upstream = _source_presets(_upstream_ps1())
    assert len(current) == 6
    assert set(catalog["presets"]) == set(current) == set(upstream)
    assert current == upstream
    for preset in catalog["presets"].values():
        assert preset["name"].strip()
        assert preset["description"].strip()
        assert re.search(r"[\u0600-\u06ff]", preset["name"])
        assert re.search(r"[\u0600-\u06ff]", preset["description"])


def test_policy_identifiers_values_choices_and_categories_match_upstream():
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    current_text = PS1.read_text(encoding="ascii")
    upstream = _upstream_ps1()
    assert _source_rows(current_text) == _source_rows(upstream)
    categories = re.findall(r'@\{ Name = "([^"]+)";\s+Features =', current_text)
    assert len(categories) == 7
    assert set(catalog["categories"]) == set(categories)
    assert all(re.search(r"[\u0600-\u06ff]", text) for text in catalog["categories"].values())


def test_every_static_translation_key_exists_and_source_stays_ascii():
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    source = PS1.read_text(encoding="ascii")
    keys = set(re.findall(r"\bT\s+'([^']+)'", source))
    missing = sorted(key for key in keys if _lookup(catalog["ui"], key) is None)
    assert not missing, f"missing UI translations: {missing}"
    assert PS1.read_bytes().isascii()
    assert catalog["meta"]["direction"] == "rtl"


def test_rtl_layout_and_ltr_technical_entry_are_wired():
    source = PS1.read_text(encoding="ascii")
    assert "$form.RightToLeft=[System.Windows.Forms.RightToLeft]::Yes" in source
    assert "RightToLeftStringFormat" not in source
    assert "$rail.Location=New-Object System.Drawing.Point (S 930),0" in source
    assert "$page.Location=New-Object System.Drawing.Point (S 10),(S 80)" in source
    assert "$tmpl.RightToLeft=[System.Windows.Forms.RightToLeft]::No" in source
    assert "DirectionRightToLeft" in source
    assert "[char]0x200E" in source
    assert "$script:SFw.Alignment=[System.Drawing.StringAlignment]::Near" in source
    assert "SetCueBanner($script:searchBox.Handle,(T 'searchHint'))" in source


def test_arabic_action_labels_are_centered_in_rtl_rectangles():
    source = PS1.read_text(encoding="ascii")
    assert "$script:SFcenter.Alignment=[System.Drawing.StringAlignment]::Center" in source
    assert "$script:SFcenter.LineAlignment=[System.Drawing.StringAlignment]::Center" in source
    assert "DrawString($s.Tag.Display,$script:btnFont,$tb,$buttonText,$script:SFcenter)" in source
    assert "DrawString($loadText,$script:btnFont,$lb,$br,$script:SFcenter)" in source
    assert "DrawString($glyph,$script:iconFont,$ib,(S 210),(S 8),$script:SF)" not in source


def test_source_archive_keeps_project_directory_structure():
    build = (ROOT / "Build-Arabic.ps1").read_text(encoding="ascii")
    assert "ZipFileExtensions]::CreateEntryFromFile" in build
    assert ".Replace('\\', '/')" in build
    assert '"Localization/ar.json"' in build
    assert '"launcher/Program.cs"' in build
    assert '"tests/test_arabic_localization.py"' in build


def test_launcher_manifest_declares_windows_10_compatibility():
    manifest = ET.parse(ROOT / "launcher" / "app.manifest").getroot()
    namespace = "{urn:schemas-microsoft-com:compatibility.v1}"
    compatibility = manifest.find(f"{namespace}compatibility")
    assert compatibility is not None
    application = compatibility.find(f"{namespace}application")
    assert application is not None
    supported = application.find(f"{namespace}supportedOS")
    assert supported is not None
    assert supported.attrib["Id"] == "{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"


def test_import_export_use_the_fully_localized_json_picker():
    source = PS1.read_text(encoding="ascii")
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    assert "function Show-ArFilePicker" in source
    assert 'Show-ArFilePicker -Owner $owner -Save' in source
    assert 'Show-ArFilePicker -Owner $owner' in source
    assert "System.Windows.Forms.SaveFileDialog" not in source
    assert "System.Windows.Forms.OpenFileDialog" not in source
    for key in (
        "folderPath", "navigate", "up", "newFolder", "fileName", "fileType",
        "folder", "jsonFile", "open", "save", "cancel", "jsonOnly",
    ):
        assert catalog["ui"]["fileDialog"][key].strip(), key
