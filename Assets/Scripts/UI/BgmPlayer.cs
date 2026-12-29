using UnityEngine;

// 배경음 하나를 끊김 없이 반복한다. 음량은 설정 창의 배경음 슬라이더(VolumeSlider)를 바로 따른다.
// 씬마다 하나씩 둔다. 메인화면(LobbySetup.AddBackground)은 LobbyScreen이 모드를 고를 때, 게임 화면(HudSetup)은 GameManager가 시작할 때 Play를 부른다.
public class BgmPlayer : MonoBehaviour
{
    [System.Serializable]
    public class Song
    {
        [Tooltip("처음에 한 번만 트는 앞부분. 없으면 비워 둔다")]
        public AudioClip intro;
        [Tooltip("앞부분 뒤로 계속 반복할 곡. 비우면 소리가 없다")]
        public AudioClip loop;
    }

    [Tooltip("메인화면은 LobbyScreen.ModeNames와 같은 순서, 게임 화면은 한 곡만")]
    [SerializeField] private Song[] songs;

    private AudioSource introSource, loopSource;
    private int current = -1;

    private void Awake()
    {
        introSource = AddSource(false);
        loopSource = AddSource(true);
    }

    // 같은 곡을 다시 부르면 끊지 않고 이어서 튼다.
    public void Play(int index)
    {
        if (index == current)
            return;

        current = index;
        introSource.Stop();
        loopSource.Stop();
        Song song = songs[index];
        if (song.loop == null)
            return;

        Update(); // 저장된 음량을 먼저 맞추고 튼다
        loopSource.clip = song.loop;
        if (song.intro == null)
        {
            loopSource.Play();
            return;
        }

        // 두 곡을 소리 장치의 시계로 예약해야 이어지는 곳에 틈이 없다. 0.1초는 예약할 여유.
        double start = AudioSettings.dspTime + 0.1;
        introSource.clip = song.intro;
        introSource.PlayScheduled(start);
        loopSource.PlayScheduled(start + (double)song.intro.samples / song.intro.frequency);
    }

    private AudioSource AddSource(bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.loop = loop;
        source.playOnAwake = false;
        return source;
    }

    private void Update()
    {
        introSource.volume = loopSource.volume = VolumeSlider.Get(VolumeSlider.BgmKey);
    }
}
