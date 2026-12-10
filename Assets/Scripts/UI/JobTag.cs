using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 직업의 등급·역할 이름표 (Prefabs/UI/Tag_Job). 색 바탕에 글자 하나. 프리팹은 UiPrefabBuilder가 만든다.
// 등급·역할의 이름과 역할 색은 여기서만 정한다.
public class JobTag : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text label;

    public void SetGrade(JobGrade grade)
    {
        label.text = GradeName(grade);
        background.color = RecipeTablePanel.GradeColor(grade);
    }

    public void SetRole(JobRole role)
    {
        label.text = RoleName(role);
        background.color = RoleColor(role);
    }

    // 공격 타입: 주문력이 공격력보다 크면 마법
    public void SetAttackType(bool magic)
    {
        label.text = magic ? "마법" : "물리";
        background.color = magic ? new Color32(0x5a, 0x4a, 0xc0, 0xff) : new Color32(0x8a, 0x6a, 0x3a, 0xff);
    }

    public static string GradeName(JobGrade grade)
    {
        switch (grade)
        {
            case JobGrade.Advanced: return "고급";
            case JobGrade.Rare: return "희귀";
            case JobGrade.Hero: return "영웅";
            case JobGrade.Hidden: return "히든";
            default: return "일반";
        }
    }

    public static string RoleName(JobRole role)
    {
        switch (role)
        {
            case JobRole.Area: return "광역 딜러";
            case JobRole.Slow: return "군중 제어";
            case JobRole.Buff: return "서포터";
            default: return "단일 딜러";
        }
    }

    // 등급 색(회색·초록·파랑·보라)과 겹치지 않게 고른 색
    public static Color RoleColor(JobRole role)
    {
        switch (role)
        {
            case JobRole.Area: return new Color32(0xc7, 0x7a, 0x22, 0xff);
            case JobRole.Slow: return new Color32(0x2a, 0x9a, 0x9a, 0xff);
            case JobRole.Buff: return new Color32(0xc6, 0x5a, 0x94, 0xff);
            default: return new Color32(0xb5, 0x48, 0x3a, 0xff);
        }
    }
}
