# 배경음 OGG의 크기를 -20 LUFS로 맞춰 새 파일로 쓴다 (Design/BGM_GUIDE.md §3). 길이는 그대로라 반복 이음새가 유지된다.
#   uv run --no-project --with soundfile --with pyloudnorm python level_bgm.py 받은곡.ogg bgm_화면.ogg
# 다시 저장할 때마다 음질이 조금 떨어지므로, 늘 PixelLab에서 받은 원본을 넣는다.
import sys

import pyloudnorm
import soundfile as sf

TARGET = -20.0


def loudness(path):
    x, sr = sf.read(path)
    return x, sr, pyloudnorm.Meter(sr).integrated_loudness(x)


source, out = sys.argv[1:]
assert source != out, '원본과 다른 이름으로 쓴다'
x, sr, before = loudness(source)
x *= 10 ** ((TARGET - before) / 20)
assert abs(x).max() < 1, '키우다가 소리가 깨진다'
with sf.SoundFile(out, 'w', sr, x.shape[1], format='OGG', subtype='VORBIS', compression_level=0.2) as f:
    for i in range(0, len(x), sr):  # 한 번에 길게 쓰면 libsndfile이 멈출 수 있어 1초씩
        f.write(x[i:i + sr])
y, _, after = loudness(out)
assert len(y) == len(x) and abs(after - TARGET) < 0.2, (len(x), len(y), after)
print(f'{before:.1f} -> {after:.1f} LUFS, {len(y) / sr:.1f}초')
