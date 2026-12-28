using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 난입 창 (Planning/06_난입_명세서.md). 강화 창과 같은 자리·모양. 붉은 차원문 5개 중 하나를 누르면 그 단계 몬스터를 부르고 창이 닫힌다.
// 한 화면에 3칸이 보이고 좌우로 밀어 나머지를 본다 (SwipeSnap). 부를 수 없을 때도 밀 수 있다.
// 머리줄: 제목 · 닫기. 닫기 버튼이나 창 밖을 누르면 닫힌다. 게임은 멈추지 않는다.
public class IntrusionPanel : MonoBehaviour
{
    [SerializeField] private Button closeButton;
    [Tooltip("문 5개: 1단계부터")]
    [SerializeField] private Button[] cells;
    [SerializeField] private CanvasGroup[] cellGroups;
    [SerializeField] private Image[] portraits;
    [SerializeField] private TMP_Text[] nameTexts;
    [SerializeField] private TMP_Text[] hpTexts;
    [SerializeField] private TMP_Text[] rewardTexts;
    [Tooltip("창을 여는 난입 버튼. 이 버튼을 누른 것은 창 밖으로 치지 않는다.")]
    [SerializeField] private RectTransform openButton;

    private bool filled;

    public bool IsOpen => gameObject.activeSelf;

    private void Awake()
    {
        closeButton.onClick.AddListener(Close);
        for (int i = 0; i < cells.Length; i++)
        {
            int index = i;
            cells[i].onClick.AddListener(() => Call(index));
        }
    }

    public void Toggle()
    {
        if (IsOpen)
            Close();
        else
            Open();
    }

    // 열면 직업 선택을 푼다. 마지막 스테이지면 부를 수 없다고 메시지로 알린다.
    public void Open()
    {
        if (SummonManager.Instance != null)
            SummonManager.Instance.ClearSelection();
        gameObject.SetActive(true);
        Refresh();
        if (IntrusionManager.Instance != null && IntrusionManager.Instance.IsLastStage)
            GameMessage.Info("마지막 스테이지에서는 부를 수 없습니다");
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (OutsidePress.Pressed((RectTransform)transform, openButton))
        {
            Close();
            return;
        }

        Refresh();
    }

    private void Call(int index)
    {
        if (IntrusionManager.Instance != null && IntrusionManager.Instance.TryCall(index))
            Close();
    }

    private void Refresh()
    {
        IntrusionManager intrusion = IntrusionManager.Instance;
        if (intrusion == null || intrusion.Table == null)
            return;

        IntrusionTable.Level[] levels = intrusion.Table.levels;
        if (!filled)
            Fill(intrusion, levels);

        bool canCall = intrusion.CanCall;
        for (int i = 0; i < cells.Length; i++)
        {
            bool usable = canCall && i < levels.Length && levels[i].IsReady;
            cells[i].interactable = usable;
            cellGroups[i].alpha = usable ? 1f : 0.55f;
        }
    }

    // 단계 정보는 한 판 동안 바뀌지 않으므로 처음 열 때 한 번만 쓴다.
    private void Fill(IntrusionManager intrusion, IntrusionTable.Level[] levels)
    {
        filled = true;
        for (int i = 0; i < cells.Length; i++)
        {
            bool exists = i < levels.Length;
            cells[i].gameObject.SetActive(exists);
            if (!exists)
                continue;

            IntrusionTable.Level level = levels[i];
            bool ready = level.IsReady;
            portraits[i].enabled = ready;
            if (ready)
                portraits[i].sprite = level.enemy.idleSprite;
            nameTexts[i].text = ready ? level.enemy.enemyName : "준비 중";
            hpTexts[i].text = $"체력 {intrusion.HpOf(level):N0}";
            rewardTexts[i].text = intrusion.RewardOf(i + 1).ToString();
        }
    }
}
