using UnityEngine;

/// <summary>按血量锁定阶段。跨线时只登记请求，受击、处决和攻击都结束后再由敌人状态机播放咆哮。</summary>
[DisallowMultipleComponent]
public class BossPhaseController : State<EnemyController>
{
    [Tooltip("Boss 配置/事件标识，对应 BossPhase 表的 boss_id")]
    [SerializeField] private string bossId = "boss_01";
    [SerializeField] private string m_displayName = "失冠骑士";

    private const int CombatLayer = 1;
    private const string RoarProtection = "boss_roar";
    private static readonly int RoarHash = Animator.StringToHash("Roar");

    private Health m_health;
    private EnemyController m_enemy;
    private bool m_pending;
    private int m_entryFrame;
    private float m_deadline;

    public string BossId => bossId;
    public string DisplayName => m_displayName;
    public int CurrentPhase { get; private set; } = -1;
    public bool IsRoaring { get; private set; }
    public bool IsTransitioning => m_pending || IsRoaring;

    private void Awake()
    {
        m_health = GetComponent<Health>();
        m_enemy = GetComponent<EnemyController>();
        ResetToInitialPhase();
    }

    public void ResetToInitialPhase()
    {
        CancelTransition();
        var phases = DataRepository.GetBossPhases(bossId);
        CurrentPhase = phases != null && phases.Count > 0 ? phases[0].PhaseIndex : -1;
        if (CurrentPhase < 0)
            Debug.LogError($"[BossPhase] {name} 找不到 boss_id={bossId} 的阶段配置", this);
    }

    private void OnEnable()
    {
        GameEvents.OnUnitDamaged += HandleUnitDamaged;
        GameEvents.OnEnemyKilled += HandleEnemyKilled;
    }

    private void OnDisable()
    {
        GameEvents.OnUnitDamaged -= HandleUnitDamaged;
        GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        CancelTransition();
    }

    private void HandleEnemyKilled(string unitId)
    {
        if (m_health != null && unitId == m_health.UnitId) CancelTransition();
    }

    private void HandleUnitDamaged(string victimUnitId, DamageInfo info)
    {
        // 致死这一击也会先发受伤事件。不能在击杀事件之前申请演出或保护。
        if (m_health == null || victimUnitId != m_health.UnitId || m_health.IsDead
            || m_health.MaxHealth <= 0f || CurrentPhase < 0) return;

        var phases = DataRepository.GetBossPhases(bossId);
        if (phases == null) return;

        float ratio = m_health.CurrentHealth / m_health.MaxHealth;
        for (int i = phases.Count - 1; i >= 0; i--)
        {
            // 同一次挑战只向前走，回血再跨线不会重播。
            if (phases[i].PhaseIndex <= CurrentPhase || ratio > phases[i].HealthThreshold) continue;
            CurrentPhase = phases[i].PhaseIndex;
            m_pending = true;
            GameEvents.RaiseBossPhaseChanged(bossId, CurrentPhase);
            return;
        }
    }

    /// <summary>在 EnemyController 的死亡和处决锁检查之后、普通状态执行之前调用。</summary>
    public void TryBeginRoar()
    {
        if (!m_pending || m_health.IsDead || m_enemy.IsStaggered || Time.deltaTime <= 0f) return;
        var fighter = m_enemy.Fighter;
        if (fighter.inCounter || fighter.inAction || fighter.IsAttackingHit
            || fighter.AttackState != E_AttackState.idle) return;

        if (m_enemy.Target == null || m_enemy.Target.Health <= 0f)
        {
            m_pending = false;
            return;
        }

        var animator = m_enemy.Animator;
        if (animator == null || !animator.isActiveAndEnabled || animator.layerCount <= CombatLayer
            || !animator.HasState(CombatLayer, RoarHash))
        {
            m_pending = false;
            Debug.LogError($"[BossPhase] {name} 缺少可用的 Roar，跳过演出以免阻塞战斗", this);
            return;
        }
        m_enemy.ChangeState(E_EnemyState.BossRoar);
    }

    public override void Enter(EnemyController owner)
    {
        m_pending = false;
        IsRoaring = true;
        m_entryFrame = Time.frameCount;
        var agent = owner.NavAgent;
        if (agent.isActiveAndEnabled && agent.isOnNavMesh) agent.ResetPath();
        owner.Animator.SetFloat("forwardSpeed", 0f);
        owner.Animator.SetFloat("strafeSpeed", 0f);
        m_health.SetInvulnerable(RoarProtection, true);
        owner.Animator.CrossFadeInFixedTime(RoarHash, 0.12f, CombatLayer, 0f);
        // 只作控制器异常时的保险。正常结束跟随 Roar → Empty 的实际过渡，暂停也停表。
        m_deadline = Time.time + owner.Config.PerformanceLockTimeout;
    }

    public override void Execute()
    {
        // Animator 在 Update 之后才处理本帧的 CrossFade。
        if (Time.frameCount == m_entryFrame || m_health.IsDead || m_enemy.IsInDeadState) return;
        var animator = m_enemy.Animator;
        bool hasTarget = m_enemy.Target != null && m_enemy.Target.Health > 0f;
        if (IsRoaring && hasTarget && animator != null && animator.isActiveAndEnabled && Time.time < m_deadline)
        {
            if (animator.GetCurrentAnimatorStateInfo(CombatLayer).shortNameHash == RoarHash
                || animator.GetNextAnimatorStateInfo(CombatLayer).shortNameHash == RoarHash) return;
        }

        if (!hasTarget) m_enemy.Target = null;
        m_enemy.ChangeState(hasTarget ? E_EnemyState.CombatMovement : E_EnemyState.Idle);
    }

    public override void Exit()
    {
        CancelTransition();
    }

    public void CancelTransition()
    {
        m_pending = false;
        if (!IsRoaring) return;
        IsRoaring = false;
        if (m_health != null) m_health.SetInvulnerable(RoarProtection, false);
        if (m_enemy == null || m_enemy.IsInDeadState || m_health == null || m_health.IsDead) return;

        var animator = m_enemy.Animator;
        if (animator != null && animator.isActiveAndEnabled
            && (animator.GetCurrentAnimatorStateInfo(CombatLayer).shortNameHash == RoarHash
                || animator.GetNextAnimatorStateInfo(CombatLayer).shortNameHash == RoarHash))
            animator.Play("Empty", CombatLayer, 0f);
    }
}
