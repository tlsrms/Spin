"""Generate short original feedback sounds without changing the music or chart."""

from asset_paths import content_path, content_relative, ensure_content_directories
from array import array
import math
import random

from generate_demo_content import RATE, write_audio_meta, write_wav


def hit(frequency):
    duration = 0.09
    rng = random.Random(round(frequency))
    samples = array("f")
    for i in range(round(RATE * duration)):
        t = i / RATE
        attack = min(1, t / 0.001)
        tail = min(1, (duration - t) / 0.012)
        body = math.sin(2 * math.pi * frequency * t) * math.exp(-t * 58)
        click = rng.uniform(-1, 1) * math.exp(-t * 340)
        edge = math.sin(2 * math.pi * frequency * 2 * t) * math.exp(-t * 115)
        samples.append((body * 0.72 + click * 0.2 + edge * 0.08) * attack * tail)
    return samples


def accent():
    duration = 0.12
    samples = array("f")
    for i in range(round(RATE * duration)):
        t = i / RATE
        envelope = min(1, t / 0.0015) * math.exp(-t * 48) * min(1, (duration - t) / 0.015)
        tone = math.sin(2 * math.pi * 1760 * t) + 0.45 * math.sin(2 * math.pi * 2640 * t)
        samples.append(tone * envelope)
    return samples


def miss():
    duration = 0.085
    samples = array("f")
    for i in range(round(RATE * duration)):
        t = i / RATE
        envelope = min(1, t / 0.003) * math.exp(-t * 42) * min(1, (duration - t) / 0.015)
        # A soft descending wooden thud, well below the bright successful hits.
        samples.append(math.sin(2 * math.pi * (240 * t - 700 * t * t)) * envelope)
    return samples


def main():
    ensure_content_directories()
    sounds = {"HitF": hit(880), "HitJ": hit(1318.5102), "PerfectAccent": accent(), "Miss": miss()}
    for name, samples in sounds.items():
        write_wav(content_path(f"{name}.wav"), samples, peak=0.45)
        write_audio_meta(content_relative(f"{name}.wav"))
    print("Generated four original feedback clips (85-120 ms). Music and chart unchanged.")


if __name__ == "__main__":
    main()
