using UnityEngine;

// 스프라이트 프레임을 바꿔 그리는 간단한 애니메이션. 반복 재생하거나 한 번 재생 후 대기 스프라이트로 돌아간다.
[RequireComponent(typeof(SpriteRenderer))]
public class FrameAnimator : MonoBehaviour
{
    [SerializeField] private float framesPerSecond = 10f;

    public float FramesPerSecond { get => framesPerSecond; set => framesPerSecond = value; }

    // 배속·일시정지와 상관없이 실제 시간으로 넘긴다.
    public bool UnscaledTime { get; set; }

    private SpriteRenderer spriteRenderer;
    private Sprite[] frames;
    private Sprite restSprite;
    private bool loop;
    // 장마다 보여 줄 시간(초). null이면 framesPerSecond로 똑같이 넘긴다.
    private float[] durations;

    // 지금 그리는 프레임 번호. 재생 중이 아니면 -1.
    public int FrameIndex { get; private set; } = -1;
    private float timer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetSprite(Sprite sprite)
    {
        frames = null;
        FrameIndex = -1;
        if (sprite != null)
            spriteRenderer.sprite = sprite;
    }

    public void PlayLoop(Sprite[] newFrames)
    {
        Play(newFrames, true, null, null);
    }

    // frameTimes: 장마다 보여 줄 시간(초). 장 수와 다르면 무시하고 framesPerSecond로 똑같이 넘긴다.
    public void PlayOnce(Sprite[] newFrames, Sprite rest, float[] frameTimes = null)
    {
        Play(newFrames, false, rest, frameTimes);
    }

    private void Play(Sprite[] newFrames, bool repeat, Sprite rest, float[] frameTimes)
    {
        if (newFrames == null || newFrames.Length == 0)
            return;

        frames = newFrames;
        durations = frameTimes != null && frameTimes.Length == newFrames.Length ? frameTimes : null;
        loop = repeat;
        restSprite = rest;
        timer = 0f;
        FrameIndex = 0;
        spriteRenderer.sprite = frames[0];
    }

    private void Update()
    {
        if (frames == null)
            return;

        timer += UnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        int index = IndexAt(timer);

        if (index >= frames.Length)
        {
            if (loop)
            {
                timer %= TotalTime();
                index = Mathf.Min(IndexAt(timer), frames.Length - 1);
            }
            else
            {
                SetSprite(restSprite);
                return;
            }
        }

        FrameIndex = index;
        spriteRenderer.sprite = frames[index];
    }

    // time 시점에 그릴 장 번호. 마지막 장을 지났으면 frames.Length 이상.
    private int IndexAt(float time)
    {
        if (durations == null)
            return (int)(time * framesPerSecond);

        for (int i = 0; i < durations.Length; i++)
        {
            time -= durations[i];
            if (time < 0f)
                return i;
        }

        return durations.Length;
    }

    private float TotalTime()
    {
        if (durations == null)
            return frames.Length / framesPerSecond;

        float total = 0f;
        foreach (float duration in durations)
            total += duration;
        return total;
    }
}
