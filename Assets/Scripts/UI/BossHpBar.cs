using UnityEngine;
using UnityEngine.UI;

// 보스 체력바 (세로형 미리보기 .cp-bhp): 위쪽 카운터 줄 아래에 긴 바 하나, 이름 없음.
// 보스가 나오면 등장 연출(BossIntro)이 끝난 뒤 보이고, 보스를 잡으면 사라진다.
// 빨간 칸(fill)은 맞으면 바로 줄고, 뒤의 주황 칸(delay)은 0.3초 뒤에 0.4초 동안 따라 줄어든다.
// 보스가 곡괭이 깨기(광부)·부식(과학자)에 걸린 동안은 바탕을 테두리만 주황·산성 연두인 그림으로 바꾼다 (Enemy.Border).
// 메뉴 RandomDefense > HUD 배치 가 만든다.
public class BossHpBar : MonoBehaviour
{
    public static BossHpBar Instance { get; private set; }

    private const float DelayWait = 0.3f;
    private const float DelayTime = 0.4f;

    [SerializeField] private GameObject bar;
    [SerializeField] private Image fill;
    [SerializeField] private Image delay;

    private Image back;
    private Sprite normalBack;
    private Enemy boss;
    private int bossId; // 적은 풀에서 돌려 쓰므로 같은 보스인지 SpawnId로 확인한다.
    private float shown;      // 빨간 칸 비율
    private float trailing;   // 주황 칸 비율
    private float lastHit;

    // 바가 화면에 떠 있는지 (직업 정보 창이 그 아래로 내려간다, GameUI)
    public bool Showing => bar.activeSelf;

    private void Awake()
    {
        Instance = this;
        back = bar.GetComponent<Image>();
        normalBack = back != null ? back.sprite : null;
        bar.SetActive(false);
    }

    // 새 보스를 따라간다. 가득 찬 바부터 시작.
    public void Track(Enemy enemy)
    {
        boss = enemy;
        bossId = enemy.SpawnId;
        shown = trailing = 1f;
        Apply();
    }

    private void Update()
    {
        bool alive = boss != null && boss.IsAlive && boss.SpawnId == bossId;
        bool intro = BossIntro.Instance != null && BossIntro.Instance.IsPlaying;
        if (bar.activeSelf != (alive && !intro))
            bar.SetActive(alive && !intro);
        if (!alive)
        {
            boss = null;
            return;
        }

        float ratio = Mathf.Clamp01(boss.CurrentHp / boss.MaxHp);
        if (ratio < shown)
            lastHit = Time.time;
        shown = ratio;

        if (trailing < shown)
            trailing = shown;
        else if (Time.time - lastHit >= DelayWait)
            trailing = Mathf.MoveTowards(trailing, shown, Time.deltaTime / DelayTime);

        Apply();
    }

    private void Apply()
    {
        fill.fillAmount = shown;
        delay.fillAmount = trailing;

        EffectLibrary lib = EffectLibrary.Instance;
        if (back != null && lib != null)
        {
            Sprite sprite = boss == null ? null : boss.Border switch
            {
                Enemy.DebuffBorder.Break => lib.bossHpBackBreak,
                Enemy.DebuffBorder.Corrode => lib.bossHpBackCorrode,
                _ => null
            };
            if (sprite == null)
                sprite = normalBack;
            if (back.sprite != sprite)
                back.sprite = sprite;
        }
    }
}
