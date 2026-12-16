using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 등급별 강화 창 (세로형 미리보기 combine-preview-portrait.html). 아래쪽 UI 자리(BottomArea)를 꽉 채운다.
// 머리줄(제목 · 설명 · 닫기) 아래 일반·고급·희귀·영웅 네모칸 4개. 칸을 누르면 그 등급이 1단계 강화된다.
// 닫기 버튼이나 창 밖(필드 포함)을 누르면 닫힌다. 필드를 누른 것은 평소처럼 동작한다.
public class UpgradePanel : MonoBehaviour
{
    [SerializeField] private Button closeButton;
    [Tooltip("칸 4개: 일반·고급·희귀·영웅 순서")]
    [SerializeField] private Button[] cells;
    [SerializeField] private JobTag[] gradeTags;
    [SerializeField] private TMP_Text[] levelTexts;
    [SerializeField] private TMP_Text[] costTexts;
    [SerializeField] private GameObject[] costIcons;
    [SerializeField] private CanvasGroup[] cellGroups;
    [Tooltip("강화되면 칸 안을 등급 색으로 번쩍이는 막 (테두리 안쪽, 글자 아래)")]
    [SerializeField] private Image[] flashes;
    [Tooltip("창을 여는 강화 버튼. 이 버튼을 누른 것은 창 밖으로 치지 않는다.")]
    [SerializeField] private RectTransform openButton;

    private static readonly Color CostColor = new Color32(0xf3, 0xe6, 0xd0, 0xff);
    private static readonly Color PoorColor = new Color32(0xff, 0x8a, 0x8a, 0xff);
    private static readonly Color MaxColor = new Color32(0xff, 0xe2, 0xa8, 0xff);

    // 칸마다 마지막으로 쓴 값. 바뀔 때만 글자를 새로 만든다.
    private readonly int[] shownLevels = { -1, -1, -1, -1 };
    private readonly int[] shownCosts = { -1, -1, -1, -1 };
    private readonly int[] shownPoor = { -1, -1, -1, -1 };

    public bool IsOpen => gameObject.activeSelf;

    private void Awake()
    {
        closeButton.onClick.AddListener(Close);
        for (int i = 0; i < cells.Length; i++)
        {
            JobGrade grade = UpgradeManager.Grades[i];
            gradeTags[i].SetGrade(grade);
            cells[i].onClick.AddListener(() => Upgrade(grade));
        }
    }

    public void Toggle()
    {
        if (IsOpen)
            Close();
        else
            Open();
    }

    // 열면 직업 선택과 조합·판매·이동 모드를 푼다. 게임은 멈추지 않는다.
    public void Open()
    {
        if (SummonManager.Instance != null)
            SummonManager.Instance.ClearSelection();
        gameObject.SetActive(true);
        Refresh();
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

    private void Upgrade(JobGrade grade)
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        if (upgrades == null)
            return;

        switch (upgrades.TryUpgrade(grade))
        {
            case UpgradeManager.Result.Done:
                Flash(System.Array.IndexOf(UpgradeManager.Grades, grade));
                GameUI.Toast($"{JobTag.GradeName(grade)} 강화 Lv {upgrades.Level(grade)} (피해량·공격속도 +{upgrades.Level(grade) * upgrades.DamageStep:0.##}%)");
                break;
            case UpgradeManager.Result.Max:
                GameUI.Toast("이미 최고 단계예요");
                break;
            default:
                GameUI.Toast("마나 결정이 부족해요");
                break;
        }
        Refresh();
    }

    // 강화 효과 (미리보기와 같음): 칸이 1.06배로 커졌다 돌아오고(0.25초), 칸 안이 등급 색(알파 0.6)으로 0.12초 번쩍인 뒤 0.3초 동안 사라진다.
    // 배속·일시정지와 상관없이 실제 시간으로 움직인다.
    private const float PunchScale = 1.06f, PunchTime = 0.25f, FlashHold = 0.12f, FlashFade = 0.3f, FlashAlpha = 0.6f;
    private readonly Coroutine[] flashRoutines = new Coroutine[4];

    private void Flash(int i)
    {
        if (i < 0 || flashes == null || i >= flashes.Length || flashes[i] == null)
            return;
        if (flashRoutines[i] != null)
            StopCoroutine(flashRoutines[i]);
        flashRoutines[i] = StartCoroutine(FlashRoutine(i));
    }

    private System.Collections.IEnumerator FlashRoutine(int i)
    {
        Transform cell = cells[i].transform;
        Image flash = flashes[i];
        Color color = RecipeTablePanel.GradeColor(UpgradeManager.Grades[i]);
        float end = FlashHold + FlashFade;
        for (float t = 0f; t < end; t += Time.unscaledDeltaTime)
        {
            float punch = t < PunchTime ? Mathf.Sin(Mathf.PI * t / PunchTime) : 0f;
            cell.localScale = Vector3.one * (1f + (PunchScale - 1f) * punch);
            color.a = FlashAlpha * (t < FlashHold ? 1f : 1f - (t - FlashHold) / FlashFade);
            flash.color = color;
            yield return null;
        }
        ResetFlash(i);
        flashRoutines[i] = null;
    }

    private void ResetFlash(int i)
    {
        cells[i].transform.localScale = Vector3.one;
        flashes[i].color = Color.clear;
    }

    // 효과 도중에 창을 닫으면 원래대로 둔다.
    private void OnDisable()
    {
        for (int i = 0; i < cells.Length; i++)
        {
            flashRoutines[i] = null;
            if (flashes != null && i < flashes.Length && flashes[i] != null)
                ResetFlash(i);
        }
    }

    // 칸: Lv · 지금 효과(+%) · 다음 비용(마나 결정 아이콘 + 숫자, 10단계면 MAX). 마나 결정이 모자라면 흐리게, 비용은 빨갛게.
    private void Refresh()
    {
        UpgradeManager upgrades = UpgradeManager.Instance;
        if (upgrades == null)
            return;

        int crystals = ManaCrystalManager.Instance.CurrentCrystals;
        for (int i = 0; i < cells.Length; i++)
        {
            JobGrade grade = UpgradeManager.Grades[i];
            int level = upgrades.Level(grade);
            bool max = upgrades.IsMax(grade);
            int cost = max ? 0 : upgrades.NextCost(grade);
            int poor = !max && crystals < cost ? 1 : 0;

            if (level != shownLevels[i])
            {
                shownLevels[i] = level;
                levelTexts[i].text = $"Lv {level}\n<color=#7DFF8A>+{level * upgrades.DamageStep:0.##}%</color>";
            }

            if (cost != shownCosts[i] || poor != shownPoor[i])
            {
                shownCosts[i] = cost;
                shownPoor[i] = poor;
                costIcons[i].SetActive(!max);
                costTexts[i].text = max ? "MAX" : cost.ToString();
                costTexts[i].color = max ? MaxColor : poor == 1 ? PoorColor : CostColor;
                cellGroups[i].alpha = poor == 1 ? 0.55f : 1f;
            }
        }
    }
}
