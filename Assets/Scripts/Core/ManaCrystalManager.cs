using UnityEngine;

// 소환 재화 "마나 결정"을 관리한다.
public class ManaCrystalManager : MonoBehaviour
{
    public static ManaCrystalManager Instance { get; private set; }

    private int currentCrystals;

    public int CurrentCrystals => currentCrystals;

    private void Awake()
    {
        Instance = this;
    }

    // GameManager.Awake 뒤여야 규칙을 읽을 수 있다.
    private void Start()
    {
        currentCrystals = DailyTable.Pick(DailyTable.Now.startCrystals, GameManager.Instance.Rules.startCrystals);
    }

    // 멀티에서 저장한 값으로 되돌린다.
    public void Restore(int crystals) => currentCrystals = crystals;

    public void AddCrystals(int amount)
    {
        if (amount <= 0)
            return;

        currentCrystals += amount;
    }

    public bool SpendCrystals(int amount)
    {
        if (amount <= 0)
            return false;

        if (currentCrystals < amount)
        {
            Debug.Log("마나 결정이 부족합니다.");
            return false;
        }

        currentCrystals -= amount;
        return true;
    }
}
