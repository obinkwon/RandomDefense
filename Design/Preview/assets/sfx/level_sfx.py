# 효과음 WAV를 규칙(Design/SFX_GUIDE.md §4)에 맞춰 새 파일로 쓴다: 모노, 저음 덜기, 앞뒤 빈 소리 자르기, 끝 줄이기, 크기 맞추기.
#   uv run --no-project --with soundfile --with numpy python level_sfx.py 받은소리.wav sfx_이름.wav -28
# 마지막 숫자는 크기(dBFS): 작게 -28, 보통 -22, 크게 -18. 늘 PixelLab에서 받은 원본을 넣는다.
import sys

import numpy as np
import soundfile as sf

PEAK = -3.0


def db(v):
    return 20 * np.log10(max(v, 1e-9))


def loudest(x, sr):  # 가장 큰 0.1초의 RMS
    n = min(len(x), sr // 10)
    power = np.cumsum(np.concatenate([[0.0], x ** 2]))
    return db(np.sqrt((power[n:] - power[:-n]).max() / n))


def main():
    source, out, target = sys.argv[1], sys.argv[2], float(sys.argv[3])
    assert source != out, '원본과 다른 이름으로 쓴다'
    x, sr = sf.read(source, always_2d=True)
    x = x.mean(axis=1)
    assert abs(x).max() > 0.01, '거의 무음이다. 다시 만든다'
    # 폰 스피커에서 안 들리는 100Hz 아래를 덜어 낸다. 남기면 그 크기에 밀려 들리는 소리가 작아진다.
    freq = np.fft.rfftfreq(len(x), 1 / sr)
    x = np.fft.irfft(np.fft.rfft(x) * freq ** 4 / (freq ** 4 + 100 ** 4), len(x))
    peak = abs(x).max()
    loud = np.flatnonzero(abs(x) > peak * 0.03)  # 최대치보다 30dB 작은 곳부터 소리로 본다
    lead = loud[0] / sr
    x = x[max(0, loud[0] - sr // 500):loud[-1] + sr // 20]  # 첫 소리 0.002초 앞부터 마지막 소리 0.05초 뒤까지
    x[:sr // 1000] *= np.linspace(0, 1, sr // 1000)
    fade = int(sr * 0.03)
    x[-fade:] *= np.linspace(1, 0, fade)
    gain = min(target - loudest(x, sr), PEAK - db(abs(x).max()))
    x *= 10 ** (gain / 20)
    sf.write(out, x, sr, subtype='PCM_16')
    y, _ = sf.read(out)
    assert db(abs(y).max()) < PEAK + 0.1
    print(f'{out}: 앞 {lead:.3f}초 자름, {len(y) / sr:.2f}초, {loudest(y, sr):.1f} dBFS, 피크 {db(abs(y).max()):.1f}')


main()
