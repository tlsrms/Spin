"""Migrate authored charts to fixed F/E and J/I orbits without changing music or IDs."""

from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
BLUE = ".38, g: .68, b: 1"
ORANGE = ".95, g: .73, b: .38"
CHORD = 3


def normalize_orbits(notes):
    """Give every simultaneous judgement a visible circle on its own orbit."""
    result = list(notes)
    groups = {}
    for index, note in enumerate(result):
        groups.setdefault(note[0], []).append(index)
    for indices in groups.values():
        if len(indices) > 2:
            raise ValueError("At most two simultaneous notes can be shown on two orbits")
        if len(indices) == 2 and result[indices[0]][1] == result[indices[1]][1]:
            if any(result[index][3] == CHORD for index in indices):
                raise ValueError("A chord requires its orbit at that beat")
            # Preserve a hold's orbit and move the accompanying tap to the other circle.
            move = indices[0] if result[indices[1]][3] == 1 and result[indices[0]][3] == 0 else indices[1]
            beat, lane, key, kind, duration = result[move]
            result[move] = (beat, 1 - lane, key, kind, duration)
    return result


def format_notes(notes):
    text = ""
    for beat, lane, key, kind, duration in notes:
        text += f"  - beat: {beat:g}\n    lane: {lane}\n    key: {key}\n"
        if kind == 1:
            text += f"    kind: 1\n    durationBeats: {duration:g}\n"
        elif kind == CHORD:
            text += f"    kind: {CHORD}\n"
    return text


def rewrite_notes(text, notes):
    head, separator, _ = text.partition("  notes:\n")
    if not separator:
        raise ValueError("Missing notes array")
    return head + separator + format_notes(notes)


def chapter_one_stems():
    from generate_demo_content import guid
    from asset_paths import content_relative
    identities = set()
    for number in range(1, 6):
        text = (ROOT / f"Assets/GameData/Levels/Level{number}.asset").read_text(encoding="utf-8")
        identities.update(re.findall(r"^  - .*guid: (\w+)", text, re.M))
    return {p.stem for p in (ROOT / "Assets/GameData/Tracks").glob("*.asset")
            if guid(content_relative(p.name)) in identities}


def fix_visible_orbits():
    changes = []
    for path in (ROOT / "Assets/GameData/Tracks").glob("*.asset"):
        raw = path.read_bytes()
        text = raw.decode("utf-8").replace("\r\n", "\n")
        notes = read_notes(text)
        updated = rewrite_notes(text, normalize_orbits(notes))
        if updated != text:
            newline = "\r\n" if b"\r\n" in raw else "\n"
            changes.append((path, raw, updated.replace("\n", newline).encode("utf-8")))
    for path, raw, updated in changes:
        if path.read_bytes() != raw:
            raise ValueError("Chart changed while fixing visible orbits")
        path.write_bytes(updated)
    return len(changes)


def read_notes(text):
    """Return (beat, orbit, key slot, kind, duration)."""
    result = []
    for match in re.finditer(r"^  - beat: ([\d.]+)\n    lane: (\d+)\n((?:    [^\n]+\n)*)", text, re.M):
        fields = dict(re.findall(r"^    (\w+): ([\d.]+)$", match[3], re.M))
        result.append((float(match[1]), int(match[2]), int(fields.get("key", 0)),
                       int(fields.get("kind", 0)), float(fields.get("durationBeats", 0))))
    if not result:
        raise ValueError("Track has no readable notes")
    return result


def migrate_track(text):
    if "    firstKey:" in text:
        assert all(kind in (0, 1, CHORD) for _, _, _, kind, _ in read_notes(text))
        first = re.findall(r"^    firstKey: (\w+)$", text, re.M)
        second = re.findall(r"^    secondKey: (\w+)$", text, re.M)
        if first == ["F", "E"] and second == ["J", "I"]:
            before, separator, _ = text.partition("  notes:\n")
            before = re.sub(r"^    firstKey: E$", "    firstKey: J", before, flags=re.M)
            before = re.sub(r"^    secondKey: J$", "    secondKey: E", before, flags=re.M)
            notes = [(beat, key, lane, kind, duration) for beat, lane, key, kind, duration in read_notes(text)]
            return before + separator + format_notes(normalize_orbits(notes))
        if first != ["F", "J"] or second != ["E", "I"]:
            raise ValueError("Unknown fixed-orbit key pairs")
        return text
    before, separator, notes = text.partition("  notes:\n")
    if not separator:
        raise ValueError("Missing notes array")
    lanes_start = before.index("  lanes:\n")
    lane_blocks = list(re.finditer(r"^  - id: ([^\n]+)\n((?:    [^\n]+\n)*)", before[lanes_start:], re.M))
    if len(lane_blocks) != 2:
        raise ValueError("Expected two authored orbits")
    lanes = "  lanes:\n"
    for index, block in enumerate(lane_blocks):
        radius = re.search(r"^    radius: ([\d.]+)", block[2], re.M)
        if radius is None:
            raise ValueError("Missing orbit radius")
        keys = ("FE", "JI")[index]
        lanes += f"  - id: {block[1]}\n    firstKey: {keys[0]}\n    secondKey: {keys[1]}\n    radius: {radius[1]}\n"
        lanes += f"    color: {{r: {(BLUE, ORANGE)[index]}, a: 1}}\n"
    before = re.sub(r"^  flickWindowMs: [^\n]+\n", "", before[:lanes_start], flags=re.M) + lanes
    converted = ""
    count = 0
    for match in re.finditer(r"^  - beat: ([\d.]+)\n    lane: (\d+)\n((?:    [^\n]+\n)*)", notes, re.M):
        fields = dict(re.findall(r"^    (\w+): ([\d.]+)$", match[3], re.M))
        hand, orbit = int(match[2]), int(fields.get("keyRole", 0))
        kind = int(fields.get("kind", 0))
        if hand not in (0, 1) or orbit not in (0, 1) or kind not in (0, 1, 2):
            raise ValueError("Invalid legacy note")
        converted += f"  - beat: {match[1]}\n    lane: {hand}\n    key: {orbit}\n"
        if kind == 1:
            if "durationBeats" not in fields:
                raise ValueError("Hold without duration")
            converted += f"    kind: 1\n    durationBeats: {fields['durationBeats']}\n"
        count += 1
    if count != len(re.findall(r"^  - beat:", notes, re.M)) or not count:
        raise ValueError("Migration did not preserve every note")
    return before + separator + format_notes(normalize_orbits(read_notes(separator + converted)))


def migrate_tracks():
    changes = []
    for path in sorted((ROOT / "Assets/GameData/Tracks").glob("*.asset")):
        original = path.read_bytes()
        text = original.decode("utf-8").replace("\r\n", "\n")
        updated = migrate_track(text)
        if updated != text:
            newline = "\r\n" if b"\r\n" in original else "\n"
            changes.append((path, original, updated.replace("\n", newline).encode("utf-8")))
    # Validate every candidate before writing any chart.
    for path, original, updated in changes:
        if path.read_bytes() != original:
            raise ValueError(f"Track changed during conversion: {path.name}")
        path.write_bytes(updated)
    return len(changes)


if __name__ == "__main__":
    print(f"Converted {migrate_tracks()} tracks to fixed orbits.")
