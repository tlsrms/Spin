"""Numbered chapter assets with identities that survive chapter reordering."""

from asset_paths import content_path, content_relative
from dataclasses import dataclass
import re

from generate_demo_content import ROOT, guid


@dataclass(frozen=True)
class Chapter:
    number: int
    title: str
    identity: str

    @property
    def path(self):
        return content_relative(f"Chapter{self.number}.asset")

    @property
    def asset_guid(self):
        return guid(self.identity)


# Keep existing chapter GUIDs when moving their assets and metadata.
# New identities describe the chapter, not its current place in the catalog.
CHAPTERS = (
    Chapter(0, "DAWN ORBIT", "Assets/Spin/Content/DawnOrbitChapter.asset"),
    Chapter(1, "LUNAR CURRENT", "Assets/Spin/Content/LunarCurrentChapter.asset"),
    Chapter(2, "FIRST ORBIT", "Assets/Spin/Content/Chapter0.asset"),
    Chapter(3, "PRISM PARADE", "Assets/Spin/Content/Chapter1.asset"),
    Chapter(4, "GRAVITY DRIVE", "Assets/Spin/Content/GravityDriveChapter.asset"),
    Chapter(5, "PULSAR RIFT", "Assets/Spin/Content/PulsarRiftChapter.asset"),
)


def verify_guid(relative, expected=None):
    path = ROOT / (relative + ".meta")
    if not path.is_file():
        raise ValueError(f"Missing metadata: {relative}")
    match = re.search(r"^guid: ([0-9a-f]{32})$", path.read_text(encoding="utf-8"), re.M)
    if match is None or match[1] != (expected or guid(relative)):
        raise ValueError(f"Unexpected GUID: {relative}")


def register_catalog(text, number):
    chapter = CHAPTERS[number]
    match = re.search(r"^  chapters:\r?\n(?:  - \{[^\r\n]+\}\r?\n)*", text, re.M)
    if match is None:
        raise ValueError("Catalog must have a chapters array")
    refs = list(re.finditer(r"^  - .*guid: ([0-9a-f]{32})[^\r\n]*\r?\n", match.group(), re.M))
    count = sum(ref[1] == chapter.asset_guid for ref in refs)
    if count > 1:
        raise ValueError(f"Chapter {number} is registered more than once")
    if count:
        return text
    known_order = {item.asset_guid: item.number for item in CHAPTERS}
    insertion = match.end()
    for ref in refs:
        if known_order.get(ref[1], -1) > number:
            insertion = match.start() + ref.start()
            break
    newline = "\r\n" if "\r\n" in text else "\n"
    reference = f"  - {{fileID: 11400000, guid: {chapter.asset_guid}, type: 2}}{newline}"
    return text[:insertion] + reference + text[insertion:]


def write_chapter(number, stems):
    chapter = CHAPTERS[number]
    path = ROOT / chapter.path
    meta = ROOT / (chapter.path + ".meta")
    if meta.exists():
        verify_guid(chapter.path, chapter.asset_guid)
    references = "".join(f"  - {{fileID: 11400000, guid: {guid(content_relative(f'{stem}.asset'))}, type: 2}}\n"
                         for stem in stems)
    path.write_text(f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {guid('Assets/Scripts/Data/SpinChapter.cs')}, type: 3}}
  m_Name: Chapter{number}
  m_EditorClassIdentifier:
  number: {number}
  displayName: {chapter.title}
  tracks:
{references}""", encoding="utf-8")
    if not meta.exists():
        meta.write_text(f"""fileFormatVersion: 2
guid: {chapter.asset_guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 11400000
  userData:
  assetBundleName:
  assetBundleVariant:
""", encoding="utf-8")


def publish_chapter(number):
    path = content_path("StageCatalog.asset")
    original = path.read_bytes().decode("utf-8")
    updated = register_catalog(original, number)
    if original != updated:
        path.write_bytes(updated.encode("utf-8"))


def validate_chapter(number, stems, check_catalog=True):
    chapter = CHAPTERS[number]
    verify_guid(chapter.path, chapter.asset_guid)
    text = (ROOT / chapter.path).read_text(encoding="utf-8")
    if f"  number: {number}\n" not in text:
        raise ValueError(f"Incorrect chapter number: {chapter.path}")
    refs = re.findall(r"^  - .*guid: ([0-9a-f]{32})", text, re.M)
    if refs != [guid(content_relative(f"{stem}.asset")) for stem in stems]:
        raise ValueError(f"Chapter {number} has an incorrect track order")
    if check_catalog:
        catalog = content_path("StageCatalog.asset").read_bytes().decode("utf-8")
        if register_catalog(catalog, number) != catalog:
            raise ValueError(f"Chapter {number} is missing from the catalog")
