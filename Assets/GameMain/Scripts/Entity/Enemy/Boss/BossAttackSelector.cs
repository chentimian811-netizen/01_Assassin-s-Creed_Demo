using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Boss 按阶段与水平距离选招。只负责给出明确招式，不负责驱动攻击协程或另建出手调度。
/// 没有候选时返回 false，由 AttackStates 回到接近流程；绝不传 null 随机兜底。
/// </summary>
[DisallowMultipleComponent]
public class BossAttackSelector : MonoBehaviour
{
    private MeleeFighter m_fighter;
    private BossPhaseController m_phaseController;

    /// <summary>复用候选列表，避免每次出手都分配新的 List</summary>
    private readonly List<WeightedMove> m_candidates = new List<WeightedMove>();

    private struct WeightedMove
    {
        public AttackData Move;
        public BossAttack Row;
    }

    // 角色坐标相减在边界处会多出几个浮点尾数。
    public const float DistanceEpsilon = 0.00001f;

    private static bool InRange(BossAttack row, float distance)
    {
        return distance >= row.MinDistance - DistanceEpsilon && distance <= row.MaxDistance + DistanceEpsilon;
    }

    public bool CanKeepMove(BossAttack row, float distance)
    {
        return row != null && row.PhaseIndex == m_phaseController.CurrentPhase && InRange(row, distance);
    }

    private void Awake()
    {
        m_fighter = GetComponent<MeleeFighter>();
        m_phaseController = GetComponent<BossPhaseController>();
    }

    /// <summary>
    /// 按当前阶段和双方水平距离做一次权重抽取。
    /// 返回 false 表示本次不应出手；配置缺失会打印具体 Boss、阶段与 attack_id。
    /// </summary>
    public bool TrySelectAttack(MeleeFighter target, out AttackData move)
    {
        return TrySelectAttack(target, out move, out _);
    }

    public bool TrySelectAttack(MeleeFighter target, out AttackData move, out BossAttack selectedRow)
    {
        move = null;
        selectedRow = null;
        if (target == null) return false;

        if (m_fighter == null)
        {
            Debug.LogError($"[BossAttackSelector] {name} 缺少 MeleeFighter，无法选招", this);
            return false;
        }

        if (m_phaseController == null)
        {
            Debug.LogError($"[BossAttackSelector] {name} 缺少 BossPhaseController，无法确定当前阶段", this);
            return false;
        }

        if (m_phaseController.IsTransitioning) return false;

        int phase = m_phaseController.CurrentPhase;
        string bossId = m_phaseController.BossId;
        if (phase < 0)
        {
            Debug.LogError($"[BossAttackSelector] {name} 的 Boss 阶段尚未初始化（boss_id={bossId}）", this);
            return false;
        }

        var rows = DataRepository.GetBossAttacks(bossId, phase);
        if (rows == null || rows.Count == 0)
        {
            Debug.LogError($"[BossAttackSelector] BossAttack 表没有 boss_id={bossId}, phase={phase} 的招式行", this);
            return false;
        }

        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        m_candidates.Clear();
        foreach (var row in rows)
        {
            if (row == null || !InRange(row, distance)) continue;

            if (row.Weight <= 0)
            {
                Debug.LogError($"[BossAttackSelector] boss_id={bossId}, phase={phase}, attack_id={row.AttackId} 的权重必须大于 0", this);
                continue;
            }

            AttackData candidate = FindMove(row.AttackId);
            if (candidate == null)
            {
                Debug.LogError($"[BossAttackSelector] {name} 的 MeleeFighter.attacks 缺少 attack_id={row.AttackId} 对应的 AttackData", this);
                continue;
            }

            m_candidates.Add(new WeightedMove { Move = candidate, Row = row });
        }

        // 当前距离没有候选属于正常空间状态，不报错；调用方会继续接近。
        if (m_candidates.Count == 0) return false;

        int totalWeight = 0;
        foreach (var candidate in m_candidates) totalWeight += candidate.Row.Weight;

        int roll = Random.Range(0, totalWeight);
        int accumulated = 0;
        foreach (var candidate in m_candidates)
        {
            accumulated += candidate.Row.Weight;
            if (roll < accumulated)
            {
                selectedRow = candidate.Row;
                move = candidate.Move;
                return true;
            }
        }

        // 整数权重下只会因未来改动破坏不变量才走到这里；给出确定结果，不退回全表随机。
        selectedRow = m_candidates[m_candidates.Count - 1].Row;
        move = m_candidates[m_candidates.Count - 1].Move;
        return move != null;
    }

    /// <summary>按稳定 attackId 找资产，不依赖列表下标或资产文件名</summary>
    private AttackData FindMove(string attackId)
    {
        var attacks = m_fighter.Attacks;
        if (attacks == null || string.IsNullOrEmpty(attackId)) return null;

        foreach (var attack in attacks)
        {
            if (attack != null && attack.AttackId == attackId) return attack;
        }
        return null;
    }
}
