using UnityEngine;

public class VisionSensor : MonoBehaviour
{
    [SerializeField] private EnemyController enemy;
    [SerializeField] private bool checkOcclusion;
    private int m_walls;

    private void Awake()
    {
        enemy.VisionSensor = this;
        m_walls = LayerMask.GetMask("Obstacles");
    }

    private void OnTriggerEnter(Collider other) => Track(other);

    private void OnTriggerStay(Collider other)
    {
        // 走出拐角时可能始终没离开感知球，需同时更新进出视线的情况。
        if (checkOcclusion) Track(other);
    }

    private void Track(Collider other)
    {
        if (!other.TryGetComponent<MeleeFighter>(out var fighter)) return;
        if (checkOcclusion)
        {
            if (!other.GetComponent<PlayerController>() || fighter.HealthComponent == null || fighter.HealthComponent.IsDead) return;
            Vector3 eye = enemy.transform.position + Vector3.up * 1.4f;
            Vector3 chest = fighter.transform.position + Vector3.up;
            if (Physics.Linecast(eye, chest, m_walls, QueryTriggerInteraction.Ignore))
            {
                Forget(fighter);
                if (enemy.Target == fighter && enemy.IsInState(E_EnemyState.CombatMovement))
                    enemy.ResetAggro();
                return;
            }
        }

        if (enemy.TargetsInRange.Contains(fighter)) return;
        enemy.TargetsInRange.Add(fighter);
        EnemyManager.i.AddEnemyInRange(enemy);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent<MeleeFighter>(out var fighter)) Forget(fighter);
    }

    private void Forget(MeleeFighter fighter)
    {
        if (enemy.TargetsInRange.Remove(fighter)) EnemyManager.i.RemoveEnemyInRange(enemy);
    }
}