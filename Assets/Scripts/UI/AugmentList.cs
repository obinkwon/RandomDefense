using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 고른 증강 줄과 설명 창 (Planning/09_증강_모드_명세서.md). 기준: Design/Preview/augment-preview.html
// 마나 결정 위 가운데에 고른 순서대로 놓는다. 강화·난입 창이 열려 있으면 숨긴다 (GameUI). 아이콘을 누르면 그 증강의 설명이 위로 열리고, 다시 누르거나 창 밖을 누르면 닫힌다.
// 운명의 주사위와 스킬 룰렛이면 이번 웨이브에 나온 눈과 스킬을 함께 적는다. 지정 증강이면 지정한 직업을 함께 적고, 열려 있는 동안 필드의 그 직업을 고른 것처럼 표시한다.
public class AugmentList : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public Button button; // 설명 창 안의 칸에는 없다
        [Tooltip("설명을 열어 둔 칸의 밝은 테두리")]
        public GameObject outline;
        public AugmentFrame frame;
        public Image icon;
    }

    private static readonly string[] TierNames = { "실버", "골드", "프리즘" };

    [Tooltip("왼쪽부터. 어려움에서 최대 5개")]
    [SerializeField] private Slot[] slots;
    [SerializeField] private RectTransform info;
    [SerializeField] private Slot infoSlot;
    [SerializeField] private TMP_Text infoName;
    [SerializeField] private TMP_Text infoEffect;
    [Tooltip("지정 증강, 주사위, 룰렛일 때만 보이는 줄: 안내 글 · 그림(얼굴, 눈, 스킬 아이콘) · 이름")]
    [SerializeField] private GameObject targetRow;
    [SerializeField] private TMP_Text targetLabel;
    [SerializeField] private RectTransform targetFace;
    [SerializeField] private TMP_Text targetName;

    private readonly List<AugmentTable.Augment> picked = new List<AugmentTable.Augment>();
    private int opened = -1;
    private JobData shownSkill; // 설명 창에 적은 룰렛 스킬
    private int shownPips;      // 설명 창에 적은 주사위 눈

    private void Awake()
    {
        info.gameObject.SetActive(false);
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].button.onClick.AddListener(() => Toggle(index));
            slots[i].button.gameObject.SetActive(false);
            slots[i].outline.SetActive(false);
        }
    }

    private void Update()
    {
        if (opened >= 0 && OutsidePress.Pressed((RectTransform)transform, info))
            Close();
        // 창을 열어 둔 채 웨이브가 바뀌면 새로 나온 눈과 스킬로 바꾼다.
        if (opened < 0)
            return;
        if (picked[opened].id == AugmentManager.Roulette && AugmentManager.RolledSkill != shownSkill)
            ShowSkill();
        else if (picked[opened].id == AugmentManager.Dice && AugmentManager.Pips != shownPips)
            ShowPips();
    }

    private void ShowSkill()
    {
        shownSkill = AugmentManager.RolledSkill;
        bool has = shownSkill != null;
        ShowRow(has ? "이번 웨이브 스킬" : "다음 웨이브부터 스킬을 뽑음", has ? shownSkill.skillName : null);
        if (has)
            ShowPicture(shownSkill.skillIcon);
    }

    private void ShowPips()
    {
        shownPips = AugmentManager.Pips;
        bool has = shownPips > 0;
        ShowRow(has ? "이번 웨이브 눈" : "다음 웨이브부터 주사위를 굴림", has ? $"{shownPips} (피해량 +{AugmentManager.DamagePercent:0.##}%)" : null);
        if (has)
            ShowPicture(EffectLibrary.Instance.augmentDice[shownPips - 1]);
    }

    // 눈(64×64)은 원본 크기, 스킬 아이콘(32×32)은 2배
    private void ShowPicture(Sprite sprite)
    {
        SetPictureSize(64f);
        Image icon = new GameObject("Picture", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.sprite = sprite;
        icon.raycastTarget = false;
        icon.rectTransform.SetParent(targetFace, false);
        icon.rectTransform.sizeDelta = new Vector2(64f, 64f);
    }

    private void SetPictureSize(float size)
    {
        LayoutElement layout = targetFace.GetComponent<LayoutElement>();
        layout.preferredWidth = layout.preferredHeight = size;
    }

    // 효과 밑의 줄. 이름이 없으면 안내 글만 보인다. 그림 칸은 비워 두므로 부른 쪽이 채운다.
    private void ShowRow(string label, string itemName)
    {
        bool has = itemName != null;
        targetRow.SetActive(true);
        targetLabel.text = label;
        targetName.text = itemName;
        targetName.gameObject.SetActive(has);
        targetFace.gameObject.SetActive(has);
        SetPictureSize(48f); // 얼굴 칸
        foreach (Transform old in targetFace)
            Destroy(old.gameObject);
    }

    public void Add(AugmentTable.Augment augment, Sprite kindSprite)
    {
        if (picked.Count >= slots.Length)
            return;

        Slot slot = slots[picked.Count];
        picked.Add(augment);
        slot.frame.SetTier(augment.tier);
        slot.icon.sprite = kindSprite;
        slot.button.gameObject.SetActive(true);
    }

    public void Show(bool show)
    {
        if (gameObject.activeSelf == show)
            return;
        Close();
        gameObject.SetActive(show);
    }

    public void Close()
    {
        if (opened < 0)
            return;

        slots[opened].outline.SetActive(false);
        opened = -1;
        info.gameObject.SetActive(false);
        SummonManager.Instance.ShowAsSelected(null);
    }

    private void Toggle(int index)
    {
        bool close = opened == index;
        Close();
        if (close)
            return;

        opened = index;
        AugmentTable.Augment augment = picked[index];
        slots[index].outline.SetActive(true);
        infoSlot.frame.SetTier(augment.tier);
        infoSlot.icon.sprite = slots[index].icon.sprite;
        infoName.text = $"{augment.name}  <size=18><color=#D9C7A8>{TierNames[(int)augment.tier]} · {AugmentPanel.KindNames[(int)augment.kind]}</color></size>";
        infoEffect.text = AugmentPanel.Mark(augment.effect);

        JobUnit target = AugmentManager.TargetOf(augment.id);
        if (augment.id == AugmentManager.Roulette)
            ShowSkill();
        else if (augment.id == AugmentManager.Dice)
            ShowPips();
        else if (AugmentManager.HasTarget(augment.id))
        {
            ShowRow(target != null ? "지정한 직업" : "아직 직업을 지정하지 않음", target != null ? target.JobData.jobName : null);
            if (target != null)
                RecipeTablePanel.FaceBox(targetFace, target.JobData, 48f, targetName.font, null);
        }
        else
            targetRow.SetActive(false);

        info.gameObject.SetActive(true);
        SummonManager.Instance.ShowAsSelected(target);
    }
}
