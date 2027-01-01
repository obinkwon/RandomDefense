using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 고른 증강 줄과 설명 창 (Planning/09_증강_모드_명세서.md). 기준: Design/Preview/augment-preview.html
// 마나 결정 왼쪽에 고른 순서대로 놓는다. 아이콘을 누르면 그 증강의 설명이 위로 열리고, 다시 누르거나 창 밖을 누르면 닫힌다.
// 지정 증강이면 지정한 직업을 함께 적고, 열려 있는 동안 필드의 그 직업을 고른 것처럼 표시한다.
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
    [Tooltip("지정 증강일 때만 보이는 줄: 안내 글 · 얼굴 · 이름")]
    [SerializeField] private GameObject targetRow;
    [SerializeField] private TMP_Text targetLabel;
    [SerializeField] private RectTransform targetFace;
    [SerializeField] private TMP_Text targetName;

    private readonly List<AugmentTable.Augment> picked = new List<AugmentTable.Augment>();
    private int opened = -1;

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
        targetRow.SetActive(AugmentManager.HasTarget(augment.id));
        targetLabel.text = target != null ? "지정한 직업" : "아직 직업을 지정하지 않음";
        targetFace.gameObject.SetActive(target != null);
        targetName.gameObject.SetActive(target != null);
        if (target != null)
        {
            foreach (Transform old in targetFace)
                Destroy(old.gameObject);
            RecipeTablePanel.FaceBox(targetFace, target.JobData, 48f, targetName.font, null);
            targetName.text = target.JobData.jobName;
        }

        info.gameObject.SetActive(true);
        SummonManager.Instance.ShowAsSelected(target);
    }
}
