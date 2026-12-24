using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance { get; private set; }

    [SerializeField] private Enemy enemyPrefab;

    [Tooltip("순환 경로. 마지막 지점 다음은 첫 지점으로 이어진다. 첫 지점에서 생성된다.")]
    [SerializeField] private Transform[] waypoints;
    [Tooltip("적 출발점 균열. 나오기 시작하면 열리고 다 나오면 닫힌다. 맵 배치 메뉴가 채운다.")]
    [SerializeField] private EnemyRift rift;

    // 죽은 적을 지우지 않고 꺼 두었다가 다음 적으로 다시 쓴다 (생성·파괴 끊김 방지).
    private readonly Stack<Enemy> pool = new Stack<Enemy>();

    private int runningSpawns;
    // 균열이 벌어져 첫 적이 나올 수 있는 시각. 같이 시작한 생성(보스 등)도 이때까지 기다린다.
    private float riftReadyTime;

    public bool IsSpawning => runningSpawns > 0;

    // 길 맨 아래 줄의 아래 끝 월드 y. 경로 지점은 칸 가운데라 반 칸 내린다. 없으면 NaN. 아래쪽 UI 자리(BottomUiArea)가 쓴다.
    public float PathBottomY
    {
        get
        {
            float y = float.PositiveInfinity;
            if (waypoints != null)
                foreach (Transform w in waypoints)
                    if (w != null)
                        y = Mathf.Min(y, w.position.y);
            return float.IsPositiveInfinity(y) ? float.NaN : y - 0.5f;
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    // 보스가 경로 위에서 적을 낳는다 (슬라임 킹 분열). position에서 나와 nextWaypoint로 이어 간다. 균열은 열지 않는다.
    public void SpawnAt(EnemyData data, int count, float hp, float speedMultiplier, Vector3 position, int nextWaypoint)
    {
        if (enemyPrefab == null || data == null)
            return;

        for (int i = 0; i < count; i++)
        {
            Enemy enemy = Get(position);
            enemy.Init(data, waypoints, hp, speedMultiplier, nextWaypoint);
        }
    }

    // 순환 경로 반 바퀴 지점과 거기서 향할 지점 번호 (난입 문 자리: 균열의 길 반대편).
    public Vector3 HalfwayPoint(out int nextWaypoint)
    {
        float total = 0f;
        for (int i = 0; i < waypoints.Length; i++)
            total += Vector2.Distance(waypoints[i].position, waypoints[(i + 1) % waypoints.Length].position);

        float left = total * 0.5f;
        for (int i = 0; i < waypoints.Length; i++)
        {
            nextWaypoint = (i + 1) % waypoints.Length;
            Vector3 from = waypoints[i].position, to = waypoints[nextWaypoint].position;
            float length = Vector2.Distance(from, to);
            if (left <= length)
                return Vector3.MoveTowards(from, to, left);
            left -= length;
        }

        nextWaypoint = 0;
        return waypoints[0].position;
    }

    // 난입 몬스터 1마리. 균열은 열지 않는다.
    public Enemy SpawnIntruder(EnemyData data, float hp, float speedMultiplier, Vector3 position, int nextWaypoint)
    {
        if (enemyPrefab == null || data == null)
            return null;

        Enemy enemy = Get(position);
        enemy.Init(data, waypoints, hp, speedMultiplier, nextWaypoint);
        return enemy;
    }

    // 다른 사람 화면에 그릴 적 (MultiView). 게임에는 끼지 않는다.
    public Enemy NewCopy(Transform parent)
    {
        Enemy enemy = Instantiate(enemyPrefab, parent);
        enemy.InitCopy(waypoints);
        return enemy;
    }

    // interval: 한 마리씩 나오는 간격(초)
    public void Spawn(EnemyData data, int count, float hp, float speedMultiplier, float interval)
    {
        if (enemyPrefab == null || waypoints == null || waypoints.Length == 0)
        {
            Debug.LogError("EnemySpawner: Enemy Prefab 또는 Waypoints가 설정되지 않았습니다.", this);
            return;
        }

        StartCoroutine(SpawnEnemies(data, count, hp, speedMultiplier, interval));
    }

    private IEnumerator SpawnEnemies(EnemyData data, int count, float hp, float speedMultiplier, float interval)
    {
        if (runningSpawns == 0 && rift != null)
        {
            rift.Open();
            riftReadyTime = Time.time + rift.OpenDelay;
        }

        runningSpawns++;
        if (Time.time < riftReadyTime)
            yield return new WaitForSeconds(riftReadyTime - Time.time);

        // 보스 등장: 경고 띠 · 이름 현판 (BossIntro)
        if (data.isBoss && BossIntro.Instance != null)
            BossIntro.Instance.Show(data.enemyName);

        for (int i = 0; i < count; i++)
        {
            Enemy enemy = Get(waypoints[0].position);
            enemy.Init(data, waypoints, hp, speedMultiplier);

            yield return new WaitForSeconds(interval);
        }

        runningSpawns--;
        if (runningSpawns == 0 && rift != null)
            rift.Close();
    }

    private Enemy Get(Vector3 position)
    {
        Enemy enemy = pool.Count > 0 ? pool.Pop() : null;
        if (enemy == null)
            return Instantiate(enemyPrefab, position, Quaternion.identity);

        enemy.transform.SetPositionAndRotation(position, Quaternion.identity);
        enemy.gameObject.SetActive(true);
        return enemy;
    }

    // 죽은 적을 풀에 돌려놓는다 (Enemy.Die).
    public void Release(Enemy enemy)
    {
        enemy.gameObject.SetActive(false);
        pool.Push(enemy);
    }
}
