using UnityEngine;

/// <summary>正式关卡的永久变化。运行时只读场景引用，白模控制器不参与游戏。</summary>
public sealed class LevelRoute : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private GameObject seal, northLock, goldenGate, cemeteryGate, plazaDoor, westDoor, grate, ladder;
    [SerializeField] private Transform upperLanding, lowerLanding;
    [SerializeField] private float abyssHeight = -27f;

    [System.Flags]
    private enum Progress { Seal = 1, Gold = 2, Cemetery = 4, Plaza = 8, Ladder = 16 }
    private Progress m_state;
    private Color m_sky, m_horizon, m_ground;
    private Light m_sun;
    private float m_daylight;
    private Vector3 m_safePoint;
    private Health m_health;
    private int m_groundMask;

    private void Awake()
    {
        m_groundMask = LayerMask.GetMask("Default", "Obstacles");
        m_sun = RenderSettings.sun;
        if (m_sun) m_daylight = m_sun.intensity;
        m_sky = RenderSettings.ambientSkyColor;
        m_horizon = RenderSettings.ambientEquatorColor;
        m_ground = RenderSettings.ambientGroundColor;
        m_health = player.GetComponent<Health>();
        m_safePoint = player.transform.position;
        Restore();
    }

    public void Restore()
    {
        m_state = (Progress)LevelPersistence.RouteFlags;
        seal.SetActive(!Has(Progress.Seal));
        northLock.SetActive(!Has(Progress.Seal));
        goldenGate.SetActive(!Has(Progress.Gold));
        cemeteryGate.SetActive(!Has(Progress.Cemetery));
        plazaDoor.SetActive(!Has(Progress.Plaza));
        westDoor.SetActive(!Has(Progress.Plaza));
        grate.SetActive(!Has(Progress.Ladder));
        ladder.SetActive(Has(Progress.Ladder));
    }

    private bool Has(Progress flag) => (m_state & flag) != 0;

    public string Prompt(RoutePoint point)
    {
        if (!player.acceptInput || m_health.IsDead || UIPauseService.IsPausedByUI) return null;
        bool north = player.transform.position.z > point.transform.position.z;
        switch (point.Kind)
        {
            case RoutePoint.Action.Seal: return Has(Progress.Seal) ? null : "按 E 取走圣印，解除北梯封锁";
            case RoutePoint.Action.Golden: return Has(Progress.Gold) ? null :
                Has(Progress.Seal) ? "按 E 推开金枝之门" : "需要圣印 · 从教堂东侧的送葬室下行";
            case RoutePoint.Action.Cemetery: return Has(Progress.Cemetery) ? null :
                north ? "按 E 卸下墓园门闩" : "门闩在北面 · 绕行西墓道";
            case RoutePoint.Action.Plaza: return Has(Progress.Plaza) ? null :
                north ? "按 E 打通教堂捷径" : "只能从广场侧打开";
            case RoutePoint.Action.West: return Has(Progress.Plaza) ? null : "只能从广场侧打开";
            case RoutePoint.Action.Upper: return Has(Progress.Ladder) ? "按 E 下到锁链大厅" : "按 E 放下直梯";
            case RoutePoint.Action.Lower: return Has(Progress.Ladder) ? "按 E 攀上高廊" : "需要先在高廊放下直梯";
            default: return null;
        }
    }

    public void Use(RoutePoint point)
    {
        if (Prompt(point) == null || !point.GetComponent<InteractableSensor>().Contains(player.transform.position)) return;
        bool north = player.transform.position.z > point.transform.position.z;
        Progress flag;
        string message;
        switch (point.Kind)
        {
            case RoutePoint.Action.Seal:
                flag = Progress.Seal;
                message = "获得圣印 · 北梯已开启，沿高廊向东返回广场";
                break;
            case RoutePoint.Action.Golden when Has(Progress.Seal):
                flag = Progress.Gold;
                message = "金枝之门已开启 · 西北祈祷室有篝火";
                break;
            case RoutePoint.Action.Cemetery when north:
                flag = Progress.Cemetery;
                message = "墓园东扉已开启";
                break;
            case RoutePoint.Action.Plaza when north:
                flag = Progress.Plaza;
                message = "西侧列廊已贯通 · 可返回教堂";
                break;
            case RoutePoint.Action.Upper when !Has(Progress.Ladder):
                flag = Progress.Ladder;
                message = "已放下直梯";
                break;
            case RoutePoint.Action.Upper:
            case RoutePoint.Action.Lower when Has(Progress.Ladder):
                if (player.MeleeFighter.inAction || player.playerDodge.IsDodging) return;
                var landing = point.Kind == RoutePoint.Action.Upper ? lowerLanding : upperLanding;
                player.PlaceAtGate(landing.position, landing.rotation);
                return;
            default: return;
        }

        LevelPersistence.RouteFlags = (int)(m_state | flag);
        Restore();
        if (flag != Progress.Seal) GameEvents.RaiseShortcutUnlocked(point.Kind.ToString());
        ToastService.Show(message);
    }

    // 地窖地面在 -20 米。只在跌出整张地图时判死，把魂留在最后的可站立位置。
    public Vector3 DropOrigin(Vector3 position) => position.y < abyssHeight ? m_safePoint : position;

    private void LateUpdate()
    {
        var position = player.transform.position;
        if (m_sun)
        {
            float day = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-7, -.4f, position.y));
            m_sun.intensity = m_daylight * day;
            float scale = Mathf.Lerp(.58f, 1, day);
            RenderSettings.ambientSkyColor = m_sky * scale;
            RenderSettings.ambientEquatorColor = m_horizon * scale;
            RenderSettings.ambientGroundColor = m_ground * scale;
        }
        if (m_health.IsDead || !player.acceptInput || UIPauseService.IsPausedByUI) return;
        if (position.y < abyssHeight)
            DamageRouter.ApplyAmount(player.CharacterController, null, position, 1000000f, E_DamageSource.Environment, false);
        else if (player.CharacterController.isGrounded && Physics.Raycast(position + Vector3.up * .25f,
                     Vector3.down, .65f, m_groundMask, QueryTriggerInteraction.Ignore))
            m_safePoint = position;
    }
}