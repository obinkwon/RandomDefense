# 홈 화면 BGM(악보)과 메인화면 배경 소리(모닥불·귀뚜라미)를 만들어 이 폴더에 WAV로 쓴다. numpy만 필요하다.
#   python Design/Preview/assets/bgm/make_bgm.py
# 음 꼬리와 울림을 곡 앞쪽으로 되감아 더하므로 끝에서 처음으로 이어질 때 끊기지 않는다.
import os
import wave

import numpy as np

SR = 32000
rng = np.random.default_rng(7)
NAMES = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}


def midi(name):
    return NAMES[name[0]] + name.count('#') - name.count('b') + 12 * (int(name[-1]) + 1)


def hz(m):
    return 440 * 2 ** ((m - 69) / 12)


def melody(text):
    """'D5:1.5 r:1 | ...' -> [(시작 박, 음, 길이 박)], 마디 길이도 돌려준다."""
    notes, beat, bars = [], 0.0, []
    for bar in text.split('|'):
        start = beat
        for token in bar.split():
            name, length = token.split(':')
            if name != 'r':
                notes.append((beat, midi(name), float(length)))
            beat += float(length)
        bars.append(beat - start)
    return notes, bars


def chord(name):
    """'Bm', 'A7' -> 근음(0~11)과 구성음 간격"""
    root = name[:2] if name[1:2] in ('#', 'b') else name[:1]
    kind = name[len(root):]
    return midi(root + '4') % 12, {'': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 10)}[kind]


def voicing(name, low):
    """low 이상에서 가장 가까운 자리로 모은 화음"""
    root, steps = chord(name)
    return sorted(low + (root + s - low) % 12 for s in steps)


class Song:
    def __init__(self, bpm, beats):
        self.spb = 60 / bpm
        self.n = round(beats * self.spb * SR)
        self.dry = np.zeros((self.n, 2))
        self.wet = np.zeros((self.n, 2))

    def add(self, beat, sound, gain, pan=0.0, send=0.2):
        at = (round(beat * self.spb * SR) + np.arange(len(sound))) % self.n
        angle = (pan + 1) * np.pi / 4
        stereo = sound[:, None] * gain * np.array([np.cos(angle), np.sin(angle)])
        np.add.at(self.dry, at, stereo)
        np.add.at(self.wet, at, stereo * send)

    def write(self, path, seconds, level):
        t = np.arange(int(seconds * 1.5 * SR)) / SR
        room = rng.standard_normal((len(t), 2)) * np.exp(-6.9 * t / seconds)[:, None]
        room = band(room, 180, 5000)
        room /= np.sqrt((room ** 2).sum(axis=0))
        wet = np.fft.irfft(np.fft.rfft(self.wet, axis=0) * np.fft.rfft(room, self.n, axis=0), self.n, axis=0)
        mix = band(self.dry + wet, 30, 14000)
        mix *= level / np.sqrt((mix ** 2).mean())
        mix = np.tanh(mix)  # 튀는 꼭대기만 부드럽게 누른다
        mix *= min(1, 0.9 / np.abs(mix).max())
        with wave.open(path, 'wb') as f:
            f.setnchannels(2)
            f.setsampwidth(2)
            f.setframerate(SR)
            f.writeframes((mix * 32767).astype('<i2').tobytes())


def band(x, low, high):
    f = np.fft.rfftfreq(len(x), 1 / SR)
    gain = 1 / np.sqrt(1 + (low / np.maximum(f, 1e-3)) ** 4) / np.sqrt(1 + (f / high) ** 4)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * (gain[:, None] if x.ndim == 2 else gain), len(x), axis=0)


def envelope(seconds, attack, release, sustain=1.0, decay=0.15):
    t = np.arange(int((seconds + release) * SR)) / SR
    e = np.minimum(t / attack, 1) * (sustain + (1 - sustain) * np.exp(-t / decay))
    return t, e * np.clip((seconds + release - t) / release, 0, 1) ** 1.5


def tone(m, t, harmonics, vibrato=0.0, cents=0.0):
    f = hz(m + cents / 100)
    phase = 2 * np.pi * f * t
    if vibrato:
        phase += vibrato * f / 5.2 * np.minimum(t / 0.5, 1) * np.sin(2 * np.pi * 5.2 * t)
    return sum(a * np.sin(k * phase) for k, a in harmonics if k * f < SR * 0.45)


def brass(m, sec):
    t, e = envelope(sec, 0.035, 0.12, 0.75)
    soft = tone(m, t, [(k, 1 / k) for k in range(1, 5)], 0.004)
    bright = tone(m, t, [(k, 1 / k) for k in range(5, 15)], 0.004)
    return (soft + bright * e ** 2 * 0.7) * e


def strings(m, sec, attack=0.12, top=9):
    t, e = envelope(sec, attack, 0.35)
    parts = [(k, 1 / k ** 1.4) for k in range(1, top)]
    return sum(tone(m, t + c * 0.013, parts, 0.002, c) for c in (-7, 0, 6)) * e / 3


def bass(m, sec):
    t, e = envelope(sec, 0.008, 0.06, 0.6)
    return tone(m, t, [(k, 1 / k ** 1.3) for k in range(1, 8)]) * e


def choir(m, sec):
    """'아' 합창: 목소리 울림대(700·1150·2700Hz) 가까운 배음만 크게"""
    t, e = envelope(sec, 0.35, 0.6)
    f = hz(m)
    parts = [(k, (0.12 + sum(g * np.exp(-((k * f - c) / w) ** 2) for c, w, g in ((700, 220, 1), (1150, 250, 0.6), (2700, 400, 0.2)))) / k ** 0.5)
             for k in range(1, 16) if k * f < 4000]
    return sum(tone(m, t + c * 0.011, parts, 0.005, c) for c in (-11, -3, 5, 12)) * e / 4


def drum(end, start, fall, sec):
    t = np.arange(int(sec * SR)) / SR
    f = end + (start - end) * np.exp(-t / 0.03)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * fall) * np.clip((sec - t) / 0.03, 0, 1)


def noise(low, high, fall, sec):
    t = np.arange(int(sec * SR)) / SR
    x = band(rng.standard_normal(len(t)), low, high)
    return x / np.abs(x).max() * np.exp(-t * fall) * np.minimum(t / 0.001, 1) * np.clip((sec - t) / 0.03, 0, 1)


def check(text, chords, beats):
    notes, bars = melody(text)
    assert len(bars) == len(chords) and all(abs(b - beats) < 1e-9 for b in bars), bars
    return notes


def title(path):
    """홈 화면: 균열 난 거대한 탑과 맞서는 일행. 느리고 웅장한 라단조, 84BPM, 24마디. 낮은 호른 → 금관과 합창 → 절정."""
    chords = 'Dm Dm Bb C Dm F Gm A  Dm C Bb F Gm Dm Bb A  Bb C Am Dm Bb C D A'.split()
    tune = check('''
        D4:3 A4:1 | A4:2 G4:1 F4:1 | F4:3 D4:1 | E4:2 G4:2 | A4:3 D5:1 | C5:2 A4:1 F4:1 | G4:2 Bb4:1 D5:1 | C#5:3 A4:1 |
        D5:3 E5:.5 F5:.5 | E5:2 C5:1 G4:1 | D5:3 C5:.5 Bb4:.5 | C5:2 A4:2 | Bb4:1.5 C5:.5 D5:1 G5:1 | F5:3 D5:1 | D5:1 F5:1 Bb5:2 | A5:3 A4:1 |
        F5:1.5 G5:.5 F5:1 D5:1 | G5:3 E5:1 | A5:2 E5:1 C5:1 | F5:3 D5:1 | Bb5:2 F5:1 D5:1 | C6:2 G5:1 E5:1 | D6:3 A5:1 | A5:2 E5:1 C#5:1''', chords, 4)
    s = Song(84, len(chords) * 4)
    for beat, m, length in tune:
        sec = length * s.spb * 0.97
        part = int(beat // 32)
        s.add(beat, brass(m if part < 2 else m - 12, sec), 0.30, -0.15, 0.4)
        if part:
            s.add(beat, brass(m - 12 if part == 1 else m - 24, sec), 0.22, 0.25, 0.4)
            s.add(beat, strings(m, sec, 0.08), 0.20, 0.35, 0.5)
        if part == 2:
            s.add(beat, choir(m, sec), 0.30, 0, 0.6)
            s.add(beat, strings(m + 12, sec, 0.1), 0.07, -0.4, 0.5)

    thump = band(rng.standard_normal(int(0.25 * SR)), 60, 900) * np.exp(-np.arange(int(0.25 * SR)) / SR * 28)
    taiko = drum(52, 120, 4.5, 1.1)
    taiko[:len(thump)] += thump * 0.9
    crash = noise(2500, 12000, 1.7, 2.6)
    swell = noise(2000, 9000, 1.9, 2 * s.spb)[::-1]
    hits = ((0, 3), (0, 1.5, 2, 3), (0, 0.75, 1.5, 2, 3, 3.5))
    for i, name in enumerate(chords):
        beat, part = i * 4, i // 8
        root = 36 + (chord(name)[0] - 36) % 12
        root = root if root < 43 else root - 12
        fifth = root + 7
        for m in voicing(name, 50):
            s.add(beat, strings(m, 4 * s.spb, 0.25), 0.15, (m % 3 - 1) * 0.6, 0.5)
        if part:
            for m in voicing(name, 60):
                s.add(beat, choir(m, 3.9 * s.spb), 0.13 if part == 1 else 0.17, (m % 3 - 1) * 0.7, 0.7)
        s.add(beat, bass(root, 3.8 * s.spb), 0.34, 0, 0.15)
        s.add(beat, brass(root, 3.6 * s.spb), 0.10 + 0.05 * part, 0, 0.3)
        step = 0.5 if part == 0 else 0.25  # 낮은 현이 짧게 끊어 밀고 나간다
        for k in range(int(4 / step)):
            m = (root, root, fifth, root)[k % 4] + 12
            s.add(beat + k * step, strings(m, step * s.spb * 0.45, 0.012, 12), 0.27 if k % 4 == 0 else 0.18, 0.2, 0.2)
        for b in hits[part]:
            s.add(beat + b, taiko, 0.62 if b == 0 else 0.40, 0, 0.3)
        s.add(beat, drum(hz(root), hz(root) * 1.4, 2.8, 1.6), 0.34, -0.2, 0.35)
        if i % 8 == 7:  # 다음 부분으로 넘어가는 팀파니 굴림과 부풀어 오르는 심벌
            for k in range(16):
                s.add(beat + 2 + k * 0.125, drum(110, 130, 6, 0.6), 0.06 + 0.018 * k, -0.2, 0.3)
            s.add(beat + 2, swell, 0.20, 0.2, 0.4)
        if i % 8 == 0 or i in (12, 20, 22):
            s.add(beat, crash, 0.24, -0.25, 0.4)
    s.write(path, 3.0, 0.19)


def lobby(path):
    """메인화면: 노래 없이 해 진 숲 야영지의 소리만. 모닥불과 귀뚜라미. 60초."""
    s = Song(60, 60)  # 60BPM이라 1박 = 1초
    # 계속 깔리는 불길 소리는 바람처럼 들려서 넣지 않는다

    # 장작: 잔 불티는 몰려서 자주, 굵게 터지는 소리는 가끔. 바로 앞 모닥불이라 울림을 섞지 않는다
    for start in np.cumsum(rng.exponential(0.42, 140)):
        for _ in range(rng.integers(1, 6)):
            pitch = rng.uniform(1200, 5000)
            snap = noise(pitch * 0.6, pitch * 1.7, rng.uniform(250, 700), 0.04)
            s.add((start + rng.exponential(0.09)) % 60, snap, 0.03 + 0.10 * rng.random() ** 3, rng.uniform(-0.25, 0.25), 0)
    for start in np.arange(2, 60, 4.1) + rng.uniform(-1.4, 1.4, 15):
        s.add(start, noise(350, 2600, 70, 0.12), rng.uniform(0.16, 0.30), rng.uniform(-0.15, 0.15), 0)
        s.add(start, drum(120, 260, 70, 0.12), 0.09, 0, 0)

    # 귀뚜라미: 마리마다 높이·빠르기·자리가 다르고, 한동안 울다 쉰다.
    # 까랑까랑하지 않게 높이를 낮추고, 음 하나하나를 둥글고 길게, 울림을 많이 섞어 멀리 둔다
    for f, gap, pulses, gain, pan in ((2850, 0.80, 3, 0.009, -0.6), (3080, 0.98, 3, 0.006, 0.6), (2620, 1.15, 3, 0.005, 0.3), (3250, 0.74, 2, 0.003, -0.3)):
        p = np.arange(int(0.034 * SR)) / SR
        pulse = np.sin(2 * np.pi * (f * p - 900 * p ** 2)) * np.sin(np.pi * p / 0.034) ** 2
        chirp = np.zeros(int((pulses * 0.046 + 0.02) * SR))
        for k in range(pulses):
            at = int(k * 0.046 * SR)
            chirp[at:at + len(pulse)] += pulse * (0.6 + 0.4 * k / pulses)
        at = rng.uniform(0, 2)
        while at < 59:
            for _ in range(rng.integers(6, 15)):
                if at < 59:
                    s.add(at, chirp, gain * rng.uniform(0.8, 1), pan, 1.0)
                at += gap * rng.uniform(0.96, 1.04)
            at += rng.uniform(1.0, 3.5)

    s.write(path, 1.6, 0.0201)


if __name__ == '__main__':
    here = os.path.dirname(os.path.abspath(__file__))
    title(os.path.join(here, 'bgm_title.wav'))
    lobby(os.path.join(here, 'bgm_lobby.wav'))
