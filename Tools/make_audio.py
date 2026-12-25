"""Generate Briarwatch's original sound effects and music. Requires numpy.

Run from the project root: python Tools/make_audio.py
"""
import wave
from pathlib import Path
import numpy as np

RATE = 22050
OUT = Path("Assets/Skirmish/Resources")
rng = np.random.default_rng(421)


def t(seconds): return np.arange(int(RATE * seconds)) / RATE
def noise(seconds): return rng.uniform(-1, 1, int(RATE * seconds))


def lowpass(x, hz):
    spectrum = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    return np.fft.irfft(spectrum / (1 + (f / hz) ** 4), len(x))


def highpass(x, hz): return x - lowpass(x, hz)


def tone(freqs, seconds, decay, weights=None):
    x = t(seconds)
    weights = weights or [1] * len(freqs)
    return sum(w * np.sin(2 * np.pi * f * x) for f, w in zip(freqs, weights)) * np.exp(-x * decay)


def save(path, x, peak=.85):
    fade = min(len(x) // 8, 200)
    x = x.copy()
    if "Music" not in path:
        x[:20] *= np.linspace(0, 1, 20)
        x[-fade:] *= np.linspace(1, 0, fade)
    x = x / max(1e-9, np.abs(x).max()) * peak
    target = OUT / f"{path}.wav"
    target.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(target), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())


def effects():
    x = t(.26)
    save("Sounds/Swing", highpass(lowpass(noise(.26), 2600), 500) * np.sin(np.pi * x / .26) ** 3, .6)
    save("Sounds/Hit", lowpass(noise(.22), 900) * np.exp(-t(.22) * 26) * 2 + tone([92, 141], .22, 22))
    save("Sounds/Fall", lowpass(noise(.5), 380) * np.exp(-t(.5) * 9) * 2 + tone([58], .5, 9))
    x = t(.3)
    save("Sounds/Bow", np.sin(2 * np.pi * (190 - 160 * x) * x) * np.exp(-x * 20) + highpass(noise(.3), 1800) * np.exp(-x * 34) * .5)
    x = t(.8)
    save("Sounds/Fire", lowpass(noise(.8), 1100) * np.exp(-x * 5) * (1 - np.exp(-x * 40)) * 2 + tone([70, 104], .8, 6))
    heal = np.zeros(int(RATE * 1.3))
    for i, f in enumerate([523.25, 659.25, 783.99, 1046.5]):
        n = tone([f, f * 2.01], 1.3 - i * .09, 4, [1, .3]); s = int(i * .09 * RATE); heal[s:s + len(n)] += n[:len(heal) - s]
    save("Sounds/Heal", heal, .6)
    x = t(1.5)
    horn = sum(np.sin(2 * np.pi * 196 * k * x + .25 * np.sin(2 * np.pi * 5 * x)) / k ** 1.3 for k in range(1, 8))
    save("Sounds/Horn", horn * np.minimum(1, x * 9) * np.minimum(1, (1.5 - x) * 3), .7)
    save("Sounds/Hoof", lowpass(noise(.13), 620) * np.exp(-t(.13) * 40) * 2 + tone([112], .13, 38))
    save("Sounds/Gate", lowpass(noise(.9), 520) * np.exp(-t(.9) * 7) * 2 + tone([48, 77, 131], .9, 8) * 1.4)
    x = t(.7)
    save("Sounds/Engine", tone([64, 96], .7, 9) + highpass(lowpass(noise(.7), 1500), 200) * np.exp(-((x - .16) / .12) ** 2))
    save("Sounds/Click", tone([880, 1320], .07, 70), .35)
    for name, notes in (("Victory", [293.66, 369.99, 440, 587.33]), ("Defeat", [293.66, 261.63, 220, 146.83])):
        jingle = np.zeros(int(RATE * 3))
        for i, f in enumerate(notes):
            s = int(i * .3 * RATE)
            for n in (pluck(f, 1.8), .5 * brass(f, 1.1)): jingle[s:s + len(n)] += n[:len(jingle) - s]
        save(f"Sounds/{name}", jingle, .7)


def pluck(f, seconds):
    x = t(seconds)
    return sum(np.sin(2 * np.pi * f * k * x) * np.exp(-x * (2.2 + k * 1.7)) / k for k in range(1, 7))


def brass(f, seconds):
    x = t(seconds)
    body = sum(np.sin(2 * np.pi * f * k * x) / k ** 1.5 for k in range(1, 7))
    return body * np.minimum(1, x * 14) * np.minimum(1, (seconds - x) * 6)


def pad(f, seconds):
    x = t(seconds)
    body = sum(np.sin(2 * np.pi * f * d * x) for d in (.997, 1, 1.004)) + .4 * np.sin(4 * np.pi * f * x)
    return body * np.minimum(1, x * 1.6) * np.minimum(1, (seconds - x) * 1.6)


def flute(f, seconds):
    x = t(seconds)
    return (np.sin(2 * np.pi * f * x + .12 * np.sin(2 * np.pi * 5.2 * x)) + .18 * np.sin(4 * np.pi * f * x)) \
        * np.minimum(1, x * 18) * np.minimum(1, (seconds - x) * 9)


def drum(f, seconds=.45):
    x = t(seconds)
    return np.sin(2 * np.pi * (f + 45 * np.exp(-x * 34)) * x) * np.exp(-x * 11) + lowpass(noise(seconds), 500) * np.exp(-x * 40)


D = 146.83  # D3. Scale steps are semitones above it.
DORIAN = [0, 2, 3, 5, 7, 9, 10]


def pitch(step, octave=0): return D * 2 ** ((DORIAN[step % 7] + 12 * (step // 7 + octave)) / 12)


class Loop:
    """A fixed-length bar grid. Tails wrap to the start, so the loop has no seam."""
    def __init__(self, bpm, bars, beats=4):
        self.beat = 60 / bpm
        self.x = np.zeros(int(RATE * self.beat * bars * beats))

    def add(self, beat, sound, gain=1.0):
        at = (np.arange(len(sound)) + int(beat * self.beat * RATE)) % len(self.x)
        np.add.at(self.x, at, sound * gain)


def music():
    # Camp: slow drone and harp, 3/4.
    camp = Loop(72, 16, 3)
    chords = [[0, 2, 4], [3, 5, 7], [6, 8, 10], [4, 6, 8], [0, 2, 4], [5, 7, 9], [3, 5, 7], [0, 4, 7]] * 2
    tune = [7, None, 9, 8, None, 7, 6, None, 4, 4, 5, 6, 7, None, None, 9, 8, 7, 5, None, 6, 7, None, None]
    for bar, chord in enumerate(chords):
        for s in chord: camp.add(bar * 3, pad(pitch(s, -1), camp.beat * 3.4), .16)
        for i, s in enumerate([chord[0], chord[1], chord[2], chord[1] + 7, chord[2], chord[1]]):
            camp.add(bar * 3 + i * .5, pluck(pitch(s), 1.6), .28)
    for i, s in enumerate(tune):
        if s is not None: camp.add(24 + i, flute(pitch(s), camp.beat * (1.9 if i + 1 < len(tune) and tune[i + 1] is None else .95)), .3)
    save("Music/Camp", camp.x, .8)

    # Town: a light dance, 6/8 felt in two.
    town = Loop(104, 16)
    jig = [[0, 2, 4, 2, 4, 7], [8, 7, 5, 4, 5, 2], [3, 5, 7, 5, 7, 9], [8, 6, 4, 6, 5, 4],
           [0, 2, 4, 2, 4, 7], [9, 8, 7, 8, 5, 7], [6, 5, 3, 4, 2, 1], [0, 2, 4, 0, None, None]]
    roots = [0, 5, 3, 4, 0, 3, 6, 0]
    for bar in range(16):
        r = roots[bar % 8]
        for b in (0, 2):
            town.add(bar * 4 + b, pluck(pitch(r, -1), 1.0), .5); town.add(bar * 4 + b, drum(84, .3), .3)
            for s in (r + 2, r + 4): town.add(bar * 4 + b + 1.33, pluck(pitch(s), .6), .2)
        for i, s in enumerate(jig[bar % 8]):
            if s is None: continue
            voice = flute(pitch(s, 1), town.beat * .62) if bar >= 8 else pluck(pitch(s, 1), .9)
            town.add(bar * 4 + i * 2 / 3, voice, .32)
    save("Music/Town", town.x, .8)

    # Battle: war drums, low ostinato and brass calls.
    battle = Loop(126, 16)
    line = [0, 0, 7, 0, 6, 0, 4, 2]
    calls = {4: [(0, 4, 2), (2, 7, 2)], 5: [(0, 6, 1), (1, 5, 1), (2, 4, 2)], 6: [(0, 3, 2), (2, 5, 2)], 7: [(0, 4, 4)],
             12: [(0, 7, 2), (2, 9, 2)], 13: [(0, 8, 1), (1, 7, 1), (2, 6, 2)], 14: [(0, 5, 2), (2, 6, 2)], 15: [(0, 7, 4)]}
    shift = [0, 0, 5, 5, 3, 3, 4, 4] * 2
    for bar in range(16):
        for hit, f, g in ((0, 58, 1), (.75, 74, .5), (1.5, 74, .6), (2, 58, .9), (2.75, 74, .5), (3, 92, .6), (3.5, 92, .6)):
            battle.add(bar * 4 + hit, drum(f), g)
        for i in range(8):
            battle.add(bar * 4 + i * .5, lowpass(brass(pitch(line[i] + shift[bar], -1), battle.beat * .46), 700), .3)
        for at, s, length in calls.get(bar, []):
            battle.add(bar * 4 + at, brass(pitch(s), battle.beat * length * .95), .34)
            battle.add(bar * 4 + at, brass(pitch(s + 4), battle.beat * length * .95), .2)
    save("Music/Battle", battle.x, .85)


# Many people shouting at once. Every voice is a buzz of harmonics, shaped by the vowel it holds.
def crowd(seconds, people, vowels, contour, seed):
    dice = np.random.default_rng(seed)
    x = t(seconds)
    total = np.zeros(len(x))
    for _ in range(people):
        base = dice.uniform(105, 215)
        start = dice.uniform(0, .13)
        y = np.clip(x - start, 0, None)
        part = np.clip(y / (seconds - .13), 0, 1)
        shake = 1 + .012 * np.sin(2 * np.pi * dice.uniform(4.5, 7) * y + dice.uniform(0, 6))
        f = base * np.interp(part, *contour["pitch"]) * shake
        phase = 2 * np.pi * np.cumsum(f) / RATE
        voice = np.zeros(len(x))
        low, high = vowels[0], vowels[-1]
        for k in range(1, 22):
            at = f * k
            gain = 0
            for a, b, width, weight in ((low[0], high[0], 130, 1), (low[1], high[1], 170, .6), (low[2], high[2], 260, .3)):
                gain = gain + weight * np.exp(-((at - (a + (b - a) * part)) / width) ** 2)
            voice += np.sin(phase * k + dice.uniform(0, 6)) * (gain + .03) / k ** .35
        rough = lowpass(dice.uniform(-1, 1, len(x)), 1900) * .5
        total += (voice + rough) * np.interp(part, *contour["loud"]) * (x >= start) * dice.uniform(.6, 1)
    return highpass(total, 140)


def voices():
    ah, oh, ay = (760, 1180, 2550), (480, 860, 2450), (560, 1750, 2500)
    save("Sounds/WarCry", crowd(1.7, 16, (oh, ah), {
        "pitch": ([0, .25, .8, 1], [.85, 1.3, 1.22, .8]), "loud": ([0, .12, .7, 1], [0, 1, .85, 0])}, 77), .8)
    hail = crowd(.95, 18, (ay, ah), {"pitch": ([0, .3, 1], [1.1, 1.5, 1.05]), "loud": ([0, .1, .55, 1], [0, 1, .8, 0])}, 78)
    three = np.zeros(int(RATE * 3.4))
    for i, at in enumerate((0, 1.1, 2.2)):
        s = int(at * RATE)
        three[s:s + len(hail)] += hail * (.85 + .1 * i)
    save("Sounds/Cheer", three, .8)


if __name__ == "__main__":
    effects()
    music()
    voices()
    for f in sorted(OUT.glob("*/*.wav")): print(f, f"{f.stat().st_size / 1024:.0f} KB")
