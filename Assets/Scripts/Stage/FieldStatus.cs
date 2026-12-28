using TMPro;
using UnityEngine;

// 길 위쪽 풀밭의 웨이브 깃발과 결계석 (세로형 미리보기 combine-preview-portrait.html).
// 결계석 수 = 라이프. 오른쪽부터 깨지고, 몬스터가 한계 수 이상이면 다음에 깨질 돌에 금이 간다.
// 메뉴 RandomDefense > 맵 배치 가 만든다.
public class FieldStatus : MonoBehaviour
{
    [Tooltip("왼쪽부터")]
    [SerializeField] private SpriteRenderer[] stones;
    [SerializeField] private Sprite stoneOk;
    [SerializeField] private Sprite stoneCrack;
    [SerializeField] private Sprite stoneGone;
    [SerializeField] private TMP_Text waveText;

    private int shownStage = -1, shownMax = -1;

    private void Update()
    {
        GameManager game = GameManager.Instance;
        StageManager stage = StageManager.Instance;
        if (game == null || stage == null)
            return;

        // 다른 사람의 화면을 보는 동안에는 그 사람의 웨이브와 라이프
        RoomPlayer other = MultiView.TargetPlayer;
        int current = other != null ? other.Stage : stage.CurrentStage;
        int life = other != null ? other.Life : game.Life;
        int enemies = other != null ? MultiView.EnemyCount : stage.CountTowardLimit();

        if (current != shownStage || stage.MaxStage != shownMax)
        {
            shownStage = current;
            shownMax = stage.MaxStage;
            waveText.text = stage.IsEndless ? $"{shownStage}" : $"{shownStage}/{shownMax}";
        }

        bool danger = enemies >= stage.EnemyLimit;
        for (int i = 0; i < stones.Length; i++)
            stones[i].sprite = i >= life ? stoneGone : danger && i == life - 1 ? stoneCrack : stoneOk;
    }
}
