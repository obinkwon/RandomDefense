using System.Collections.Generic;
using UnityEngine;

// EffectLibrary가 재생하는 이펙트 오브젝트. 다 쓰면 지우지 않고 꺼 두었다가 다음 이펙트에 다시 쓴다 (생성·파괴 끊김 방지).
// 다 쓴 이펙트를 직접 지울 때는 Destroy 대신 EffectLibrary.Release를 쓴다.
[RequireComponent(typeof(SpriteRenderer), typeof(FrameAnimator))]
public class PooledEffect : MonoBehaviour
{
    private const float DefaultFramesPerSecond = 10f;
    private static readonly Stack<PooledEffect> Pool = new Stack<PooledEffect>();

    public SpriteRenderer Renderer { get; private set; }
    public FrameAnimator Animator { get; private set; }
    // 꺼내 쓸 때마다 바뀌는 번호. 이펙트를 붙잡아 둔 쪽이 아직 같은 재생인지 확인할 때 쓴다.
    public int UseId { get; private set; }
    private static int nextUseId;

    private float life; // 0이면 Release를 부를 때까지 계속 (반복 이펙트)
    private float age;
    private bool released;
    private Material baseMaterial;
    private System.Action<PooledEffect, float> step; // Animate로 받은 매 프레임 동작

    private void Awake()
    {
        Renderer = GetComponent<SpriteRenderer>();
        Animator = GetComponent<FrameAnimator>();
        baseMaterial = Renderer.sharedMaterial;
    }

    public static PooledEffect Get(Vector3 position, int sortingOrder)
    {
        PooledEffect fx = null;
        // 씬이 바뀌면 지워진 것이 남아 있을 수 있으니 건너뛴다.
        while (fx == null && Pool.Count > 0)
            fx = Pool.Pop();

        if (fx == null)
            fx = new GameObject("Effect", typeof(SpriteRenderer), typeof(FrameAnimator), typeof(PooledEffect)).GetComponent<PooledEffect>();

        Transform t = fx.transform;
        t.SetParent(null, false);
        t.SetPositionAndRotation(position, Quaternion.identity);
        t.localScale = Vector3.one;
        fx.Renderer.enabled = true;
        fx.Renderer.sprite = null;
        fx.Renderer.flipX = false;
        fx.Renderer.flipY = false;
        fx.Renderer.color = Color.white;
        fx.Renderer.sharedMaterial = fx.baseMaterial;
        fx.Renderer.sortingOrder = sortingOrder;
        fx.Animator.FramesPerSecond = DefaultFramesPerSecond;
        fx.life = 0f;
        fx.age = 0f;
        fx.step = null;
        fx.released = false;
        fx.UseId = ++nextUseId;
        fx.gameObject.SetActive(true);
        return fx;
    }

    // seconds 뒤에 저절로 돌려놓는다.
    public void ReleaseAfter(float seconds)
    {
        life = Mathf.Max(seconds, 0.0001f);
    }

    // 프레임 그림 대신 코드로 움직이는 이펙트. seconds 동안 매 프레임 onStep(이펙트, 지난 시간)을 부르고 돌려놓는다.
    public void Animate(float seconds, System.Action<PooledEffect, float> onStep)
    {
        ReleaseAfter(seconds);
        step = onStep;
        step(this, 0f);
    }

    public void Release()
    {
        if (released)
            return;

        released = true;
        step = null;
        Animator.SetSprite(null);
        transform.SetParent(null, false);
        gameObject.SetActive(false);
        Pool.Push(this);
    }

    private void Update()
    {
        if (life <= 0f)
            return;

        age += Time.deltaTime;
        if (age >= life)
            Release();
        else
            step?.Invoke(this, age);
    }
}
