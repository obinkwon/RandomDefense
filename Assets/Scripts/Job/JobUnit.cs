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
    public int SlotIndex { get; private set; } = -1;
    public FrameAnimator Animator { get; private set; }

    public void Init(JobData job, int slotIndex)
    {
        jobData = job;
        SlotIndex = slotIndex;
        name = $"JobUnit_{job.id}";

        // 프리팹에 없으면 붙인다. 직업 스프라이트가 없으면 임시 이미지를 쓴다.
        Animator = TryGetComponent(out FrameAnimator animator) ? animator : gameObject.AddComponent<FrameAnimator>();
        Animator.SetSprite(job.RestSprite != null ? job.RestSprite : placeholderSprite);
    }

    // 꾹 눌러 끄는 동안 true. 공격하지 않고 원래 칸에 흐린 대기 그림으로 남는다 (JobAttack이 본다).
    public bool Held { get; private set; }

    public void SetHeld(bool held)
    {
        Held = held;
        Animator.SetSprite(held ? Portrait : jobData.RestSprite != null ? jobData.RestSprite : placeholderSprite);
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
}
