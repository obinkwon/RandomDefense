using UnityEngine;

// 씬이 열려 있는 동안 배경음 하나를 끊김 없이 반복한다. 음량은 설정 창의 배경음 슬라이더(VolumeSlider)를 바로 따른다.
// 씬마다 하나씩 둔다. 지금은 메인화면(Lobby)에만 있다 (LobbySetup.AddBackground). 이 컴포넌트를 끄면 멈추고, 켜면 처음부터 튼다 (LobbyScreen이 싱글 모드에서만 켠다).
public class BgmPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip clip;

    private AudioSource source;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
    }

    private void OnEnable()
    {
        Update(); // 저장된 음량을 먼저 맞추고 튼다
        source.Play();
    }

    private void OnDisable()
    {
        source.Stop();
    }

    private void Update()
    {
        source.volume = VolumeSlider.Get(VolumeSlider.BgmKey);
    }
}
