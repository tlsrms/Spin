"""The authored music and difficulty plan for chapters 2 and 3."""

from dataclasses import dataclass, replace
from functools import lru_cache


KEY_LANES = {"F": 0, "E": 0, "J": 1, "I": 1}
SCALES = {
    "minor": (0, 2, 3, 5, 7, 8, 10), "major": (0, 2, 4, 5, 7, 9, 11),
    "dorian": (0, 2, 3, 5, 7, 9, 10), "harmonic": (0, 2, 3, 5, 7, 8, 11),
}
HANDS = ("FJJFJJFJ", "JFJJFJJF", "JJFJJFJF", "FJFJJFJJ")


@dataclass(frozen=True)
class Note:
    beat: float
    key: str
    midi: int
    duration: float = 0


@dataclass(frozen=True)
class Song:
    chapter: int
    level: int
    index: int
    stem: str
    title: str
    bpm: int
    root: int
    mode: str
    chords: tuple
    motif: tuple
    groove: str
    voice: str
    sections: tuple
    focus: str

    @property
    def end_beat(self):
        return len(self.sections) * 16

    @property
    def duration(self):
        return (self.end_beat + 4) * 60 / self.bpm

    @property
    def description(self):
        return f"{self.bpm} BPM / {self.groove.upper()}. {self.focus}"

    @property
    def seed(self):
        return self.chapter * 100 + self.level * 10 + self.index


@dataclass(frozen=True)
class Level:
    chapter: int
    number: int
    title: str
    description: str

    @property
    def path(self):
        return f"Assets/GameData/Levels/Chapter{self.chapter}Level{self.number}.asset"

    @property
    def stages(self):
        return tuple(s for s in SONGS if (s.chapter, s.level) == (self.chapter, self.number))


# Motifs are scale degrees, not transpositions of one shared tune.
SONGS = (
    Song(2,1,1,'CyanEcho','CYAN ECHO',100,62,'minor',(0, 5, 2, 6),(0, 1, 2, 4, 2, 1, 0, 0),'piano','piano',('intro', 'verse', 'answer', 'final'),'Read rare I taps between familiar main-key phrases.'),
    Song(2,1,2,'CrimsonAnswer','CRIMSON ANSWER',102,57,'dorian',(0, 3, 5, 4),(4, 3, 2, 1, 2, 0, -1, 0),'bossa','guitar',('verse', 'answer', 'verse', 'final'),'Read rare I taps between familiar main-key phrases.'),
    Song(2,1,3,'ParallelSteps','PARALLEL STEPS',104,65,'major',(0, 4, 5, 3),(0, 2, 4, 4, 5, 4, 2, 0),'chip','chip',('intro', 'verse', 'answer', 'bridge', 'final'),'Read rare I taps between familiar main-key phrases.'),
    Song(2,1,4,'DualHorizon','DUAL HORIZON',112,60,'minor',(0, 6, 3, 4),(0, 0, 3, 2, 1, 2, -1, 0),'drive_pop','marimba',('intro', 'verse', 'answer', 'build', 'drop', 'bridge', 'build', 'final'),'Read rare I taps, then finish with a brighter first chorus.'),
    Song(2,2,1,'RedThread','RED THREAD',118,67,'minor',(0, 2, 5, 4),(2, 3, 4, 6, 5, 4, 3, 2),'drive_funk','rhodes',('intro', 'verse', 'build', 'drop', 'answer', 'final'),'Hit J+I answers and F+J downbeats as the groove opens up.'),
    Song(2,2,2,'AmberRelay','AMBER RELAY',120,62,'dorian',(0, 3, 1, 4),(0, 2, 1, 3, 2, 4, 1, 0),'drive_disco','strings',('verse', 'build', 'drop', 'bridge', 'build', 'final'),'Hit J+I answers and F+J downbeats as the groove opens up.'),
    Song(2,2,3,'SignalWeave','SIGNAL WEAVE',122,64,'minor',(0, 5, 3, 6),(4, 4, 2, 3, 1, 2, 0, -1),'drive_breaks','guitar',('intro', 'verse', 'answer', 'build', 'drop', 'final'),'Hit J+I answers and F+J downbeats as the groove opens up.'),
    Song(2,2,4,'CrimsonCurrent','CRIMSON CURRENT',124,58,'harmonic',(0, 3, 6, 4),(0, 3, 4, 2, 5, 3, 1, 0),'drive_anthem','piano',('intro', 'verse', 'answer', 'build', 'drop', 'bridge', 'verse', 'build', 'drop', 'final', 'outro'),'Hit J+I answers and F+J downbeats as the groove opens up.'),
    Song(2,3,1,'RubySteps','RUBY STEPS',128,59,'minor',(0, 4, 6, 3),(0, 1, 4, 3, 2, 5, 4, 0),'drive_funk','piano',('intro', 'verse', 'answer', 'build', 'drop', 'bridge', 'final'),'Trade main-key relays and chord accents through builds, drops and a final reprise.'),
    Song(2,3,2,'ScarletFlow','SCARLET FLOW',130,66,'minor',(0, 5, 6, 2),(2, 4, 5, 4, 2, 1, 3, 2),'drive_chip','chip',('verse', 'answer', 'build', 'drop', 'bridge', 'build', 'final'),'Trade main-key relays and chord accents through builds, drops and a final reprise.'),
    Song(2,3,3,'SignalBloom','SIGNAL BLOOM',132,63,'dorian',(0, 3, 4, 1),(0, 2, 3, 5, 4, 2, 1, 0),'drive_breaks','marimba',('intro', 'verse', 'build', 'drop', 'bridge', 'answer', 'final'),'Trade main-key relays and chord accents through builds, drops and a final reprise.'),
    Song(2,3,4,'TwinSignalFinale','TWIN SIGNAL FINALE',138,57,'harmonic',(0, 6, 5, 4, 0, 3, 1, 4),(4, 2, 0, 1, 3, 2, -1, 0),'drive_anthem','strings',('intro', 'verse', 'answer', 'build', 'drop', 'bridge', 'answer', 'build', 'drop', 'peak', 'final', 'outro'),'Trade main-key relays and chord accents through builds, drops and a final reprise.'),
    Song(3,1,1,'FirstSustain','FIRST SUSTAIN',98,63,'major',(0, 3, 5, 1),(0, 2, 3, 2, 4, 3, 1, 0),'musicbox','musicbox',('intro', 'verse', 'answer', 'final'),'Learn short F/J holds in an uncluttered melody.'),
    Song(3,1,2,'AmberSustain','AMBER SUSTAIN',100,67,'dorian',(0, 1, 3, 6),(0, 1, 0, 2, 4, 3, 2, 0),'guitar','guitar',('verse', 'answer', 'verse', 'final'),'Learn short F/J holds in an uncluttered melody.'),
    Song(3,1,3,'AlternatingArcs','ALTERNATING ARCS',102,60,'minor',(0, 5, 1, 4),(2, 2, 4, 3, 5, 4, 2, 1),'strings','strings',('intro', 'verse', 'answer', 'bridge', 'final'),'Learn short F/J holds in an uncluttered melody.'),
    Song(3,1,4,'HeldHorizon','HELD HORIZON',110,65,'harmonic',(0, 2, 6, 4),(0, 3, 2, 1, 4, 2, 0, -1),'drive_pop','piano',('intro', 'verse', 'answer', 'build', 'drop', 'bridge', 'build', 'final'),'Learn short F/J holds, then carry them into a first upbeat chorus.'),
    Song(3,2,1,'LongerLight','LONGER LIGHT',116,62,'minor',(0, 6, 2, 5),(0, 1, 3, 4, 3, 5, 2, 0),'drive_trance','marimba',('intro', 'verse', 'build', 'drop', 'answer', 'final'),'Keep J held while I answers, then resolve into main-key chord accents.'),
    Song(3,2,2,'AmberAnchor','AMBER ANCHOR',118,59,'harmonic',(0, 4, 3, 1),(4, 5, 3, 4, 2, 1, 2, 0),'drive_funk','rhodes',('verse', 'build', 'drop', 'bridge', 'build', 'final'),'Keep J held while I answers, then resolve into main-key chord accents.'),
    Song(3,2,3,'OrbitCompanion','ORBIT COMPANION',120,57,'dorian',(0, 2, 4, 6),(0, 4, 3, 2, 1, 3, 2, 0),'drive_rock','flute',('intro', 'verse', 'answer', 'build', 'drop', 'final'),'Keep J held while I answers, then resolve into main-key chord accents.'),
    Song(3,2,4,'LinkedOrbits','LINKED ORBITS',122,64,'minor',(0, 3, 1, 5, 0, 6, 2, 4),(2, 3, 1, 2, 4, 5, 3, 2),'drive_trance','guitar',('intro', 'verse', 'answer', 'build', 'drop', 'bridge', 'verse', 'build', 'drop', 'final', 'outro'),'Keep J held while I answers, then resolve into main-key chord accents.'),
    Song(3,3,1,'WideArc','WIDE ARC',126,66,'minor',(0, 5, 2, 3),(0, 2, 1, 0, 3, 4, 2, 0),'drive_rock','guitar',('intro', 'verse', 'answer', 'build', 'drop', 'bridge', 'final'),'Ride long J sustains and I responses through a full two-drop finale.'),
    Song(3,3,2,'FullRevolution','FULL REVOLUTION',128,67,'minor',(0, 6, 4, 2),(0, 4, 5, 3, 4, 2, 1, 0),'drive_chip','musicbox',('verse', 'answer', 'build', 'drop', 'bridge', 'build', 'final'),'Ride long J sustains and I responses through a full two-drop finale.'),
    Song(3,3,3,'BalancedOrbit','BALANCED ORBIT',130,61,'dorian',(0, 4, 1, 6),(3, 2, 1, 3, 2, 4, 0, -1),'drive_trance','strings',('intro', 'verse', 'build', 'drop', 'bridge', 'answer', 'final'),'Ride long J sustains and I responses through a full two-drop finale.'),
    Song(3,3,4,'SustainedDawn','SUSTAINED DAWN',134,62,'major',(0, 4, 5, 3, 1, 5, 3, 4),(0, 1, 2, 5, 4, 3, 1, 0),'drive_anthem','piano',('intro', 'verse', 'answer', 'build', 'drop', 'bridge', 'answer', 'build', 'drop', 'peak', 'final', 'outro'),'Ride long J sustains and I responses through a full two-drop finale.'),
)

LEVELS = (
    Level(2,1,'DUAL HORIZON','100-112 BPM. Read rare I taps, then finish with a brighter first chorus.'),
    Level(2,2,'CRIMSON CURRENT','118-124 BPM. Hit J+I answers and F+J downbeats as the groove opens up.'),
    Level(2,3,'TWIN SIGNAL FINALE','128-138 BPM. Trade main-key relays and chord accents through builds, drops and a final reprise.'),
    Level(3,1,'FIRST SUSTAIN','98-110 BPM. Learn short F/J holds, then carry them into a first upbeat chorus.'),
    Level(3,2,'LINKED ORBITS','116-122 BPM. Keep J held while I answers, then resolve into main-key chord accents.'),
    Level(3,3,'SUSTAINED DAWN','126-134 BPM. Ride long J sustains and I responses through a full two-drop finale.'),
)


def pitch(song, degree):
    octave, step = divmod(degree, 7)
    return song.root + SCALES[song.mode][step] + octave * 12


CHORUSES = ("drop", "peak", "final")


def section_energy(song, section):
    energy = {"intro": .20, "verse": .45, "answer": .58, "build": .70,
              "drop": .88, "bridge": .18, "break": .18, "peak": 1, "final": .96, "outro": .10}[section]
    return energy * (1 if song.level >= 3 else .88 if song.level == 2 else .72)


def rhythm(song, bar, section):
    if section in ("bridge", "break", "outro"):
        return (0, 2)
    if song.level >= 2 and section in CHORUSES:
        if bar % 4 == 3:
            return (0, .5, 1, 2, 2.5, 3)
        if song.level == 3 and bar % 4 == 1 and song.index >= 3:
            return (0, 1, 1.5, 2, 3)
        return (0, 1, 2, 3)
    if song.level == 1:
        if song.index == 1:
            return (0, 2) if bar % 2 == 0 else (0, 2, 3)
        return (0, 1, 3) if (bar + song.index) % 2 else (0, 2, 3)
    if song.level == 2:
        return (0, 1, 2, 3)
    return (0, 1, 2, 3) if bar % 2 == 0 else (0, 1, 2, 2.5, 3)


def holds_for(song, part, section):
    if song.chapter != 3 or section in ("bridge", "break", "outro"):
        return ()
    if song.level == 1:
        if song.index == 1 and part == 0:
            return ()
        if song.index == 1 and part == 1:
            return ((0, "F", 1),)
        return ((0, "F", 1), (8, "J", 1))
    if song.level == 2:
        return ((0, "F", 1 if song.index == 1 else 2), (8, "J", 2 if song.index == 1 else 3))
    return ((0, "F", 2), (8, "J", 4))


def chords_for(song, part, section):
    if section in ("intro", "bridge", "break", "outro"):
        return ()
    if song.chapter == 2:
        if song.level == 1:
            return (12,) if song.index == 4 and section == "final" else ()
        if song.level == 2:
            return (12,)
        return (4, 12) if part % 2 == 0 else (12,)
    return (4,) if song.level == 3 and song.index >= 3 and part % 2 else ()


@lru_cache(maxsize=None)
def score(song):
    notes = []
    for part, section in enumerate(song.sections):
        local = []
        melody_index = 0
        for bar in range(4):
            for beat in rhythm(song, part * 4 + bar, section):
                degree = song.motif[melody_index % 8]
                if section == "answer" and melody_index % 8 < 4:
                    degree += 2
                key = HANDS[(song.seed + part) % 4][melody_index % 8]
                if song.level >= 2 and section in CHORUSES:
                    key = "FJ"[melody_index % 2]
                elif song.level >= 2 and section == "answer":
                    key = "FFJJFJFJ"[melody_index % 8]
                local.append(Note(part * 16 + bar * 4 + beat, key, pitch(song, degree)))
                melody_index += 1
        for beat, key, duration in holds_for(song, part, section):
            head = part * 16 + beat
            local = [n for n in local if n.beat != head and not
                     (n.key == key and head < n.beat < head + duration + .25)]
            if song.level == 1:
                local = [n for n in local if not head < n.beat < head + duration]
            local.append(Note(head, key, pitch(song, song.motif[int(beat) // 2 % 8]), duration))
            if key == "J" and song.level >= 2:
                pulses = (.5, 1.5) if duration == 2 else tuple(range(1, duration))
                for pulse in pulses:
                    time = head + pulse
                    local = [n for n in local if n.beat != time]
                    local.append(Note(time, "I", pitch(song, song.motif[int(pulse) % 8] + 2)))
        for beat in chords_for(song, part, section):
            time = part * 16 + beat
            local = [n for n in local if n.beat != time]
            degree = song.motif[(int(beat) // 2) % 8]
            local.extend((Note(time, "J", pitch(song, degree)), Note(time, "I", pitch(song, degree + 2))))
        if song.chapter == 2 and song.level == 3 and part % 2 == 1 and section not in ("bridge", "break", "outro"):
            for beat, key in ((0, "J"), (1, "I"), (2, "J")):
                time = part * 16 + beat
                local = [n for n in local if n.beat != time]
                local.append(Note(time, key, pitch(song, song.motif[int(beat)])))
        if song.level >= 2 and section in CHORUSES:
            beat = 0 if song.chapter == 2 else 14
            time = part * 16 + beat
            local = [n for n in local if n.beat != time]
            degree = song.motif[int(beat) // 2 % 8]
            local.extend((Note(time, "F", pitch(song, degree)), Note(time, "J", pitch(song, degree + 2))))
        notes.extend(local)
    notes.sort(key=lambda n: (n.beat, KEY_LANES[n.key], n.key == "I"))
    if song.chapter == 2:
        target_ratio = (.045, .075, .10)[song.level - 1] + song.index * .004
        target = round(len(notes) * target_ratio)
        existing = sum(n.key == "I" for n in notes)
        candidates = [i for i, n in enumerate(notes) if n.key == "J" and not n.duration
                      and n.beat >= (16 if song.level == 1 and song.index == 1 else 4)
                      and song.sections[int(n.beat // 16)] != "outro"
                      and not any(other.beat == n.beat and other.key in ("F", "I") for other in notes)]
        for j in range(max(0, target - existing)):
            desired = (j + 1) * song.end_beat / (target - existing + 1)
            options = [i for i in candidates if notes[i].key == "J"
                       and all(abs(notes[i].beat - n.beat) >= 3 for n in notes if n.key == "I")]
            if not options:
                break
            chosen = min(options, key=lambda i: abs(notes[i].beat - desired))
            notes[chosen] = replace(notes[chosen], key="I")
    return tuple(notes)


def chart(song):
    return [(n.beat, KEY_LANES[n.key]) for n in score(song)]


def key_roles(song):
    return [int(n.key == "I") for n in score(song)]


def secondary_notes(song):
    return [(n.beat, 1) for n in score(song) if n.key == "I"]


def hold_notes(song):
    return [(n.beat, KEY_LANES[n.key], n.duration) for n in score(song) if n.duration]


def peak_rate(times, seconds):
    return max(sum(time <= other < time + seconds - 1e-7 for other in times) for time in times) / seconds


@lru_cache(maxsize=1)
def benchmark():
    import re
    import wave
    from asset_paths import content_path
    text = content_path("GravityDrive.asset").read_text(encoding="utf-8")
    bpm = float(re.search(r"^  bpm: ([\d.]+)", text, re.M)[1])
    times = [float(b) * 60 / bpm for b in re.findall(r"^  - beat: ([\d.]+)", text, re.M)]
    with wave.open(str(content_path("GravityDrive.wav")), "rb") as audio:
        duration = audio.getnframes() / audio.getframerate()
    return {"reference": "1-5-5 GRAVITY DRIVE", "bpm": bpm, "nps": len(times) / duration,
            "peak_1s": peak_rate(times, 1), "peak_2s": peak_rate(times, 2)}


def metrics(song):
    notes = score(song)
    holds = [n for n in notes if n.duration]
    seconds = song.end_beat * 60 / song.bpm
    times = [n.beat * 60 / song.bpm for n in notes]
    held = sum(n.duration for n in holds) / song.end_beat
    support = sum(any(h.beat < n.beat < h.beat + h.duration and KEY_LANES[h.key] != KEY_LANES[n.key] for h in holds) for n in notes)
    auxiliary = sum(any(h.beat < n.beat < h.beat + h.duration and h.key == "J" and n.key == "I" for h in holds) for n in notes)
    chords = sum(any(n.key == "J" and n.beat == other.beat and other.key == "I" for other in notes) for n in notes)
    main_chords = sum(any(n.key == "F" and n.beat == other.beat and other.key == "J" for other in notes) for n in notes)
    nps = len(notes) / seconds
    return {"chapter": song.chapter, "level": song.level, "stage": song.index, "stem": song.stem, "title": song.title,
            "bpm": song.bpm, "notes": len(notes), "holds": len(holds), "secondary": len(secondary_notes(song)),
            "duration": round(song.duration, 2), "nps": round(nps, 3), "peak_1s": peak_rate(times, 1),
            "peak_2s": peak_rate(times, 2), "hold_load": round(held, 3), "support_taps": support,
            "hold_auxiliary_taps": auxiliary, "chords": chords, "main_chords": main_chords, "dual_hold_load": 0,
            "difficulty": round(nps + held * song.bpm / 60 + (support + auxiliary) / seconds * .25, 3)}


def validate_score(songs=SONGS):
    reference = benchmark()
    for song in songs:
        notes = score(song)
        identities = [(n.beat, n.key) for n in notes]
        assert len(identities) == len(set(identities)), song.stem
        assert all(n.key in KEY_LANES and 0 <= n.beat < song.end_beat for n in notes)
        times = sorted(set(n.beat for n in notes))
        assert all(b - a >= .5 for a, b in zip(times, times[1:])), song.stem
        assert sum(n.key in "FJ" for n in notes) >= len(notes) * .75, song.stem
        assert song.chapter == 3 or not any(n.duration for n in notes)
        for hold in (n for n in notes if n.duration):
            assert hold.key in "FJ" and hold.beat + hold.duration < song.end_beat
            assert not any(n is not hold and n.key == hold.key and hold.beat <= n.beat < hold.beat + hold.duration + .25 for n in notes), (song.stem, hold)
        data = metrics(song)
        assert song.bpm <= reference["bpm"]
        assert data["nps"] <= reference["nps"] * .85, (song.stem, data)
        assert data["peak_1s"] <= 5 and data["peak_2s"] <= 4.5, (song.stem, data)
        assert data["difficulty"] <= reference["nps"], (song.stem, data)
