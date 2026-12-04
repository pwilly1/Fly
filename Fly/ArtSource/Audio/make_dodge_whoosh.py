"""Generate the short, original dodge whoosh used by BirdFlightAudio."""

import math
import random
import struct
import wave
from pathlib import Path


RATE = 44100
DURATION = 0.32
OUTPUT = (Path(__file__).resolve().parents[2] / "Assets" / "Resources"
          / "BirdSounds" / "DodgeWhoosh.wav")

rng = random.Random(7431)
low = 0.0
samples = []
for i in range(int(RATE * DURATION)):
    progress = i / (RATE * DURATION)
    noise = rng.uniform(-1.0, 1.0)
    low += (0.035 + 0.11 * progress) * (noise - low)
    airy = 0.65 * low + 0.24 * (noise - low)
    envelope = math.sin(math.pi * progress) ** 1.4
    sample = max(-1.0, min(1.0, airy * envelope * 1.6))
    samples.append(int(sample * 32767))

OUTPUT.parent.mkdir(parents=True, exist_ok=True)
with wave.open(str(OUTPUT), "wb") as output:
    output.setnchannels(1)
    output.setsampwidth(2)
    output.setframerate(RATE)
    output.writeframes(struct.pack(f"<{len(samples)}h", *samples))

print(OUTPUT)
