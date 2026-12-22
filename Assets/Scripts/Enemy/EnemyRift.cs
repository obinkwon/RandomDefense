using System.Collections;
using UnityEngine;

// 적 출발점의 보라 균열. 적이 나오기 시작하면 열리고(rift_open), 다 나올 때까지 일렁이다가(rift_loop),
// 다 나오면 닫히고(rift_close) 사라진다. 한 장 0.15초. 메뉴 RandomDefense > 맵 배치 가 탑 문 앞에 만든다.
[RequireComponent(typeof(SpriteRenderer), typeof(FrameAnimator))]
public class EnemyRift : MonoBehaviour
{
    public const float FrameTime = 0.15f;

    private SpriteRenderer spriteRenderer;
    private FrameAnimator animator;
    private Coroutine running;
    private bool isOpen;

    // 다 열리기까지 걸리는 시간. 첫 적은 이만큼 기다렸다가 나온다(벌어지는 중에 나오게 한 장 일찍).
    public float OpenDelay
    {
        get
        {
            Sprite[] frames = Library != null ? Library.riftOpen : null;
            return frames == null || frames.Length == 0 ? 0f : (frames.Length - 1) * FrameTime;
        }
    }

    private static EffectLibrary Library => EffectLibrary.Instance;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<FrameAnimator>();
        animator.FramesPerSecond = 1f / FrameTime;
        spriteRenderer.enabled = false;
    }

    // 이미 열려 있으면 그대로 둔다. 닫히는 중이면 다시 연다.
    public void Open()
    {
        if (isOpen || Library == null)
            return;

        isOpen = true;
        Restart(OpenRoutine());
    }

    public void Close()
    {
        if (!isOpen || Library == null)
            return;

        isOpen = false;
        Restart(CloseRoutine());
    }

    private void Restart(IEnumerator routine)
    {
        if (running != null)
            StopCoroutine(running);
        running = StartCoroutine(routine);
    }

    private IEnumerator OpenRoutine()
    {
        Sprite[] open = Library.riftOpen;
        Sprite[] loop = Library.riftLoop;
        spriteRenderer.enabled = true;

        if (open != null && open.Length > 0)
        {
            animator.PlayOnce(open, open[open.Length - 1]);
            yield return new WaitForSeconds(open.Length * FrameTime);
        }

        if (loop == null || loop.Length == 0)
            yield break;

        // 이펙트 OFF면 일렁이지 않고 다 열린 그림으로 멈춘다. 열린 동안 설정을 바꿔도 바로 따른다.
        // Close가 이 코루틴을 멈춘다.
        Sprite still = open != null && open.Length > 0 ? open[open.Length - 1] : loop[0];
        while (true)
        {
            bool on = EffectToggle.On;
            if (on)
                animator.PlayLoop(loop);
            else
                animator.SetSprite(still);
            while (on == EffectToggle.On)
                yield return null;
        }
    }

    private IEnumerator CloseRoutine()
    {
        Sprite[] close = Library.riftClose;
        if (close != null && close.Length > 0)
        {
            animator.PlayOnce(close, close[close.Length - 1]);
            yield return new WaitForSeconds(close.Length * FrameTime);
        }

        animator.SetSprite(null);
        spriteRenderer.enabled = false;
        running = null;
    }
}
