using UnityEngine;
using UnityEngine.InputSystem;

// 창 밖을 눌렀는지 (조합표·등급 강화 창을 닫을 때). 누른 그 순간만 본다.
public static class OutsidePress
{
    // 이번 프레임에 눌렀고, 그 자리가 inside 중 켜져 있는 어느 칸에도 없으면 true.
    public static bool Pressed(params RectTransform[] inside)
    {
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame)
            return false;

        Vector2 position = pointer.position.ReadValue();
        foreach (RectTransform rt in inside)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy)
                continue;

            Canvas canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            if (RectTransformUtility.RectangleContainsScreenPoint(rt, position, cam))
                return false;
        }
        return true;
    }
}
