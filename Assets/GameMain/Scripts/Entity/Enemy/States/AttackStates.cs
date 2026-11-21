using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AttackStates : State<EnemyController>
{
    EnemyController enemy;
    private BossAttackSelector m_bossSelector;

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

        enemy.NavAgent.SetDestination(enemy.Target.transform.position);

        // 起手容差原来硬编码 0.3，现由 Enemy 表 attack_distance_tolerance 控制
        if (Vector3.Distance(enemy.Target.transform.position, enemy.transform.position)
            <= (enemy.Config?.AttackDistance ?? 0f) + (enemy.Config?.AttackDistanceTolerance ?? 0f))
        {
            if (m_bossSelector != null)
            {
                // Boss 只从当前阶段、当前距离的候选里抽一招。无候选绝不传 null 随机兜底。
                if (!m_bossSelector.TrySelectAttack(enemy.Target, out AttackData selectedMove))
                {
                    // 外部距离闸门（3.2m）可能比某些招的上限（2.4/2.8m）宽，
                    // 强制下一次战斗移动先接近，避免站在中间距离反复抽不到招。
                    enemy.GetComponent<CombatMovementStates>()?.ForceChaseOnce();
                    enemy.ChangeState(E_EnemyState.CombatMovement);
                    return;
                }

                attackCoroutine = StartCoroutine(Attack(1, selectedMove));
            }
            else
            {
                // 普通敌人完整保留原随机连段路径。
                attackCoroutine = StartCoroutine(Attack(Random.Range(0, enemy.Fighter.Attacks.Count + 1)));
            }
        }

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
            enemy.ChangeState(E_EnemyState.RetreatAfterAttack);
        }

    }

    public override void Exit()
    {
        // 停止正在运行的攻击协程，防止协程脱离状态生命周期
        if (attackCoroutine != null)
        {
            enemy.StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
        // 重置标志位，确保下次进入时不会被阻塞
        isAttacking = false;
        // 确保RootMotion被关闭
        if (enemy.Animator != null)
            enemy.Animator.applyRootMotion = false;
        // 切到 Dead 时 NavAgent 仍可用；若已被外部禁用则跳过，避免 Exit 抛异常卡死状态机
        if (enemy.NavAgent != null && enemy.NavAgent.enabled)
        {
            enemy.NavAgent.updatePosition = true;
            enemy.NavAgent.ResetPath();
        }
    }
}
