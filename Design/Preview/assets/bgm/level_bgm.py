# 배경음 OGG의 크기를 맞춰 새 파일로 쓴다 (Design/BGM_GUIDE.md §3). 길이는 그대로라 반복 이음새가 유지된다.
#   uv run --no-project --with soundfile --with pyloudnorm python level_bgm.py 받은곡.ogg bgm_화면.ogg
#   끝에 --game을 붙이면 플레이용: -24 LUFS, 효과음이 잘 들리는 1.5~5kHz를 3dB 비우고, 순간적으로 튀는 소리를 누른다.
# 다시 저장할 때마다 음질이 조금 떨어지므로, 늘 PixelLab에서 받은 원본을 넣는다.
import sys

import numpy as np
import pyloudnorm
import soundfile as sf


def loudness(path):
    x, sr = sf.read(path)
    return x, sr, pyloudnorm.Meter(sr).integrated_loudness(x)


def soften(x, sr):
    # 모두 곡의 끝과 처음이 이어진 것으로 계산해서 반복 이음새가 그대로다
    f = np.fft.rfftfreq(len(x), 1 / sr)
    dip = 10 ** (-3 / 20 * np.exp(-(np.log2(np.maximum(f, 1) / 2700) / 0.9) ** 4))
    x = np.fft.irfft(np.fft.rfft(x, axis=0) * dip[:, None], len(x), axis=0)

    smooth = np.exp(-0.5 * (2 * np.pi * f * 0.008) ** 2)  # 8ms로 고르게 한 순간 크기
    level = np.sqrt(np.maximum(np.fft.irfft(np.fft.rfft((x ** 2).mean(axis=1)) * smooth, len(x)), 1e-12))
    limit = np.sqrt((x ** 2).mean()) * 10 ** (3 / 20)  # 평균보다 3dB 넘게 큰 순간만 넘친 만큼의 1/3로 줄인다
    return x * (np.maximum(level / limit, 1) ** (-2 / 3))[:, None]


if __name__ == '__main__':
    game = '--game' in sys.argv
    source, out = [a for a in sys.argv[1:] if a != '--game']
    assert source != out, '원본과 다른 이름으로 쓴다'
    target = -24.0 if game else -20.0
    x, sr, before = loudness(source)
    if game:
        x = soften(x, sr)
    x *= 10 ** ((target - pyloudnorm.Meter(sr).integrated_loudness(x)) / 20)
    assert abs(x).max() < 1, '키우다가 소리가 깨진다'
    with sf.SoundFile(out, 'w', sr, x.shape[1], format='OGG', subtype='VORBIS', compression_level=0.2) as f:
        for i in range(0, len(x), sr):  # 한 번에 길게 쓰면 libsndfile이 멈출 수 있어 1초씩
            f.write(x[i:i + sr])
    y, _, after = loudness(out)
    assert len(y) == len(x) and abs(after - target) < 0.2, (len(x), len(y), after)
    print(f'{before:.1f} -> {after:.1f} LUFS, {len(y) / sr:.1f}초')
