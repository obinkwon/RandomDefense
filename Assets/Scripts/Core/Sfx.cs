using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 효과음. 어디서든 Sfx.Play(Sfx.Summon)처럼 부른다. 규칙과 소리 목록은 Design/SFX_GUIDE.md.
// 소리 파일은 Assets/Resources/Sfx/<이름>.wav. 파일이 없으면 조용히 넘어간다. 음량은 설정 창의 효과음 슬라이더를 따른다.
// 앱을 켤 때 하나 만들어져 씬이 바뀌어도 남는다. 버튼 소리는 화면을 덮는 판을 뺀 모든 Button에서 저절로 난다.
[DefaultExecutionOrder(-2000)] // 버튼이 눌려 창이 닫히기 전에 무엇을 눌렀는지 본다 (EventSystem은 -1000)
public class Sfx : MonoBehaviour
{
    public const string AttackMelee = "sfx_attack_melee";
    public const string AttackRanged = "sfx_attack_ranged";
    public const string EnemyDie = "sfx_enemy_die";
    public const string Summon = "sfx_summon";
    public const string Combine = "sfx_combine";
    public const string Crystal = "sfx_crystal";
    public const string GambleWin = "sfx_gamble_win";
    public const string GambleLose = "sfx_gamble_lose";
    public const string Upgrade = "sfx_upgrade";
    public const string Deny = "sfx_deny";
    public const string Warning = "sfx_warning";
    public const string StoneBreak = "sfx_stone_break";
    public const string Intrusion = "sfx_intrusion";
    public const string SkillFault = "sfx_skill_fault";
    public const string SkillDynamite = "sfx_skill_dynamite";
    public const string SkillSwarm = "sfx_skill_swarm";
    public const string SkillHeadshot = "sfx_skill_headshot";
    public const string SkillLink = "sfx_skill_link";
    public const string BossAppear = "sfx_boss_appear";
    public const string BossSplit = "sfx_boss_split";
    public const string BossRage = "sfx_boss_rage";
    public const string BossGuard = "sfx_boss_guard";
    public const string BossShield = "sfx_boss_shield";
    public const string BossRoar = "sfx_boss_roar";
    private const string ButtonPress = "sfx_button";

    private const float SameGap = 0.08f;  // 같은 소리 사이 (실제 시간, 초)
    private const int SameLimit = 2;      // 같은 소리가 동시에 나는 수
    private const float PitchRange = 0.05f;
    private const float CoverHeight = 400f; // 이보다 높은 Button은 창 뒤 어두운 막 같은 판이라 소리가 없다

    private static Sfx instance;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> playedAt = new Dictionary<string, float>();
    private readonly List<AudioSource> sources = new List<AudioSource>();
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private Button pressed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        instance = new GameObject("Sfx").AddComponent<Sfx>();
        DontDestroyOnLoad(instance.gameObject);
    }

    // varied: 자주 반복되는 소리(공격·처치)는 높낮이를 조금씩 바꿔 덜 지치게 한다.
    public static void Play(string sound, bool varied = false)
    {
        if (instance != null)
            instance.PlayNow(sound, varied);
    }

    private void PlayNow(string sound, bool varied)
    {
        float volume = VolumeSlider.Get(VolumeSlider.SfxKey);
        if (volume <= 0f)
            return;

        if (!clips.TryGetValue(sound, out AudioClip clip))
            clips[sound] = clip = Resources.Load<AudioClip>("Sfx/" + sound);
        if (clip == null || (playedAt.TryGetValue(sound, out float last) && Time.unscaledTime - last < SameGap))
            return;

        AudioSource free = null;
        int same = 0;
        foreach (AudioSource source in sources)
        {
            if (!source.isPlaying)
                free = source;
            else if (source.clip == clip)
                same++;
        }
        if (same >= SameLimit)
            return;

        if (free == null)
        {
            free = gameObject.AddComponent<AudioSource>();
            free.playOnAwake = false;
            sources.Add(free);
        }

        playedAt[sound] = Time.unscaledTime;
        free.clip = clip;
        free.volume = volume;
        free.pitch = varied ? Random.Range(1f - PitchRange, 1f + PitchRange) : 1f;
        free.Play();
    }

    // 버튼 위에서 누르고 같은 버튼 위에서 떼면 소리를 낸다. 목록을 밀어 넘긴 것은 뺀다.
    private void Update()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null || EventSystem.current == null)
            return;

        if (pointer.press.wasPressedThisFrame)
            pressed = ButtonAt(pointer.position.ReadValue());

        if (!pointer.press.wasReleasedThisFrame)
            return;

        if (pressed != null && pressed == ButtonAt(pointer.position.ReadValue()) && !Scrolling(pressed))
            PlayNow(ButtonPress, false);
        pressed = null;
    }

    private Button ButtonAt(Vector2 position)
    {
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
        Button button = hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<Button>() : null;
        return button != null && button.IsInteractable() && ((RectTransform)button.transform).rect.height < CoverHeight ? button : null;
    }

    private static bool Scrolling(Button button)
    {
        ScrollRect scroll = button.GetComponentInParent<ScrollRect>();
        return scroll != null && scroll.velocity.sqrMagnitude > 1f;
    }
}
