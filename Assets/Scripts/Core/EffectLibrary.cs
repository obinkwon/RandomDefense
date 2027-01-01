using UnityEngine;

// 이펙트 프레임 모음. Assets/Resources/EffectLibrary.asset 하나를 두고 어디서든 EffectLibrary.Instance로 쓴다.
// 2×2 시트를 4프레임으로 자르고 배경을 투명하게 지웠다. 이름과 용도는 "랜덤직업디펜스 공통 이펙트 시안" 기준.
[CreateAssetMenu(fileName = "EffectLibrary", menuName = "Random Job Defense/Effect Library")]
public class EffectLibrary : ScriptableObject
{
    [Tooltip("summon_portal: 균열 → 벌어짐 → 차원문이 생김 → 차원문 (4프레임, 한 장에 0.15초)")]
    public Sprite[] summonPortal;
    [Tooltip("intrusion_portal: 난입 문. 소환 차원문을 붉은색으로 바꾼 것 (4프레임, 한 장에 0.15초). 닫힐 때는 거꾸로")]
    public Sprite[] intrusionPortal;
    [Tooltip("intrusion_aura: 난입 몬스터 몸 뒤에서 계속 일렁이는 검붉은 연기 (144×128, 가운데 기준, 몸과 같이 커짐, 한 장 0.15초 반복)")]
    public Sprite[] intrusionAura;
    [Tooltip("combine_resonance: 빛 구슬이 모여 섬광 → 고리")]
    public Sprite[] combineResonance;
    [Tooltip("combine_hidden: 히든 직업 조합. 물음표가 깨진다")]
    public Sprite[] combineHidden;
    [Tooltip("적 처치: 죽는 순간 몸을 하얗게 보이는 재질 (Enemy.PlayDeath)")]
    public Material enemyDeathFlash;
    [Tooltip("적 처치: 머리 위로 떠오르는 작은 마나 결정 (icon_crystal)")]
    public Sprite enemyDeathCrystal;
    [Tooltip("sell: 연기 → 펑 → 마나 결정 (판매 버튼이 생기면 쓴다)")]
    public Sprite[] sell;
    [Tooltip("combine_pick: 조합 모드에서 고른 직업 발판과 빛 오오라 (반복)")]
    public Sprite[] combinePick;
    [Tooltip("upgrade_aura_normal: 일반 등급을 강화하는 순간 그 등급 직업마다 발밑에서 한 번. 발판 → 빛줄기 → 솟구침 → 흩어짐 (128×128, 발판 가운데 = 발밑, 몸 뒤, 한 장 0.1초)")]
    public Sprite[] upgradeNormal;
    [Tooltip("upgrade_aura_advanced: 고급 등급 색")]
    public Sprite[] upgradeAdvanced;
    [Tooltip("upgrade_aura_rare: 희귀 등급 색")]
    public Sprite[] upgradeRare;
    [Tooltip("upgrade_aura_hero: 영웅 등급 색")]
    public Sprite[] upgradeHero;
    [Tooltip("rift_open: 적 출발점 균열이 열림. 갈라짐 → 벌어짐 → 소용돌이 → 균열 (한 장 0.15초, 마지막 장 유지)")]
    public Sprite[] riftOpen;
    [Tooltip("rift_loop: 적이 다 나올 때까지 균열이 일렁임 (반복)")]
    public Sprite[] riftLoop;
    [Tooltip("rift_close: 적이 다 나오면 균열이 닫힘. 좁아짐 → 가늘어짐 → 틈 → 봉합 뒤 사라짐")]
    public Sprite[] riftClose;
    [Tooltip("적 머리 위 체력바 바탕: 검은 테두리 + 어두운 빨강 (24×5, 가운데 기준)")]
    public Sprite hpBarBack;
    [Tooltip("체력바 빨간 칸 (22×3, 왼쪽 기준). 남은 체력만큼 가로로 줄인다")]
    public Sprite hpBarFill;
    [Tooltip("부식(과학자)이 걸린 동안의 체력바 바탕: 테두리만 산성 연두 (24×5, hp_bar_back과 같은 모양)")]
    public Sprite hpBarBackCorrode;
    [Tooltip("부식이 걸린 보스의 큰 체력바 바탕: 테두리만 산성 연두 (16×7, 9분할 2px, boss_hp_back과 같은 모양)")]
    public Sprite bossHpBackCorrode;
    [Tooltip("곡괭이 깨기(광부)가 걸린 동안의 체력바 바탕: 테두리만 주황 (24×5). 부식과 같이 걸리면 나중에 걸린(다시 맞은) 쪽 색")]
    public Sprite hpBarBackBreak;
    [Tooltip("곡괭이 깨기가 걸린 보스의 큰 체력바 바탕: 테두리만 주황 (16×7, 9분할 2px)")]
    public Sprite bossHpBackBreak;
    [Tooltip("boss_appear 경고 띠: 화면 위아래에 이어 붙여 깜빡임 (BossIntro)")]
    public Sprite bossBand;

    [Header("Boss")]
    [Tooltip("slime_king_split: 꿀렁 → 튀어 나감 → 철퍽 → 웅덩이 (96×96, 발밑 기준). 기믹 수치가 정해지면 쓴다")]
    public Sprite[] slimeKingSplit;
    [Tooltip("goblin_chief_rage_start: 체력 절반이 되는 순간 한 번. 불꽃 → 폭발 → 분노 → 사그라듦 (128 그림을 1.5배, 발밑 기준, 몸 뒤)")]
    public Sprite[] goblinChiefRageStart;
    [Tooltip("goblin_chief_dust: 분노 뒤 돌진하는 동안 발 뒤에서 반복 (64×64, 발밑 기준, 몸 뒤)")]
    public Sprite[] goblinChiefDust;
    [Tooltip("orc_chief_guard_start: 체력 절반이 되는 순간 한 번. 땅 갈라짐 → 기운 솟음 → 쇠 방패 → 쇳조각 (128 그림을 1.5배, 발밑에서 20px 아래 기준, 몸 뒤, 한 장 0.12초)")]
    public Sprite[] orcChiefGuardStart;
    [Tooltip("orc_chief_guard_aura: 철벽 시작 뒤 죽을 때까지 몸 뒤에서 일렁이는 쇠 방패 오라 (128 그림을 약 1.22배(156px) = 머리 위로 살짝 보임, 아래 끝은 발밑, 몸 뒤, 한 장 0.1초 반복)")]
    public Sprite[] orcChiefGuardAura;
    [Tooltip("lich_shield: 보호막이 켜진 동안(최대 5초) 리치를 감싸고 도는 보라 마력 고리 (128 그림을 1.5배, 발밑에서 31px 아래 기준, 몸 뒤, 한 장 0.1초 반복)")]
    public Sprite[] lichShield;
    [Tooltip("ancient_dragon_roar: 포효할 때마다 맵 가운데에서 한 번, 살짝 투명하게. 기 모음 → 입 벌림 → 포효 → 흩어짐 (256 그림을 4배, 가운데 기준, 맨 앞, 0.12·0.12·0.3·0.12초)")]
    public Sprite[] ancientDragonRoar;
    [Tooltip("ancient_dragon_seal: 특수공격이 봉인된 직업 머리 위에서 풀릴 때까지 반복하는 사슬 자물쇠 (32×32, 아래 가운데 기준, 한 장 0.15초)")]
    public Sprite[] ancientDragonSeal;

    [Header("Job Skill")]
    [Tooltip("farmer_harvest: 스테이지가 바뀔 때 농부 머리 위. 싹 → 떡잎 → 잎 → 꽃 (32×32, 아래 가운데 기준, 0.15·0.15·0.15·0.3초)")]
    public Sprite[] farmerHarvest;
    [Tooltip("느려진 적(곤충학자 곤충 채집)의 몸을 하늘색으로 바꾸는 재질. 분노한 보스에게는 쓰지 않는다")]
    public Material enemySlow;
    // 맞은 적의 몸을 잠깐 빨갛게 보이는 재질
    public Material enemyHit;
    [Tooltip("조합 재료가 모두 모인 유닛의 테두리를 한 색으로 칠하는 재질 (JobUnit.SetOutline)")]
    public Material unitOutline;
    [Tooltip("bodyguard_guard: 경호원 발밑에 10초마다 퍼지는 금색 고리 파동 (128×128, 가운데 = 발밑, 몸 뒤, 고리 지름이 3칸 되게 키움, 0.1초씩)")]
    public Sprite[] bodyguardGuard;
    [Tooltip("businessman_interest: 스테이지가 끝날 때 사업가 머리 위. 작은 막대 → 자람 → 초록 화살표 → 마나 결정 (32×32, 아래 가운데 기준, 0.15·0.15·0.15·0.3초)")]
    public Sprite[] businessmanInterest;
    [Tooltip("jeweler_appraise: 감정이 터질 때 보석상 머리 위. 반짝 → 루비 → 빛살 → 흩어짐 (32×32, 아래 가운데 기준, 0.12·0.12·0.12·0.3초)")]
    public Sprite[] jewelerAppraise;
    [Tooltip("chef_meal: 든든한 한 끼, 요리사가 놓이자마자 한 번, 그 뒤 10초마다 머리 위. 김 한 줄기 → 국그릇 → 김 세 줄기 → 흩어짐 (32×32, 아래 가운데 기준, 0.12·0.12·0.12·0.3초)")]
    public Sprite[] chefMeal;
    [Tooltip("seed_researcher_growth: 성장 촉진제, 종자 연구원이 놓이자마자 한 번, 그 뒤 10초마다 머리 위. 꼬투리 → 갈라짐 → 씨앗이 흩어짐 → 사라짐 (32×32, 아래 가운데 기준, 0.12·0.12·0.12·0.3초)")]
    public Sprite[] seedResearcherGrowth;
    [Tooltip("sniper_headshot: 헤드샷이 터질 때 맞은 적 체력바 바로 위. 작은 조준경 → 커짐 → 가장 큼 → 깨짐 (32×32, 아래 가운데 기준, 0.1·0.1·0.1·0.2초)")]
    public Sprite[] sniperHeadshot;
    [Tooltip("geologist_fault: 3번째 공격마다 맞은 적 앞뒤 길이 갈라짐. 금 → 벌어짐 → 바위 솟음 → 가라앉음. 가로 길 한 칸 조각 (128×128, 가운데 기준, 몸 뒤, 0.1·0.1·0.15·0.15초)")]
    public Sprite[] geologistFault;
    [Tooltip("geologist_fault_v: 단층의 세로 길 한 칸 조각")]
    public Sprite[] geologistFaultVertical;
    [Tooltip("beekeeper_swarm: 양봉가가 때린 적 앞뒤 길에 3초 머무는 벌떼 7마리 (반복). 가로 길 한 칸 조각 (128×128, 가운데 기준, 적 몸 위·체력바 아래, 한 장 0.1초)")]
    public Sprite[] beekeeperSwarm;
    [Tooltip("beekeeper_swarm_v: 벌떼의 세로 길 한 칸 조각 (가로를 90° 돌림)")]
    public Sprite[] beekeeperSwarmVertical;
    [Tooltip("demolition_expert_dynamite: 5번째 공격마다 맞은 적 앞뒤 길에서 폭발. 불씨 → 커짐 → 대폭발 → 흩어짐. 가로 길 한 칸 조각 (128×128, 가운데 기준, 몸 뒤, 0.1·0.1·0.15·0.15초)")]
    public Sprite[] demolitionExpertDynamite;
    [Tooltip("demolition_expert_dynamite_v: 다이너마이트의 세로 길 한 칸 조각 (가로를 90° 돌림)")]
    public Sprite[] demolitionExpertDynamiteVertical;
    [Tooltip("killer_target: 타겟 지정, 보스가 킬러 사거리 안에 있는 동안 보스 머리 위. 빨간 X 표식 → 빛살 켜짐 → 가장 밝음 → 빛살 꺼짐 (32×32, 아래 가운데 기준, 한 장 0.12초 반복)")]
    public Sprite[] killerTarget;
    [Tooltip("magician_link: 링 연결 마술, 속박된 적 몸을 감싸는 은색 링의 몸 앞쪽. 링 하나 → 셋 → 걸림(속박 동안 유지) → 풀림 (128×128, 가운데 기준, 0.1·0.1·유지·0.15초)")]
    public Sprite[] magicianLink;
    [Tooltip("magician_link_back: 링의 몸 뒤쪽. 앞쪽과 같은 자리·시간, 적 몸 뒤")]
    public Sprite[] magicianLinkBack;
    [Tooltip("gambler_allin_coin: 올인(도박 버튼) 1배, 도박사 몸 가운데. 모로 선 동전 → 반쯤 돈 동전 → 앞면과 빛살 → 금 조각 (32×32, 아래 가운데 기준, 0.12·0.12·0.12·0.3초)")]
    public Sprite[] gamblerAllinCoin;
    [Tooltip("gambler_allin_cash: 올인 2배. 지폐 → 돈다발 → 지폐가 튀어 오름 → 지폐 조각 (자리·시간은 1배와 같음)")]
    public Sprite[] gamblerAllinCash;
    [Tooltip("gambler_allin_bag: 올인 3배. 작은 주머니 → 불룩한 주머니 → 금화가 솟구침 → 금화가 흩어짐 (자리·시간은 1배와 같음)")]
    public Sprite[] gamblerAllinBag;

    [Header("Augment")]
    // AugmentManager가 쓴다. 묵직한 한 방만 JobAttack (Planning/09_증강_모드_명세서.md)
    [Tooltip("augment_dice: 운명의 주사위 눈 1~6 (64×64, 가운데 기준)")]
    public Sprite[] augmentDice;
    [Tooltip("augment_dice_roll: 주사위가 구르는 두 장 (한 장 0.1초씩 번갈아 0.8초, 그 뒤 나온 눈)")]
    public Sprite[] augmentDiceRoll;
    [Tooltip("ui_augment_roulette: 스킬 룰렛 창 (128×128). 가운데 빈 곳에 스킬 아이콘")]
    public Sprite augmentRoulette;
    [Tooltip("augment_snow: 폭설주의보. 맵 전체에 이어 깔고(Tiled) 불투명도 60%로 반복 (128×128, 한 장 0.1초)")]
    public Sprite[] augmentSnow;
    [Tooltip("augment_heavy_shot: 묵직한 한 방. 원래 투사체(근접은 궤적) 바로 뒤에 겹쳐 같이 날아감. 기준점 = 투사체 가운데, 오른쪽이 앞 (128×128, 한 장 0.1초 반복, 날아가는 시간 0.35초)")]
    public Sprite[] augmentHeavyShot;
    [Tooltip("augment_spot: 명당 자리 칸 바닥 (128×128, 가운데 = 칸 가운데, 직업 몸 뒤)")]
    public Sprite augmentSpot;

    [Header("Font")]
    [Tooltip("필드 위에 떠오르는 글씨 (풍작 +10% 등)")]
    public TMPro.TMP_FontAsset fieldFont;

    private static EffectLibrary instance;

    public static EffectLibrary Instance => instance != null ? instance : instance = Resources.Load<EffectLibrary>("EffectLibrary");

    // 등급 강화 이펙트. 히든은 강화가 없어 null.
    public Sprite[] UpgradeAura(JobGrade grade) => grade switch
    {
        JobGrade.Normal => upgradeNormal,
        JobGrade.Advanced => upgradeAdvanced,
        JobGrade.Rare => upgradeRare,
        JobGrade.Hero => upgradeHero,
        _ => null
    };

    // 한 번 재생하고 사라지는 이펙트. 프레임이 없으면 아무것도 하지 않고 null. framesPerSecond가 0이면 기본 속도.
    // 이펙트 오브젝트는 PooledEffect로 돌려 쓴다: 직접 지울 때는 Destroy 대신 Release.
    public static GameObject Play(Sprite[] frames, Vector3 position, int sortingOrder = 50, float framesPerSecond = 0f)
    {
        if (frames == null || frames.Length == 0)
            return null;

        PooledEffect fx = PooledEffect.Get(position, sortingOrder);
        if (framesPerSecond > 0f)
            fx.Animator.FramesPerSecond = framesPerSecond;
        fx.Animator.PlayOnce(frames, null);
        fx.ReleaseAfter(frames.Length / fx.Animator.FramesPerSecond);
        return fx.gameObject;
    }

    // 장마다 시간이 다른 한 번 재생 이펙트. frameTimes 개수가 프레임 수와 다르면 기본 속도.
    public static GameObject Play(Sprite[] frames, Vector3 position, int sortingOrder, float[] frameTimes)
    {
        if (frameTimes == null || frames == null || frameTimes.Length != frames.Length)
            return Play(frames, position, sortingOrder);

        PooledEffect fx = PooledEffect.Get(position, sortingOrder);
        fx.Animator.PlayOnce(frames, null, frameTimes);
        float total = 0f;
        foreach (float t in frameTimes)
            total += t;
        fx.ReleaseAfter(total);
        return fx.gameObject;
    }

    // 계속 반복되는 이펙트. 지울 때는 돌려받은 오브젝트를 Release한다.
    public static GameObject Loop(Sprite[] frames, Vector3 position, int sortingOrder)
    {
        PooledEffect fx = PooledEffect.Get(position, sortingOrder);
        fx.Animator.PlayLoop(frames);
        return fx.gameObject;
    }

    // Play·Loop로 받은 이펙트를 다 쓰기 전에 거둔다.
    public static void Release(GameObject effect)
    {
        if (effect == null)
            return;

        if (effect.TryGetComponent(out PooledEffect fx))
            fx.Release();
        else
            Destroy(effect);
    }

    // parent 바로 아래에 붙여 둔 이펙트를 모두 거둔다 (적을 풀에 돌려놓기 전에).
    public static void ReleaseChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            if (parent.GetChild(i).TryGetComponent(out PooledEffect fx))
                fx.Release();
        }
    }
}
