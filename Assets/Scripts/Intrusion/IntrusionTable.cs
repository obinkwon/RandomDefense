using System;
using UnityEngine;

// 난입 수치 (Planning/06_난입_명세서.md). 에셋: Assets/Data/Intrusions/IntrusionTable.asset
[CreateAssetMenu(
    fileName = "IntrusionTable",
    menuName = "Random Job Defense/Intrusion Table"
)]
public class IntrusionTable : ScriptableObject
{
    [Serializable]
    public class Level
    {
        [Tooltip("나오는 몬스터. 그림이 없으면 그 단계는 '준비 중'으로 막힌다")]
        public EnemyData enemy;
        [Tooltip("쉬움 기준 체력. 난이도 체력 배율을 곱한다")]
        public float hp;
        [Tooltip("성공하면 받는 마나 결정 (난이도와 상관없음)")]
        public int reward;

        public bool IsReady => enemy != null && enemy.idleSprite != null;
    }

    [Tooltip("몬스터가 나온 때부터 잡아야 하는 시간(초)")]
    public float timeLimit = 40f;
    [Tooltip("부른 때부터 다시 부를 수 있을 때까지(초). 모든 단계가 함께 쓴다")]
    public float cooldown = 90f;
    [Tooltip("1단계부터 차례로")]
    public Level[] levels;

    [Header("Look")]
    [Tooltip("같은 종류의 일반 적보다 몇 배 크게")]
    public float bodyScale = 1.3f;
    public Color bodyTint = new Color(1f, 0.82f, 0.8f);
}
