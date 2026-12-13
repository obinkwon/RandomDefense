using UnityEngine;
using UnityEngine.UI;

// 보스 체력바 (세로형 미리보기 .cp-bhp): 위쪽 카운터 줄 아래에 긴 바 하나, 이름 없음.
// 보스가 나오면 등장 연출(BossIntro)이 끝난 뒤 보이고, 보스를 잡으면 사라진다.
// 빨간 칸(fill)은 맞으면 바로 줄고, 뒤의 주황 칸(delay)은 0.3초 뒤에 0.4초 동안 따라 줄어든다.
// 메뉴 RandomDefense > HUD 배치 가 만든다.
public class BossHpBar : MonoBehaviour
{
    public static BossHpBar Instance { get; private set; }

    private const float DelayWait = 0.3f;
    private const float DelayTime = 0.4f;

    [SerializeField] private GameObject bar;
    [SerializeField] private Image fill;
    [SerializeField] private Image delay;

    private Enemy boss;
    private int bossId; // 적은 풀에서 돌려 쓰므로 같은 보스인지 SpawnId로 확인한다.
    private float shown;      // 빨간 칸 비율
    private float trailing;   // 주황 칸 비율
    private float lastHit;

    private void Awake()
    {
        Instance = this;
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
    }
}
