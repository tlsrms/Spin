"""Chapter 4: outer-orbit flicks, followed by holds on the newly selected primary.

J/I here denote primary/secondary roles. Every resolved flick swaps those roles,
including misses. The inner orbit stays on F; E starts in Chapter 5.
"""

from dataclasses import dataclass
from functools import lru_cache

from chapter_arrangements import KEY_LANES, Note as BaseNote, Song, benchmark, peak_rate, pitch


@dataclass(frozen=True)
class Note(BaseNote):
    flick: bool = False


SONGS = (
    Song(4,1,1,"FirstReversal","FIRST REVERSAL",112,62,"major",(0,3,4,1),(0,2,1,4,3,2,5,0),"drive_pop","marimba",("intro","verse","answer","build","drop","final"),"Follow J-to-I flicks, then play the newly selected primary key."),
    Song(4,1,2,"AmberTurn","AMBER TURN",116,57,"dorian",(0,5,1,4),(2,0,3,2,4,1,2,0),"drive_funk","rhodes",("intro","verse","build","drop","answer","final"),"Switch the outer primary between J and I with clear recovery beats."),
    Song(4,1,3,"MirrorStep","MIRROR STEP",120,65,"minor",(0,2,6,3),(0,3,4,2,1,4,2,-1),"drive_disco","guitar",("intro","verse","answer","build","drop","final"),"Keep the F pulse steady as the outer orbit changes direction."),
    Song(4,1,4,"ReversalSpark","REVERSAL SPARK",124,60,"major",(0,4,5,2),(4,2,0,1,3,5,4,0),"drive_pop","piano",("intro","verse","answer","build","drop","bridge","build","final"),"Resolve short switching phrases into bright F-plus-primary chorus accents."),
    Song(4,2,1,"SwappedAnchor","SWAPPED ANCHOR",128,59,"minor",(0,6,3,5),(0,1,4,2,3,1,2,0),"drive_trance","strings",("intro","verse","build","drop","answer","final"),"Hold I after a flick, with J answers beneath the sustained melody."),
    Song(4,2,2,"RedlineRelay","REDLINE RELAY",132,64,"dorian",(0,3,1,6),(3,4,2,0,2,5,3,1),"drive_breaks","marimba",("intro","verse","answer","build","drop","final"),"Trade F and the shifted outer primary, then release into a flick."),
    Song(4,2,3,"TwinCompass","TWIN COMPASS",136,67,"minor",(0,5,2,4),(0,4,3,5,2,1,3,0),"drive_rock","guitar",("intro","verse","build","drop","bridge","answer","final"),"Combine outer-key chords, short holds and deliberate reversals."),
    Song(4,2,4,"ShiftedCurrent","SHIFTED CURRENT",138,58,"harmonic",(0,4,3,6),(0,2,5,4,2,3,1,-1),"drive_anthem","piano",("intro","verse","build","drop","bridge","answer","build","final"),"Carry switched-key holds and main-orbit chords through a rising chorus."),
    Song(4,3,1,"OrbitCrossover","ORBIT CROSSOVER",140,61,"minor",(0,2,5,3),(2,3,0,4,5,2,1,0),"drive_funk","rhodes",("intro","verse","answer","build","drop","bridge","final"),"Alternate short eighth-note runs with readable flick-and-hold phrases."),
    Song(4,3,2,"ScarletAcceleration","SCARLET ACCELERATION",144,66,"dorian",(0,6,4,1),(0,3,2,4,6,3,4,1),"drive_chip","chip",("intro","verse","build","drop","bridge","answer","final"),"Accelerate alternating hands while preserving a full beat after each flick."),
    Song(4,3,3,"StarboardSurge","STARBOARD SURGE",146,63,"major",(0,5,4,2),(4,1,3,5,4,2,0,2),"drive_rock","guitar",("intro","verse","answer","build","drop","bridge","build","final"),"Join switched holds, outer-key chords and driving F-primary relays."),
    Song(4,3,4,"PolarisRally","POLARIS RALLY",148,62,"major",(0,3,5,4,0,6,2,4),(0,4,2,5,3,6,4,0),"drive_anthem","strings",("intro","verse","answer","build","drop","bridge","answer","build","drop","peak","final","outro"),"Unite the chapter's reversals, shifted holds and chorus chords in two full drops."),
)

LEVELS = (
    (1,"REVERSAL SPARK","112-124 BPM. Read isolated J/I flicks, then follow the new primary into chorus chords."),
    (2,"SHIFTED CURRENT","128-138 BPM. Sustain the switched primary while the other outer key answers."),
    (3,"POLARIS RALLY","140-148 BPM. Combine reversals, holds and driving relays at Gravity Drive intensity."),
)


def rank(song):
    return (song.level - 1) * 4 + song.index


@lru_cache(maxsize=None)
def score(song):
    notes = []
    difficulty = rank(song)
    for part, section in enumerate(song.sections):
        quiet = section in ("intro", "bridge", "outro")
        chorus = section in ("drop", "peak", "final")
        local = []
        melody = 0
        for bar in range(4):
            if quiet:
                beats = (0, 2)
            elif difficulty <= 2:
                beats = (0, 1, 2, 3) if bar % 2 else (0, 2, 3)
            elif difficulty <= 4:
                beats = (0, .5, 1, 2, 3) if chorus or difficulty == 4 and bar == 3 else (0, 1, 2, 3)
            elif difficulty <= 6:
                beats = (0, .5, 1, 2, 2.5, 3) if chorus else (0, 1, 2, 3)
            elif difficulty <= 8:
                beats = (0, .5, 1, 1.5, 2, 3) if chorus or bar % 2 else (0, 1, 2, 3)
            elif difficulty <= 10:
                beats = (0, .5, 1, 1.5, 2, 2.5, 3) if chorus else (0, .5, 1, 2, 2.5, 3)
            else:
                beats = (0, .5, 1, 1.5, 2, 2.5, 3, 3.5) if chorus else (0, .5, 1, 1.5, 2, 3)
            for beat in beats:
                key = ("FJ" if chorus or difficulty >= 7 else "FJJF")[melody % (2 if chorus or difficulty >= 7 else 4)]
                degree = song.motif[(melody + bar + part * 2) % 8]
                if section == "answer":
                    degree += 2
                local.append(Note(part * 16 + bar * 4 + beat, key, pitch(song, degree)))
                melody += 1

        if not quiet:
            # Reversals land at a phrase boundary with one clear beat on either side.
            flick_beat = part * 16 + (8 if song.level == 1 else 0)
            local = [n for n in local if abs(n.beat - flick_beat) >= 1]
            notes = [n for n in notes if not (n.key != "F" and flick_beat - 1 < n.beat < flick_beat)]
            local.append(Note(flick_beat, "J", pitch(song, song.motif[0]), flick=True))
            if song.level >= 2:
                head = part * 16 + 2
                length = 1 if difficulty <= 6 else 2
                local = [n for n in local if not (n.key == "J" and head <= n.beat <= head + length + .25)]
                local.append(Note(head, "J", pitch(song, song.motif[2]), length))
                for offset in range(1, length + 1):
                    time = head + offset - .5
                    local = [n for n in local if n.beat != time]
                    local.append(Note(time, "I", pitch(song, song.motif[offset] + 2)))
            if difficulty >= 4 and chorus:
                for accent in ((12,) if difficulty <= 8 else (8, 12)):
                    time = part * 16 + accent
                    local = [n for n in local if n.beat != time]
                    degree = song.motif[int(accent) // 2 % 8]
                    local.extend((Note(time, "F", pitch(song, degree)), Note(time, "J", pitch(song, degree + 2))))
            if difficulty >= 7 and section in ("answer", "peak", "final"):
                time = part * 16 + 14
                local = [n for n in local if n.beat != time]
                local.extend((Note(time, "J", pitch(song, song.motif[6])), Note(time, "I", pitch(song, song.motif[6] + 2))))
        notes.extend(local)
    return tuple(sorted(notes, key=lambda n: (n.beat, KEY_LANES[n.key], n.key == "I")))


def chart(song):
    return [(n.beat, KEY_LANES[n.key]) for n in score(song)]


def metrics(song):
    notes = score(song)
    flicks = sum(n.flick for n in notes)
    holds = [n for n in notes if n.duration]
    seconds = song.duration
    # A flick needs a second press; a hold also reserves a finger for its duration.
    times = [n.beat * 60 / song.bpm for n in notes for _ in range(2 if n.flick else 1)]
    nps = len(times) / seconds
    hold_load = sum(n.duration for n in holds) / song.end_beat
    # shortcut: reading difficulty is estimated from press/hold load, recalibrate after human playtests.
    return {"stage": f"4-{song.level}-{song.index}", "stem": song.stem, "title": song.title, "bpm": song.bpm,
            "notes": len(notes), "flicks": flicks, "holds": len(holds), "seconds": round(seconds, 2),
            "presses_per_second": round(nps, 3), "peak_1s": peak_rate(times, 1),
            "difficulty": round(nps + hold_load * song.bpm / 60, 3)}


def validate_score():
    previous = 0
    for song in SONGS:
        notes = score(song)
        reserved = [[0., 0.], [0., 0.]]
        seen = set()
        for n in notes:
            lane, role = KEY_LANES[n.key], int(n.key == "I")
            assert (n.beat, lane, role) not in seen, (song.stem, n)
            seen.add((n.beat, lane, role))
            assert n.key in "FJI" and 0 <= n.beat < song.end_beat
            assert not n.flick or n.key == "J" and not n.duration
            assert not n.duration or role == 0 and n.beat + n.duration < song.end_beat
            time = n.beat * 60 / song.bpm
            occupied = max(reserved[lane]) if n.flick else reserved[lane][role]
            assert not occupied or time - .05 > occupied, (song.stem, "reserved input", n)
            if n.duration:
                reserved[lane][role] = (n.beat + n.duration) * 60 / song.bpm
            elif n.flick:
                reserved[lane] = [time + .05 + .12] * 2
                assert all(abs(other.beat - n.beat) >= 1 for other in notes if other is not n and other.key != "F"), (song.stem, n)
        data = metrics(song)
        assert data["difficulty"] > previous, (song.stem, data, previous)
        previous = data["difficulty"]
        assert data["peak_1s"] <= benchmark()["peak_1s"] + 1, (song.stem, data)
    ratio = metrics(SONGS[-1])["difficulty"] / benchmark()["nps"]
    assert .95 <= ratio <= 1.12, ("Finale vs 1-5-5", ratio)
