"""Five levels of E lessons and four-key combinations for the final galaxy."""

from collections import Counter
from dataclasses import dataclass
from functools import lru_cache

from chapter_arrangements import KEY_LANES, Level, Song, benchmark, peak_rate, pitch


@dataclass(frozen=True)
class Note:
    beat: float
    key: str
    midi: int
    duration: float = 0
    flick: bool = False


SONGS = (
    Song(5,1,1,'EmeraldSignal','EMERALD SIGNAL',100,64,'major',(0,3,4,5),(0,2,1,3,4,2,1,0),'drive_pop','piano',('intro','verse','answer','final'),'Meet E on its own after familiar F/J phrases.'),
    Song(5,1,2,'MintReply','MINT REPLY',104,60,'dorian',(0,5,3,1),(2,0,1,4,3,1,2,0),'drive_funk','rhodes',('intro','verse','answer','build','final'),'Answer with E and I, then resolve into clean two-key chords.'),
    Song(5,1,3,'VerdantSteps','VERDANT STEPS',108,67,'minor',(0,6,2,4),(0,3,2,4,1,2,-1,0),'drive_chip','chip',('intro','verse','answer','build','final'),'Add E+F accents and short F/J holds, with space between each new idea.'),
    Song(5,1,4,'EmeraldHorizon','EMERALD HORIZON',112,62,'major',(0,4,5,3,1,4,0,5),(4,2,0,2,3,5,4,0),'drive_disco','marimba',('intro','verse','answer','build','drop','bridge','build','final'),'Carry E/F and I/J answers into the first bright chorus.'),
    Song(5,2,1,'JadeAnchor','JADE ANCHOR',116,59,'minor',(0,3,6,4),(0,1,4,3,2,5,1,0),'drive_rock','guitar',('intro','verse','answer','build','drop','bridge','final'),'Hold F while E answers, then trade hands with J holds and I taps.'),
    Song(5,2,2,'CompanionGlow','COMPANION GLOW',120,65,'dorian',(0,2,5,1),(3,4,2,0,1,3,2,0),'drive_funk','rhodes',('intro','verse','answer','build','drop','bridge','build','final'),'Alternate held-key answers and E+F or I+J accents.'),
    Song(5,2,3,'ScarletOrbit','SCARLET ORBIT',124,61,'minor',(0,5,2,3),(0,2,4,3,5,2,1,0),'drive_breaks','marimba',('intro','verse','answer','build','drop','bridge','answer','final'),'Revisit J/I flicks while the inner E/F melody stays familiar.'),
    Song(5,2,4,'FourfoldBloom','FOURFOLD BLOOM',128,57,'harmonic',(0,6,5,4,2,3,1,4),(4,1,3,2,0,2,-1,0),'drive_anthem','piano',('intro','verse','answer','build','drop','bridge','answer','build','drop','final','outro'),'Combine companion answers, held notes and clear outer-orbit reversals.'),
    Song(5,3,1,'InnerSwitch','INNER SWITCH',130,63,'major',(0,4,1,5),(0,3,5,4,2,1,3,0),'drive_pop','marimba',('intro','verse','answer','build','drop','bridge','answer','final'),'Flick F to E in a clear gap, play E as the main key, then return to F.'),
    Song(5,3,2,'ViridianArc','VIRIDIAN ARC',132,66,'dorian',(0,3,1,6),(2,4,1,3,5,4,2,0),'drive_trance','strings',('intro','verse','answer','build','drop','bridge','answer','build','final'),'Sustain E after an inner flick and let F answer the held melody.'),
    Song(5,3,3,'MirroredCurrent','MIRRORED CURRENT',134,60,'minor',(0,2,6,3,0,5,1,4),(0,4,3,1,2,5,2,0),'drive_rock','guitar',('intro','verse','answer','build','drop','bridge','answer','build','final'),'Switch the inner and outer orbits in separate phrases, with recovery beats.'),
    Song(5,3,4,'AuroraRelay','AURORA RELAY',136,62,'major',(0,4,5,3,1,5,2,4),(0,2,5,4,3,1,2,0),'drive_anthem','rhodes',('intro','verse','answer','build','drop','bridge','answer','build','drop','peak','final','outro'),'Reunite both orbit swaps, companion taps and held-key answers in two drops.'),
    Song(5,4,1,'LuminousRelay','LUMINOUS RELAY',138,58,'dorian',(0,5,1,3),(2,5,3,4,1,2,0,1),'drive_funk','rhodes',('intro','verse','answer','build','drop','bridge','answer','final'),'Add short eighth-note pickups between four-key relay phrases.'),
    Song(5,4,2,'PrismaticReturn','PRISMATIC RETURN',140,64,'minor',(0,6,4,2),(0,1,3,5,2,4,1,0),'drive_chip','chip',('intro','verse','answer','build','drop','bridge','answer','build','final'),'Return to the hook with E/I holds and companion taps on swapped orbits.'),
    Song(5,4,3,'EventideDrive','EVENTIDE DRIVE',142,67,'minor',(0,3,2,5),(4,2,5,3,1,4,0,2),'drive_rock','guitar',('intro','verse','answer','build','drop','bridge','answer','build','drop','final','outro'),'Connect chord accents and short runs without crowding orbit swaps.'),
    Song(5,4,4,'ConvergentLight','CONVERGENT LIGHT',144,59,'major',(0,4,1,3,0,5,2,4),(0,3,2,5,4,6,2,0),'drive_disco','piano',('intro','verse','answer','build','drop','bridge','answer','build','drop','peak','final','outro'),'Rehearse the full control set near Gravity Drive intensity.'),
    Song(5,5,1,'RiftAwakening','RIFT AWAKENING',148,61,'harmonic',(0,2,5,4),(3,0,2,4,1,5,3,0),'drive_breaks','marimba',('intro','verse','answer','build','drop','bridge','answer','build','final'),'Enter the violet rift with longer relays and measured held-key answers.'),
    Song(5,5,2,'VioletCascade','VIOLET CASCADE',152,65,'minor',(0,6,1,3),(0,4,6,3,2,5,1,0),'drive_trance','strings',('intro','verse','answer','build','drop','bridge','answer','build','drop','final','outro'),'Ride flowing eighth-note choruses while both orbit primaries change.'),
    Song(5,5,3,'PulsarReunion','PULSAR REUNION',156,57,'dorian',(0,3,5,2,0,6,1,4),(2,0,4,3,6,5,2,1),'drive_rock','guitar',('intro','verse','answer','build','drop','bridge','answer','build','drop','peak','final','outro'),'Gather every combination in a faster two-drop rehearsal of the finale.'),
    Song(5,5,4,'SpinTogether','SPIN TOGETHER',160,62,'major',(0,4,5,3,2,5,1,4),(0,2,5,4,6,3,1,0),'drive_anthem','piano',('intro','verse','answer','build','drop','verse','answer','drop','bridge','break','answer','build','drop','peak','answer','build','final','outro'),'Bring E/F/I/J taps, two-key chords, holds and both orbit flicks together for the final reprise.'),
)

LEVELS = (
    Level(5,1,'EMERALD HORIZON','Learn E taps, E+F accents and short holds before the first chorus.'),
    Level(5,2,'FOURFOLD BLOOM','Hold the main key while its companion answers, then revisit outer-orbit flicks.'),
    Level(5,3,'AURORA RELAY','Introduce F/E flicks, sustain the new main key and alternate both orbit swaps.'),
    Level(5,4,'CONVERGENT LIGHT','Connect all four keys with chorus chords and short eighth-note relays.'),
    Level(5,5,'SPIN TOGETHER','The violet pulsar returns for a final four-key suite beyond Gravity Drive.'),
)


def stages(level):
    return tuple(song for song in SONGS if song.level == level.number)


def rank(song):
    return (song.level - 1) * 4 + song.index


@lru_cache(maxsize=None)
def score(song):
    notes = []
    main = ['F', 'J']
    pairs = ('FE', 'JI')
    difficulty = rank(song)

    def add(beat, lane, degree, *, secondary=False, duration=0, flick=False):
        key = next(k for k in pairs[lane] if k != main[lane]) if secondary else main[lane]
        notes.append(Note(beat, key, pitch(song, degree), duration, flick))
        if flick:
            main[lane] = next(k for k in pairs[lane] if k != key)

    for part, section in enumerate(song.sections):
        calm = section in ('intro', 'bridge', 'break', 'outro')
        chorus = section in ('drop', 'peak', 'final')
        swap = not calm and difficulty >= 7
        swap_lane = 1 if difficulty <= 8 else 0 if difficulty <= 10 else part % 2
        for bar in range(4):
            offset = part * 16 + bar * 4
            if calm:
                steps = (0, 2)
            elif difficulty <= 2:
                steps = (0, 2, 3) if bar % 2 == 0 else (0, 1, 2, 3)
            elif difficulty <= 8:
                steps = (0, .5, 1, 2, 3) if difficulty == 4 and chorus and bar == 3 else (0, 1, 2, 3)
            elif difficulty <= 12:
                steps = (0, .5, 1, 2, 3) if chorus or bar == 3 else (0, 1, 2, 3)
            elif difficulty <= 16:
                steps = (0, .5, 1, 2, 2.5, 3) if chorus or difficulty >= 15 and bar % 2 else (0, .5, 1, 2, 3)
            elif difficulty <= 18:
                steps = (0, .5, 1, 1.5, 2, 2.5, 3) if chorus or difficulty == 18 and bar == 3 else (0, .5, 1, 2, 2.5, 3)
            else:
                steps = (0, .5, 1, 1.5, 2, 2.5, 3, 3.5) if chorus else (0, .5, 1, 2, 2.5, 3)
            for step_index, step in enumerate(steps):
                lane = (bar + step_index + part) % 2
                degree = song.motif[(bar * 2 + step_index + part) % len(song.motif)]
                if swap and bar in (0, 2) and step == 0:
                    add(offset, swap_lane, degree, flick=True)
                    continue
                if swap and bar in (0, 2) and lane == swap_lane and step < 1:
                    continue
                # The last beat before a reversal also belongs to its recovery space.
                if swap and bar in (1, 3) and lane == swap_lane and step > 3:
                    continue
                hold_lane = (part + bar // 2) % 2
                hold_bar = not calm and (difficulty >= 5 and bar in (1, 3)
                                        or difficulty in (3, 4) and bar == 1)
                length = 2 if difficulty >= 5 else 1
                if hold_bar and step == 0:
                    add(offset, hold_lane, degree, duration=length)
                    if difficulty >= 13:
                        add(offset, 1 - hold_lane, degree + 2)
                    continue
                holding = hold_bar and step <= length
                if holding and lane == hold_lane:
                    if difficulty <= 4 or step == length:
                        lane = 1 - lane
                    else:
                        add(offset + step, lane, degree, secondary=True)
                        continue
                secondary = not calm and (step == 3 and bar % 2 == 0
                             or difficulty >= 5 and step == 1 and bar == 2)
                if difficulty == 1:
                    secondary = part > 0 and bar in (0, 2) and step == 3
                    if secondary:
                        lane = 0
                add(offset + step, lane, degree, secondary=secondary)
                if not calm and step == 2 and bar == 2 and difficulty >= 2:
                    # Two-key accents stay playable with two fingers, including same-orbit chords.
                    if difficulty >= 3:
                        add(offset + step, lane, degree + 2, secondary=not secondary)
                    else:
                        add(offset + step, 1 - lane, degree + 2)
    flicks = [n for n in notes if n.flick]
    notes = [n for n in notes if n.flick or all(KEY_LANES[n.key] != KEY_LANES[f.key]
             or abs(n.beat - f.beat) >= 1 for f in flicks)]
    return tuple(sorted(notes, key=lambda n: (n.beat, KEY_LANES[n.key], n.key)))


def key_roles(song):
    main = ['F', 'J']
    roles = []
    for note in score(song):
        lane = KEY_LANES[note.key]
        roles.append(int(note.key != main[lane]))
        if note.flick:
            main[lane] = next(k for k in ('FE', 'JI')[lane] if k != main[lane])
    return roles


def track_arguments(song):
    notes = score(song)
    return dict(key_roles=key_roles(song),
                hold_notes=[(n.beat, KEY_LANES[n.key], n.duration) for n in notes if n.duration],
                flick_notes=[(n.beat, KEY_LANES[n.key]) for n in notes if n.flick])


def chart(song):
    return [(n.beat, KEY_LANES[n.key]) for n in score(song)]


def metrics(song):
    notes = score(song)
    seconds = song.end_beat * 60 / song.bpm
    holds = [n for n in notes if n.duration]
    flicks = sum(n.flick for n in notes)
    held = sum(n.duration for n in holds) / song.end_beat
    auxiliary = sum(any(h.beat < n.beat < h.beat + h.duration and h.key != n.key
                        and KEY_LANES[h.key] == KEY_LANES[n.key] for h in holds) for n in notes)
    times = [n.beat * 60 / song.bpm for n in notes]
    # shortcut: difficulty estimates input/hold/swap load; recalibrate weights after playtesting.
    difficulty = len(notes) / seconds + held * song.bpm / 60 + (flicks + auxiliary * .25) / seconds
    return dict(chapter=5, level=song.level, stage=song.index, title=song.title, bpm=song.bpm,
                notes=len(notes), holds=len(holds), flicks=flicks, hold_answers=auxiliary,
                duration=round(song.duration, 2), nps=round(len(notes) / seconds, 3),
                peak_1s=peak_rate(times, 1), peak_2s=peak_rate(times, 2), difficulty=round(difficulty, 3))


def validate_score(songs=SONGS):
    previous = 0
    reference = benchmark()
    for song in songs:
        notes = score(song)
        assert len({(n.beat, n.key) for n in notes}) == len(notes), song.stem
        assert all(0 <= n.beat < song.end_beat and n.key in KEY_LANES and 0 < n.midi < 128 for n in notes)
        assert max(Counter(n.beat for n in notes).values()) <= 2, song.stem
        roles = key_roles(song)
        reserved = [[0, 0], [0, 0]]
        physical_until = {key: -1 for key in KEY_LANES}
        for note, role in zip(notes, roles):
            lane = KEY_LANES[note.key]
            time = note.beat * 60 / song.bpm
            assert time - physical_until[note.key] > .1, (song.stem, 'key recovery', note)
            until = max(reserved[lane]) if note.flick else reserved[lane][role]
            assert until == 0 or time - .05 > until, (song.stem, 'reserved key', note)
            physical_until[note.key] = (note.beat + note.duration) * 60 / song.bpm
            if note.duration:
                assert role == 0 and not note.flick and note.beat + note.duration < song.end_beat
                reserved[lane][role] = (note.beat + note.duration) * 60 / song.bpm
            elif note.flick:
                assert role == 0, (song.stem, 'flick starts on main key')
                reserved[lane] = [time + .05 + .12] * 2
                for key in ('FE', 'JI')[lane]:
                    physical_until[key] = time + .12
        data = metrics(song)
        assert data['difficulty'] > previous, (song.stem, 'difficulty must rise', data)
        previous = data['difficulty']
        ceiling = 1.12 if song.level < 5 else 1.65
        assert data['difficulty'] <= reference['nps'] * ceiling, (song.stem, data)
        assert data['peak_1s'] <= reference['peak_1s'] + (2 if song.level == 5 else 0), (song.stem, data)
        assert song.bpm <= (160 if song.level == 5 else reference['bpm'])
