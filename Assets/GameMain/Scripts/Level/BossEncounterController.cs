using UnityEngine;
using UnityEngine.AI;

/// <summary>单个房间持有本次挑战和结算。雾墙和骑士可以独立隐藏，不会中断裁决。</summary>
[DefaultExecutionOrder(100)]
public sealed class BossEncounterController : MonoBehaviour
{
    public enum Stage { Waiting, Entering, Fighting, Transition, Failed, Defeated, Cleared }

    [SerializeField] private FogWall m_gate;
    [SerializeField] private Transform m_retryPoint;
    [SerializeField] private Transform m_entryPoint;
    [SerializeField] private Transform m_spawn;
    [SerializeField] private BoxCollider m_barrier;
    [SerializeField] private EnemyController m_boss;
    [SerializeField] private PlayerController m_player;
    [SerializeField, Min(1)] private int m_reward = 1000;

    private const string Standby = "outside_boss_room";
    private Health m_playerHealth;
    private bool m_running;
    private int m_killFrame = -1;
    private int m_deathFrame = -1;
    private bool m_victoryPending;
    private float m_deadline;
    private string SaveKey => LevelPersistence.BossKey(gameObject.scene.name, m_boss.BossPhase.BossId);

    public Stage State { get; private set; }
    public bool InCombat => State == Stage.Fighting || State == Stage.Transition;
    public bool Cleared => State == Stage.Cleared || State == Stage.Defeated;
    public bool CanEnter => m_running && State == Stage.Waiting && !m_playerHealth.IsDead
        && !UIPauseService.IsPausedByUI && m_player.acceptInput && !m_player.MeleeFighter.inAction
        && !m_player.MeleeFighter.inCounter && (m_player.playerDodge == null || !m_player.playerDodge.IsDodging)
        && BehindGate(m_player.transform.position) && InReach();

    private bool BehindGate(Vector3 point) =>
        Vector3.Dot(point - m_gate.transform.position, m_gate.transform.forward) < 0f;

    private bool InReach()
    {
        var sensor = m_gate.GetComponent<InteractableSensor>();
        return sensor != null && sensor.Contains(m_player.transform.position);
    }

    private void Awake()
    {
        if (!m_gate || !m_retryPoint || !m_entryPoint || !m_barrier || !m_spawn || !m_boss || !m_player)
        {
            Debug.LogError($"[BossRoom] {name} 缺少雾门、封锁体、落点或角色引用", this);
            enabled = false;
            return;
        }
        m_dropPath = new NavMeshPath();
        m_playerHealth = m_player.GetComponent<Health>();
        m_gate.Room = this;
        m_boss.Encounter = this;
    }

    private void Start()
    {
        // 常驻 TestScene 先进入菜单，此时也要禁止骑士感知。
        if (!m_running) RestoreRoom();
    }

    public void BeginRun()
    {
        if (m_running || !isActiveAndEnabled) return;
        m_running = true;
        GameEvents.OnFogWallEntered += HandleGate;
        GameEvents.OnPlayerDeath += HandleDeath;
        GameEvents.OnPlayerRevive += HandleRevive;
        GameEvents.OnEnemyKilled += HandleKill;
        RestoreRoom();
    }

    private void OnDisable() => EndRun();

    public void EndRun()
    {
        if (!m_running) return;
        m_running = false;
        GameEvents.OnFogWallEntered -= HandleGate;
        GameEvents.OnPlayerDeath -= HandleDeath;
        GameEvents.OnPlayerRevive -= HandleRevive;
        GameEvents.OnEnemyKilled -= HandleKill;
        m_victoryPending = false;
        m_killFrame = -1;
        if (m_boss == null || m_player == null || m_gate == null) return;
        if (!Cleared) SetWaiting();
    }

    private void RestoreRoom()
    {
        m_killFrame = -1;
        m_victoryPending = false;
        if (LevelPersistence.BossReward(SaveKey) > 0)
        {
            State = Stage.Cleared;
            m_gate.gameObject.SetActive(false);
            m_barrier.enabled = false;
            m_boss.gameObject.SetActive(false);
            return;
        }

        State = Stage.Waiting;
        m_boss.ResetToSpawn();
    }

    // 篝火休息和死亡重生共用敌人复位出口。复活事件只做交互收尾。
    public void SetWaiting()
    {
        m_killFrame = -1;
        State = Stage.Waiting;
        m_deathFrame = -1;
        m_gate.gameObject.SetActive(true);
        m_barrier.enabled = true;
        StopFight();
        if (!m_boss.Health.IsDead && m_boss.NavAgent.isOnNavMesh)
        {
            m_boss.NavAgent.Warp(m_spawn.position);
            m_boss.transform.rotation = m_spawn.rotation;
        }
    }

    private void StopFight()
    {
        if (m_player.LockedEnemy == m_boss) m_player.ForceUnlock();
        if (m_player.TargetEnemy == m_boss) m_player.TargetEnemy = null;
        if (EnemyManager.i != null) EnemyManager.i.RemoveEnemyInRange(m_boss);
        m_boss.VisionSensor.gameObject.SetActive(false);
        if (m_boss.Health.IsDead) return;
        m_boss.ResetAggro();
        m_boss.Fighter.ForceStopCombat();
        // 双亡裁决不能靠先到的玩家死亡事件吞掉同帧已在途的致死伤害。
        if (State != Stage.Failed) m_boss.Health.SetInvulnerable(Standby, true);
        var agent = m_boss.NavAgent;
        if (agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
    }

    private void HandleGate(string id)
    {
        if (id != m_gate.FogWallId || !CanEnter) return;
        State = Stage.Entering;
        if (BehindGate(m_entryPoint.position) || !TryStand(m_entryPoint.position, out Vector3 landing))
        {
            Debug.LogWarning($"[BossRoom] 门内落点不可用 {m_entryPoint.position}", this);
            if (TryStand(m_retryPoint.position, out Vector3 retry))
                m_player.PlaceAtGate(retry, m_retryPoint.rotation);
            State = Stage.Waiting;
            return;
        }

        m_player.PlaceAtGate(landing, m_entryPoint.rotation);
        Physics.SyncTransforms();
        m_barrier.enabled = true;
        State = Stage.Fighting;
        m_boss.Health.SetInvulnerable(Standby, false);
        m_boss.NavAgent.isStopped = false;
        m_boss.VisionSensor.gameObject.SetActive(true);
        m_boss.Target = m_player.MeleeFighter;
        EnemyManager.i.AddEnemyInRange(m_boss);
        m_boss.ChangeState(E_EnemyState.CombatMovement);
    }

    private bool TryStand(Vector3 point, out Vector3 floor)
    {
        floor = point;
        if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 0.45f, NavMesh.AllAreas)) return false;
        if (!Physics.Raycast(hit.position + Vector3.up * 0.45f, Vector3.down, out RaycastHit ground,
                0.95f, ~LayerMask.GetMask("Player", "Enemy"), QueryTriggerInteraction.Ignore)) return false;
        floor = ground.point + Vector3.up * 0.06f;
        var cc = m_player.CharacterController;
        float r = cc.radius;
        foreach (var obstacle in Physics.OverlapCapsule(floor + Vector3.up * r,
                     floor + Vector3.up * (cc.height - r), r, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!obstacle.transform.IsChildOf(m_player.transform)) return false;
        }
        return true;
    }

    public Vector3 SafeDrop(Vector3 requested)
    {
        if (!InCombat && State != Stage.Failed) return requested;
        if (Vector3.Dot(requested - m_gate.transform.position, m_gate.transform.forward) > 1f
            && TryStand(requested, out Vector3 floor)
            && NavMesh.CalculatePath(m_entryPoint.position, floor, NavMesh.AllAreas, m_dropPath)
            && m_dropPath.status == NavMeshPathStatus.PathComplete)
            return floor + Vector3.up * 0.05f;
        return m_entryPoint.position + Vector3.up * 0.05f;
    }

    private NavMeshPath m_dropPath;

    private void HandleRevive()
    {
        if (State == Stage.Waiting) m_barrier.enabled = true;
    }

    private void HandleDeath()
    {
        m_victoryPending = false;
        if (!InCombat && State != Stage.Entering) return;
        State = Stage.Failed;
        m_deathFrame = Time.frameCount;
        m_killFrame = -1;
        StopFight();
    }

    private void HandleKill(string unitId)
    {
        if (InCombat && m_killFrame < 0 && m_boss.Health.UnitId == unitId && m_boss.Health.IsDead)
            m_killFrame = Time.frameCount;
    }

    private void Update()
    {
        if (!m_running) return;
        if (State == Stage.Failed && m_deathFrame >= 0 && Time.frameCount > m_deathFrame)
        {
            m_deathFrame = -1;
            if (!m_boss.Health.IsDead) m_boss.Health.SetInvulnerable(Standby, true);
        }
        if (InCombat)
        {
            if (m_playerHealth.IsDead) { HandleDeath(); return; }
            // 至少等到下一帧：同一帧若玩家也死亡，无论顺序如何都判失败。
            if (m_killFrame >= 0 && Time.frameCount > m_killFrame)
            {
                CommitVictory();
                return;
            }
            State = m_boss.BossPhase.IsTransitioning ? Stage.Transition : Stage.Fighting;
        }

        if (!m_victoryPending || UIPauseService.IsPausedByUI || m_playerHealth.IsDead) return;
        if (m_boss.gameObject.activeInHierarchy && Time.time < m_deadline)
        {
            var animator = m_boss.Animator;
            var state = animator.GetCurrentAnimatorStateInfo(1);
            if (animator.IsInTransition(1) || state.normalizedTime < 1f) return;
        }
        m_victoryPending = false;
        UIRouter.Open(UIPaths.VictoryForm, "Popup", LevelPersistence.BossReward(SaveKey));
    }

    private void CommitVictory()
    {
        State = Stage.Defeated;
        m_killFrame = -1;
        StopFight();
        bool awarded = LevelPersistence.TryAwardBoss(SaveKey, m_reward);
        m_barrier.enabled = false;
        State = Stage.Cleared;
        m_victoryPending = awarded;
        m_deadline = Time.time + m_boss.Config.DestroyDelay;
        m_gate.Clear();
        if (awarded) GameEvents.RaiseBossKilled(m_boss.BossPhase.BossId);
    }
}
