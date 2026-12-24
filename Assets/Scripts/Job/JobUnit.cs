using UnityEngine;

// 필드 칸에 배치된 직업 하나.
public class JobUnit : MonoBehaviour
{
    [SerializeField] private JobData jobData;
    [Tooltip("직업 이미지가 아직 없을 때 쓰는 임시 이미지 (조합 결과 등)")]
    [SerializeField] private Sprite placeholderSprite;

    public JobData JobData => jobData;
    // 기본 이미지 (정보 팝업 등). 직업 이미지가 없으면 임시 이미지
    public Sprite Portrait => jobData.idleSprite != null ? jobData.idleSprite : placeholderSprite;
    // 필드에서 공격하지 않을 때 서 있는 그림: 공격 마지막 장(6번). 공격 그림이 없으면 기본 이미지
    public Sprite FieldSprite => FieldSpriteOf(jobData);
    public Sprite FieldSpriteOf(JobData job) => job.attackFrames != null && job.attackFrames.Length > 0
        ? job.attackFrames[job.attackFrames.Length - 1]
        : job.idleSprite != null ? job.idleSprite : placeholderSprite;
    public int SlotIndex { get; private set; } = -1;
    public FrameAnimator Animator { get; private set; }

    public void Init(JobData job, int slotIndex)
    {
        jobData = job;
        SlotIndex = slotIndex;
        name = $"JobUnit_{job.id}";

        // 프리팹에 없으면 붙인다. 직업 스프라이트가 없으면 임시 이미지를 쓴다.
        Animator = TryGetComponent(out FrameAnimator animator) ? animator : gameObject.AddComponent<FrameAnimator>();
        Animator.SetSprite(FieldSprite);
    }

    // 꾹 눌러 끄는 동안 true. 공격하지 않고 원래 칸에 흐린 대기 그림으로 남는다 (JobAttack이 본다).
    public bool Held { get; private set; }

    public void SetHeld(bool held)
    {
        Held = held;
        Animator.SetSprite(held ? Portrait : FieldSprite);
        RefreshColor();
    }

    // 몸 위에 겹치는 이펙트(올인)가 잘 보이도록 그동안 몸만 절반 밝기로 어둡게 한다.
    private bool dimmed;

    public void SetDimmed(bool on)
    {
        dimmed = on;
        RefreshColor();
    }

    private void RefreshColor()
    {
        float light = dimmed ? 0.5f : 1f;
        GetComponent<SpriteRenderer>().color = new Color(light, light, light, Held ? 0.35f : 1f);
    }

    // 다른 칸으로 옮긴다 (꾹 눌러 이동·자리 바꿈).
    public void MoveTo(int slotIndex, Vector3 position)
    {
        SlotIndex = slotIndex;
        transform.position = position;
    }

    // 조합 재료 테두리: 같은 그림을 한 색으로 칠해 몸 뒤에서 상하좌우로 조금씩 어긋나게 겹친다.
    // 몸 그림의 검은 외곽선 바깥에 OutlineWidth만큼 색이 보인다. 선택 꺾쇠(-3) 위, 몸(0)과 발밑 이펙트(-1) 뒤.
    private const float OutlineWidth = 3f / 109f; // 유닛 그림 3px
    private const int OutlineOrder = -2;
    private static readonly Vector3[] OutlineOffsets = { Vector3.up, Vector3.down, Vector3.left, Vector3.right };
    private SpriteRenderer[] outline;
    private bool outlined;

    // color가 null이면 테두리를 지운다.
    public void SetOutline(Color? color)
    {
        outlined = color.HasValue;
        if (outlined && outline == null)
        {
            outline = new SpriteRenderer[OutlineOffsets.Length];
            for (int i = 0; i < outline.Length; i++)
            {
                outline[i] = new GameObject("Outline", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                outline[i].transform.SetParent(transform, false);
                outline[i].transform.localPosition = OutlineOffsets[i] * OutlineWidth;
                outline[i].sharedMaterial = EffectLibrary.Instance.unitOutline;
                outline[i].sortingOrder = OutlineOrder;
            }
        }

        if (outlined)
        {
            foreach (SpriteRenderer part in outline)
                part.color = color.Value;
        }

        SyncOutline();
    }

    // 공격 프레임과 보는 방향이 Update에서 바뀐 뒤에 따라간다.
    private void LateUpdate()
    {
        if (outlined)
            SyncOutline();
    }

    // 끄는 동안에는 몸이 반투명해서 뒤가 비치므로 숨긴다.
    private void SyncOutline()
    {
        if (outline == null)
            return;

        SpriteRenderer body = GetComponent<SpriteRenderer>();
        foreach (SpriteRenderer part in outline)
        {
            part.enabled = outlined && !Held;
            part.sprite = body.sprite;
            part.flipX = body.flipX;
        }
    }
}
