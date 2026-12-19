using System.Collections;
using UnityEngine;

public class AttackStates : State<EnemyController>
{
    EnemyController enemy;
    private BossAttackSelector m_bossSelector;

    private AttackData m_pendingMove;
    private BossAttack m_pendingRow;

    bool isAttacking;
    Coroutine attackCoroutine; // 保存协程引用，用于退出时停止

    public override void Enter(EnemyController owner)
    {
        enemy = owner;
        m_bossSelector = enemy.GetComponent<BossAttackSelector>();
        enemy.NavAgent.stoppingDistance = enemy?.Config?.AttackDistance ?? 0f;
    }

    public override void Execute()
    {
        if (isAttacking) return;

        // 防御性检查：Target 为空时退回 CombatMovement。
        // ⚠️ 不再因为「目标血量 ≤ 0」就退回：玩家倒地后敌人要继续补刀（继续攻击），
        //    什么时候放弃目标交给 CombatMovementStates 的 keepAttackingDeadTargetSeconds 决定。
        if (enemy.Target == null)
        {
            enemy.ChangeState(E_EnemyState.CombatMovement);
            return;
        }

        if (m_bossSelector != null)
        {
            ApproachForBossAttack();
            return;
        }

        enemy.NavAgent.SetDestination(enemy.Target.transform.position);

        // 起手容差原来硬编码 0.3，现由 Enemy 表 attack_distance_tolerance 控制
        if (Vector3.Distance(enemy.Target.transform.position, enemy.transform.position)
            <= (enemy.Config?.AttackDistance ?? 0f) + (enemy.Config?.AttackDistanceTolerance ?? 0f))
        {
            attackCoroutine = StartCoroutine(Attack(Random.Range(0, enemy.Fighter.Attacks.Count + 1)));
        }
    }

    // 外圈按阶段和距离抽一次，走到武器触及范围再锁定朝向。离开范围或阶段改变才重抽。
    private void ApproachForBossAttack()
    {
        var agent = enemy.NavAgent;
        var target = enemy.Target;
        if (target.Health <= 0 || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            enemy.ChangeState(E_EnemyState.CombatMovement);
            return;
        }

        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;
        float outerRange = enemy.Config.AttackDistance + enemy.Config.AttackDistanceTolerance;
        if (!m_bossSelector.CanKeepMove(m_pendingRow, distance))
        {
            m_pendingRow = null;
            m_pendingMove = null;
            if (distance <= outerRange + BossAttackSelector.DistanceEpsilon)
                m_bossSelector.TrySelectAttack(target, out m_pendingMove, out m_pendingRow);
        }

        if (m_pendingRow == null || distance > m_pendingRow.StrikeDistance)
        {
            // 一阶段在 2.8~3.2 米无候选，保留本轮机会，继续靠近而不消耗一次出招间隔。
            // 已到站位仍无候选则交还调度，避免错误配置导致贴身死循环。
            if (m_pendingRow == null && distance <= enemy.Config.DistanceToSand)
            {
                enemy.GetComponent<CombatMovementStates>()?.ForceChaseOnce();
                enemy.ChangeState(E_EnemyState.CombatMovement);
                return;
            }

            agent.stoppingDistance = 0f;
            agent.SetDestination(target.transform.position);
            return;
        }

        agent.ResetPath();
        if (offset.sqrMagnitude > 0.0001f)
        {
            Quaternion facing = Quaternion.LookRotation(offset);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing,
                enemy.Config.RetreatTurnSpeed * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, facing) > 1f) return;
        }

        if (enemy.Fighter.inAction) return;
        attackCoroutine = StartCoroutine(Attack(1, m_pendingMove));
    }

    IEnumerator Attack(int comboCount = 1, AttackData move = null)
    {
        isAttacking = true;
        enemy.NavAgent.updatePosition = false;
        enemy.Animator.applyRootMotion = true;

        // 防御：如果此时inAction为true（可能残留），先等待它变为false再发起攻击
        if (enemy.Fighter.inAction)
        {
            yield return new WaitUntil(() => !enemy.Fighter.inAction);
            // 等待期间状态可能已被切换，再次确认仍在Attack状态
            if (!enemy.IsInState(E_EnemyState.Attack))
            {
                enemy.Animator.applyRootMotion = false;
                enemy.NavAgent.updatePosition = true;
                isAttacking = false;
                yield break;
            }
        }

        enemy.Fighter.ToTryAttack(enemy.Target, move);
        if (m_pendingRow != null && enemy.Fighter.AttackState == E_AttackState.Windup)
            EnemyManager.i?.SetBossRecovery(m_pendingRow);

        for(int i = 1; i < comboCount; i++)
        {
            yield return new WaitUntil(() => enemy.Fighter.AttackState == E_AttackState.Cooldown);
            // 每次连击前检查状态是否仍然有效
            if (!enemy.IsInState(E_EnemyState.Attack))
            {
                enemy.Animator.applyRootMotion = false;
                enemy.NavAgent.updatePosition = true;
                isAttacking = false;
                yield break;
            }
            enemy.Fighter.ToTryAttack(enemy.Target);
        }

        yield return new WaitUntil(() => enemy.Fighter.AttackState == E_AttackState.idle);

        enemy.Animator.applyRootMotion = false;
        isAttacking = false;
        attackCoroutine = null;

        if (enemy.IsInState(E_EnemyState.Attack))
        {
            enemy.ChangeState(enemy.Target != null ? E_EnemyState.RetreatAfterAttack : E_EnemyState.CombatMovement);
        }

    }

    public override void Exit()
    {
        // 停止正在运行的攻击协程，防止协程脱离状态生命周期
        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
        m_pendingMove = null;
        m_pendingRow = null;
        // 重置标志位，确保下次进入时不会被阻塞
        isAttacking = false;
        // 确保RootMotion被关闭
        if (enemy.Animator != null)
            enemy.Animator.applyRootMotion = false;
        // 切到 Dead 时 NavAgent 仍可用；若已被外部禁用则跳过，避免 Exit 抛异常卡死状态机
        if (enemy.NavAgent != null && enemy.NavAgent.isActiveAndEnabled && enemy.NavAgent.isOnNavMesh)
        {
            enemy.NavAgent.updatePosition = true;
            enemy.NavAgent.ResetPath();
        }
    }
}
