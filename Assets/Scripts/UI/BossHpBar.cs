using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 보스 체력바 (세로형 미리보기 .cp-bhp): 시간·몬스터 바 아래에 긴 바 하나, 이름 없음.
// 보스가 나오면 등장 연출(BossIntro)이 끝난 뒤 보이고, 보스를 잡으면 사라진다.
// 빨간 칸(fill)은 맞으면 바로 줄고, 뒤의 주황 칸(delay)은 0.3초 뒤에 0.4초 동안 따라 줄어든다.
// 보스가 곡괭이 깨기(광부)·부식(과학자)에 걸린 동안은 바탕을 테두리만 주황·산성 연두인 그림으로 바꾼다 (Enemy.Border).
// 바 왼쪽에 보스 얼굴(둥근 틀), 바 밑에 특수공격 아이콘. 아이콘을 누르면 이름·설명 창이 열리고 다시 누르거나 창을 누르면 닫힌다.
// 보스가 살아 있는 채로 스테이지 시간이 warnSeconds 이하로 남으면 잡거나 끝날 때까지 경고를 계속 띄운다 (GameMessage.BossWarning).
// 메뉴 RandomDefense > HUD 배치 가 만든다.
public class BossHpBar : MonoBehaviour
{
    public static BossHpBar Instance { get; private set; }

    private const float DelayWait = 0.3f;
    private const float DelayTime = 0.4f;

    [SerializeField] private GameObject group; // 얼굴·바·아이콘을 함께 켜고 끈다
    [SerializeField] private GameObject bar;
    [SerializeField] private Image fill;
    [SerializeField] private Image delay;
    [SerializeField] private Image portrait;
    [SerializeField] private Button gimmickButton;
    [SerializeField] private Image gimmickIcon;
    [SerializeField] private GameObject gimmickTip;
    [SerializeField] private TMP_Text gimmickName;
    [SerializeField] private TMP_Text gimmickText;
    [SerializeField] private float warnSeconds = 20f;

    private Image back;
    private Sprite normalBack;
    private Enemy boss;
    private int bossId; // 적은 풀에서 돌려 쓰므로 같은 보스인지 SpawnId로 확인한다.
    private float shown;      // 빨간 칸 비율
    private float trailing;   // 주황 칸 비율
    private float lastHit;

    private int order; // HUD 안에서 그리는 순서. 바로 다음이 메시지(Message)다 (HudSetup)
    private bool covered; // 직업 정보의 자세히 창이 열려 있으면 숨긴다

    // 바 위 끝(화면 위에서)과 숨김 여부. 직업 정보 창에 맞춰 GameUI가 정한다.
    public void Place(float top, bool hide)
    {
        RectTransform rect = (RectTransform)transform;
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
        covered = hide;
    }

    private void Awake()
    {
        Instance = this;
        back = bar.GetComponent<Image>();
        normalBack = back != null ? back.sprite : null;
        order = transform.GetSiblingIndex();
        group.SetActive(false);
        ShowTip(false);
        gimmickButton.onClick.AddListener(ToggleTip);
        gimmickTip.GetComponent<Button>().onClick.AddListener(ToggleTip);
    }

    private void ToggleTip()
    {
        ShowTip(!gimmickTip.activeSelf);
    }

    // 설명 창이 열린 동안만 메시지보다 위에 그린다. 닫혀 있으면 바와 자리가 겹치는 축하 메시지가 위에 온다.
    private void ShowTip(bool open)
    {
        gimmickTip.SetActive(open);
        transform.SetSiblingIndex(open ? order + 1 : order);
    }

    // 새 보스를 따라간다. 가득 찬 바부터 시작.
    public void Track(Enemy enemy)
    {
        boss = enemy;
        bossId = enemy.SpawnId;
        shown = trailing = 1f;

        EnemyData data = enemy.Data;
        portrait.sprite = data.idleSprite;
        gimmickIcon.sprite = data.gimmickIcon;
        gimmickButton.gameObject.SetActive(data.gimmickIcon != null);
        gimmickName.text = data.gimmickName;
        gimmickText.text = data.gimmick;
        ShowTip(false);
        Apply();
    }

    private void Update()
    {
        bool alive = boss != null && boss.IsAlive && boss.SpawnId == bossId;
        bool intro = BossIntro.Instance != null && BossIntro.Instance.IsPlaying;
        bool show = alive && !intro && !covered;
        if (group.activeSelf != show)
            group.SetActive(show);
        if (!alive)
        {
            boss = null;
            GameMessage.BossWarning(0f);
            return;
        }

        StageManager stage = StageManager.Instance;
        GameState state = GameManager.Instance.CurrentState;
        bool ended = state == GameState.Cleared || state == GameState.GameOver;
        bool hurry = stage != null && !ended && stage.RemainingTime <= warnSeconds;
        GameMessage.BossWarning(hurry ? stage.RemainingTime : 0f);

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
