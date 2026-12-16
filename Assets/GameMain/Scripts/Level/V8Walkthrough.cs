using UnityEngine;

/// <summary>只给关卡 01 白模跑图使用。捷径和重生点只在本次 Play 生效，不写入正式存档。</summary>
[RequireComponent(typeof(CharacterController))]
public sealed class V8Walkthrough : MonoBehaviour
{
    [Header("白模相机与交互物")]
    [SerializeField] private Camera m_camera;
    [SerializeField] private GameObject m_seal, m_north, m_gate, m_side, m_grate, m_ladder;
    [SerializeField] private Transform[] m_fires;
    private CharacterController m_body;
    private Animator m_animator;
    private float m_yaw, m_pitch = 14, m_fall;
    private Vector3 m_spawn;
    private string m_fire = "Start";
    private string m_prompt;
    private bool m_help = true;

    private void Start()
    {
        m_body = GetComponent<CharacterController>();
        m_animator = GetComponent<Animator>();
        // PlayerMove 的 0 档是蹲姿，正式动画系统在初始化时切换到 1 档站立。
        m_animator.SetFloat("PlayerState", 1f);
        m_spawn = transform.position;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
    }

    private void Place(Vector3 point, float yaw)
    {
        m_body.enabled = false;
        transform.SetPositionAndRotation(point + Vector3.up * .12f, Quaternion.Euler(0, yaw, 0));
        m_body.enabled = true;
        m_fall = 0;
        m_yaw = yaw;
        m_pitch = 14;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab)) m_help = !m_help;
        if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
        if (Input.GetMouseButtonDown(0)) Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            m_yaw += Input.GetAxisRaw("Mouse X") * 2.5f;
            m_pitch = Mathf.Clamp(m_pitch - Input.GetAxisRaw("Mouse Y") * 2, -45, 65);
        }

        if (Input.GetKeyDown(KeyCode.R) || transform.position.y < -16) Place(m_spawn, 0);
        Vector3 move = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
        move = Quaternion.Euler(0, m_yaw, 0) * Vector3.ClampMagnitude(move, 1);
        bool run = Input.GetKey(KeyCode.LeftShift);
        if (move.sqrMagnitude > .001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(move), 600 * Time.deltaTime);
        m_animator.SetFloat("MoveSpeed", move.magnitude * (run ? 5 : 2), .1f, Time.deltaTime);
        m_fall = m_body.isGrounded ? -4 : Mathf.Max(-25, m_fall - 24 * Time.deltaTime);
        m_body.Move((move * (run ? 3.43f : 2.33f) + Vector3.up * m_fall) * Time.deltaTime);
        Interact(Input.GetKeyDown(KeyCode.E));
    }

    // 交互距离从脚下算。栅门只在高廊侧开启，放梯后允许往返。
    private void Interact(bool use)
    {
        m_prompt = "";
        Vector3 p = transform.position;
        bool Near(Vector3 q, float distance = 2.6f) => Vector3.Distance(p, q) < distance;
        if (m_seal.activeSelf && Near(m_seal.transform.position, 3))
        {
            m_prompt = "E   Take seal / open north stairs";
            if (use) { m_seal.SetActive(false); m_north.SetActive(false); }
        }
        else if (m_gate.activeSelf && Near(m_gate.transform.position, 4))
        {
            m_prompt = m_seal.activeSelf ? "Seal required" : "E   Open the golden gate";
            if (use && !m_seal.activeSelf) m_gate.SetActive(false);
        }
        else if (m_side.activeSelf && Near(m_side.transform.position))
        {
            m_prompt = p.z < 15 ? "Opens from the plaza" : "E   Open shortcut B";
            if (use && p.z >= 15) m_side.SetActive(false);
        }
        else if (Near(m_grate.transform.position, 3))
        {
            m_prompt = m_grate.activeSelf ? "E   Lower ladder C3" : "E   Descend C3";
            if (use)
            {
                if (m_grate.activeSelf) { m_grate.SetActive(false); m_ladder.SetActive(true); }
                else Place(m_ladder.transform.position + Vector3.back * 1.3f, 180);
            }
        }
        else if (Near(m_ladder.transform.position, 3))
        {
            m_prompt = m_grate.activeSelf ? "Release C3 from the upper gallery" : "E   Climb C3";
            if (use && !m_grate.activeSelf) Place(m_grate.transform.position + Vector3.forward * 1.6f, 90);
        }
        else foreach (var fire in m_fires)
        {
            if (!Near(fire.position)) continue;
            m_prompt = "E   Set return point / " + fire.name;
            if (use) { m_spawn = p; m_fire = fire.name; }
            break;
        }
    }

    private void LateUpdate()
    {
        // 对齐项目 CameraWatchPoint，墙角或低顶处收近，忽略角色自身。
        Vector3 pivot = transform.position + Vector3.up * 2.06f;
        Quaternion rot = Quaternion.Euler(m_pitch, m_yaw, 0);
        Vector3 back = rot * Vector3.back;
        float d = Physics.SphereCast(pivot, .24f, back, out var hit, 3.5f, 1, QueryTriggerInteraction.Ignore)
            ? Mathf.Max(.12f, hit.distance - .08f) : 3.5f;
        m_camera.transform.SetPositionAndRotation(pivot + back * d, rot);
    }

    private void OnGUI()
    {
        if (m_help)
        {
            GUI.Box(new Rect(12, 12, 406, 48),
                $"V8   {m_fire}   /   Y {transform.position.y:F1} m   /   Seal {(m_seal.activeSelf ? "-" : "OK")}    /    C3 {(m_grate.activeSelf ? "closed" : "open")}\nWASD   Mouse   Shift run   E use   R return   Tab hide");
        }
        if (!string.IsNullOrEmpty(m_prompt)) GUI.Box(new Rect(Screen.width / 2 - 160, Screen.height - 78, 320, 32), m_prompt);
    }
}
