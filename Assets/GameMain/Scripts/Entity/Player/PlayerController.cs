using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using Cinemachine;
using UnityEngine.Rendering;

/// <summary>
/// 玩家控制器协调奇
/// 职责：持有子组件引用 管理acceptInput 协调Update顺序 转发输入
/// 所有枚举和状态集中定义 子组件通过引用访问
/// </summary>
public class PlayerController : MonoBehaviour
{

    [HideInInspector] public PlayerMovement playerMovement;
    [HideInInspector] public PlayerCombat playerCombat;
    [HideInInspector] public PlayerLockOn playerLockOn;
    [HideInInspector] public PlayerAnimator playerAnimator;
    [HideInInspector] public PlayerDodge playerDodge;       // 翻滚组件（P2）
    [HideInInspector] public PlayerStamina playerStamina;   // 耐力组件（P1）
    [HideInInspector] public ParrySystem parrySystem;       // 格挡/弹反组件（T1）
    [HideInInspector] public WeaponSwitcher weaponSwitcher; // 近战/远程模式切换（1/2 键）

    public Transform PlayerTransform { get; private set; }
    public Animator Animator { get; private set; }
    public CharacterController CharacterController { get; private set; }
    public MeleeFighter MeleeFighter { get; private set; }
    [Header("远程武器")]
    public RangedFighter RangedFighter;

    /// <summary>是否正在锁定敌人</summary>
    public bool IsLocking => playerLockOn.IsLocking;

    /// <summary>
    /// 当前是否在用远程武器（弓）。
    /// T4 右键分流：拿弓 → 右键 = 瞄准；近战武器 → 右键 = 格挡/弹反。
    /// 两者在 PlayerActions 里都绑右键，不分流时按一下会同时瞄准 + 举盾。
    ///
    /// 【为什么两个信号都要看】
    ///   WeaponSwitcher.IsUsingRanged：按 1/2 切出来的模式，是"正在用弓"的权威状态；
    ///   RangedFighter.HasRangedWeapon：当前激活槽是不是弓，只在 WeaponManager.SwitchToSlot 里维护，
    ///   单独用它会在"刚装备弓但还没按 2"时漏判（实测踩过：装弓后右键照样举盾）。
    /// </summary>
    private bool IsRangedWeaponEquipped =>
        (weaponSwitcher != null && weaponSwitcher.IsUsingRanged) ||
        (RangedFighter != null && RangedFighter.HasRangedWeapon);

    /// <summary>当前锁定的敌人</summary>
    public EnemyController LockedEnemy => playerLockOn.LockedEnemy;

    /// <summary>目标敌人（读写）</summary>
    public EnemyController TargetEnemy
    {
         get => playerLockOn.TargetEnemy; 
         set => playerLockOn.TargetEnemy = value;
    }
          
    /// <summary>强制解锁</summary>
    public void ForceUnlock() => playerLockOn.ForceUnlock();    /// <summary>获取目标方向</summary>
    public Vector3 GetTargetingDir() => playerLockOn.GetTargetingDir();

    /// <summary>重置垂直速度（翻滚时调用）</summary>
    public void ResetVerticalVelocity() => playerMovement.ResetVerticalVelocity();

    /// <summary>
    /// 复位到「新开一局」的状态：满血、回出生点、清锁定与输入残留。
    ///
    /// 【为什么需要】
    ///   单场景阶段「返回主菜单 → 再开始」不重载场景 —— GF 的 LoadScene 是 additive 加载，
    ///   对当前场景再加载一次会多出一整套框架/玩家/敌人实例。所以复位只能在代码里做。
    ///
    /// 【不负责】
    ///   敌人血量/位置、掉落物、篝火状态。真正的整关重置等 GF-4 拆出关卡场景后由重载完成。
    /// </summary>
    public void ResetForNewRun()
    {
        ResetForNewRun(m_SpawnPosition, m_SpawnRotation, m_SpawnCaptured);
    }

    /// <summary>
    /// 在指定落点复活（篝火重生用）。除落点外，其余复位逻辑与「新开一局」完全一致。
    ///
    /// 【为什么做成重载，而不是另写一套复活】
    ///   复活要做四件事：Health 复活、落点、清输入/锁定、战斗层切回 Empty。
    ///   漏掉任何一件都会留下可观测的坏状态（最典型的是漏掉 ResetCombatPose →
    ///   复活后一直保持倒地姿势，要打一拳才被顶掉）。所以把落点做成参数，
    ///   不复制第二份实现。
    /// </summary>
    // 穿雾只搬运角色、清除惯性与视角锁，不回满血量或耐力。
    public void PlaceAtGate(Vector3 position, Quaternion rotation)
    {
        ForceUnlock();
        TargetEnemy = null;
        CancelAim();
        ClearInput();
        CharacterController.enabled = false;
        PlayerTransform.SetPositionAndRotation(position, rotation);
        CharacterController.enabled = true;
        playerMovement.ResetVerticalVelocity();
        CameraManager.Instance?.SnapAfterWarp(rotation);
    }

    public void ResetForNewRun(Vector3 position, Quaternion rotation)
    {
        ResetForNewRun(position, rotation, true);
    }

    private void ResetForNewRun(Vector3 position, Quaternion rotation, bool movePlayer)
    {
        // Start 还没跑（刚加载完场景）时组件引用都是空的，这时也不需要复位
        if (playerMovement == null || PlayerTransform == null) return;

        // 1. 复活：isDead 只有 Health 能清，绕过它会出现「满血但打不了」的僵尸态
        Health health = GetComponent<Health>();
        if (health != null) health.ResetToFull();

        // 2. 落点：CharacterController 开着时直接改 transform 会被它顶回去
        if (movePlayer)
        {
            bool controllerWasEnabled = CharacterController != null && CharacterController.enabled;
            if (controllerWasEnabled) CharacterController.enabled = false;
            PlayerTransform.SetPositionAndRotation(position, rotation);
            if (controllerWasEnabled) CharacterController.enabled = true;
        }

        // 3. 清锁定 / 瞄准 / 输入残留，避免带着死亡瞬间的状态进新一局
        ForceUnlock();
        CameraManager.Instance?.ClearLockTarget();
        CancelAim();
        ClearInput();
        playerMovement.ResetVerticalVelocity();

        // 4. 把战斗层从死亡动作切回 Empty。
        //    死亡时 MeleeFighter 会 CrossFade 到 layer 1 的 Melee_FallBackDeath，
        //    那一层不会自己复位；不切回去角色会一直保持倒地姿势（攻击一次才会被顶掉）。
        MeleeFighter?.ResetCombatPose();
        if (movePlayer) CameraManager.Instance?.SnapAfterWarp(rotation);
    }

    /// <summary>
    /// 玩家姿态枚举
    /// </summary>
    public enum E_PlayerPosture
    {
        Crouch,//蹲下
        Falling,//下落
        Stand,//站立
        Jumping,//滞空
        Landing//着陆
    }
    public E_PlayerPosture PlayerPosture = E_PlayerPosture.Stand;

    /// <summary>
    /// 玩家行动状态枚举
    /// </summary>
    public enum E_LocomotionState
    {
        Idle,
        Walk,
        Run
    }
    public E_LocomotionState LocomotionState = E_LocomotionState.Idle;

    /// <summary>
    /// 玩家手臂状态枚举
    /// </summary>
    public enum E_ArmState
    {
        Normal,
        Aim,
        Lock,
    }
    public E_ArmState ArmState = E_ArmState.Normal;

    [HideInInspector] public bool acceptInput = true;

    /// <summary>出生点（Start 时记录），供「返回主菜单 → 再开始」复位用</summary>
    private Vector3 m_SpawnPosition;
    private Quaternion m_SpawnRotation;
    private bool m_SpawnCaptured;

    // Shift 双功能：短按翻滚 / 长按疾跑。
    // 阈值来自 Player 表的 run_hold_threshold（Awake 解析一次，运行中不查表）
    private Player m_configRow;
    private float SprintHoldThreshold => m_configRow != null ? m_configRow.RunHoldThreshold : 0f;
    float shiftPressedRealtime;
    bool shiftHeld;
    bool sprintEngaged;

    WeaponPickup nearestPickup;
    ShopNPC nearestShopNPC;
    public void SetNearestPickup(WeaponPickup pickup)
    {
        nearestPickup = pickup;
    }

    public void SetNearestShopNPC(ShopNPC npc)
    {
        nearestShopNPC = npc;
    }

    // ==================== 可交互物（篝火 / 掉魂 / 雾门 / 捷径门） ====================
    // 由 InteractableSensor 按距离登记进出。这里存的是「在范围内的候选集」，
    // 最终点谁由 GetNearestInteractable 按距离决定 —— 可能同时站在篝火与武器旁。
    private readonly List<IInteractable> m_InteractablesInRange = new List<IInteractable>();

    /// <summary>登记一个进入范围的交互物（天然去重）</summary>
    public void RegisterInteractable(IInteractable target)
    {
        if (target == null || m_InteractablesInRange.Contains(target)) return;
        m_InteractablesInRange.Add(target);
    }

    /// <summary>注销一个离开范围（或被销毁）的交互物</summary>
    public void UnregisterInteractable(IInteractable target)
    {
        if (target == null) return;
        m_InteractablesInRange.Remove(target);
    }

    /// <summary>
    /// 取范围内最近的可交互物，没有则返回 null。
    ///
    /// 【为什么要剔除销毁对象】IInteractable 是普通接口，掉了的 MonoBehaviour
    /// 变成 Unity 的「假 null」，接口引用上的 == null 判不出来（会抛 MissingReference）。
    /// 掉魂被拾走、雾门被 SetActive(false) 都会留下这种条目。
    /// </summary>
    public IInteractable GetNearestInteractable()
    {
        IInteractable nearest = null;
        float nearestSqrDistance = float.MaxValue;
        Vector3 selfPosition = transform.position;

        for (int i = m_InteractablesInRange.Count - 1; i >= 0; i--)
        {
            IInteractable candidate = m_InteractablesInRange[i];

            if (!IsInteractableAlive(candidate))
            {
                m_InteractablesInRange.RemoveAt(i);
                continue;
            }

            if (!candidate.CanInteract) continue;

            Transform anchor = candidate.InteractAnchor;
            if (anchor == null) continue;

            float sqrDistance = (anchor.position - selfPosition).sqrMagnitude;
            if (sqrDistance >= nearestSqrDistance) continue;

            nearestSqrDistance = sqrDistance;
            nearest = candidate;
        }

        return nearest;
    }

    /// <summary>接口引用不能用 Unity 的 null 判定，要转成 UnityEngine.Object 再比</summary>
    private static bool IsInteractableAlive(IInteractable target)
    {
        return target != null && (target as UnityEngine.Object) != null;
    }
    public void Awake()
    {
        MeleeFighter = GetComponent<MeleeFighter>();
        RangedFighter = GetComponent<RangedFighter>();
        m_configRow = CharacterConfigIdentity.GetPlayerRow(this);
    }

    /// <summary>
    /// 获得组件
    /// </summary>
    void Start()
    {
        PlayerTransform = transform;
        Animator = GetComponent<Animator>();
        CharacterController = GetComponent<CharacterController>();

        // 记录出生点：单场景阶段「返回主菜单 → 再开始」不重载场景，只能把玩家拉回这里
        m_SpawnPosition = transform.position;
        m_SpawnRotation = transform.rotation;
        m_SpawnCaptured = true;

        
        playerMovement = GetComponent<PlayerMovement>();
        playerCombat = GetComponent<PlayerCombat>();
        playerLockOn = GetComponent<PlayerLockOn>();
        playerAnimator = GetComponent<PlayerAnimator>();
        playerDodge = GetComponent<PlayerDodge>();
        playerStamina = GetComponent<PlayerStamina>();
        parrySystem = GetComponent<ParrySystem>();
        weaponSwitcher = GetComponent<WeaponSwitcher>();
        if (playerStamina == null)
            Debug.LogWarning("[PlayerController] 玩家未挂 PlayerStamina，攻击将不扣耐力", this);
        if (playerDodge == null)
            Debug.LogWarning("[PlayerController] 玩家未挂 PlayerDodge，翻滚不可用", this);
        if (parrySystem == null)
            Debug.LogWarning("[PlayerController] 玩家未挂 ParrySystem，右键格挡/弹反不可用", this);
        if (weaponSwitcher == null)
            Debug.LogWarning("[PlayerController] 玩家未挂 WeaponSwitcher，1/2 切近战·远程不可用，右键会一律当格挡", this);

        playerMovement.Init(CharacterController , Animator ,MeleeFighter , this);
        playerCombat.Init(MeleeFighter, playerLockOn, this, playerStamina);
        playerLockOn.Init(this);
        playerAnimator.Init(Animator, this, playerMovement);
        playerDodge?.Init(Animator, this, playerMovement, playerStamina,
            MeleeFighter != null ? MeleeFighter.HealthComponent : GetComponent<Health>(),
            CharacterController);

        
        Debug.Log("当前金币" + CurrencyManager.Instance.Gold);
    }
  
    // 所有传感器完成登记后，只显示本帧 E 键会选择的目标。
    private string m_LastPrompt;

    private void LateUpdate()
    {
        var target = acceptInput && !UIPauseService.IsPausedByUI ? GetNearestInteractable() : null;
        string prompt = target?.InteractPrompt;
        if (m_LastPrompt == prompt) return;
        m_LastPrompt = prompt;
        if (string.IsNullOrEmpty(prompt)) InteractionPromptForm.Hide();
        else InteractionPromptForm.Show(prompt);
    }

    private void OnDisable()
    {
        if (m_LastPrompt != null) InteractionPromptForm.Hide();
        m_LastPrompt = null;
    }

    void Update()
    {
        // Shift 长按 → 疾跑（在短按翻滚判定之前就咬合）
        if (shiftHeld && !sprintEngaged
            && Time.unscaledTime - shiftPressedRealtime >= SprintHoldThreshold)
        {
            sprintEngaged = true;
            playerMovement.SetRunning(true);
        }

        if ((MeleeFighter != null && MeleeFighter.HealthComponent != null && MeleeFighter.HealthComponent.IsDead)
            || !acceptInput)
        {
            ClearInput();
        }

        // 失去 gameplay 焦点（Alt 松光标 / 背包 / 商店）时，右键的 canceled 回调会被
        // GetAimInput 开头的焦点判断挡掉，这里幂等取消，避免 UI 关掉后仍挂着右肩机位。
        // 格挡同理：焦点丢了还留着格挡 = 白拿一份减伤（SetBlocking 幂等，重复调用无开销）
        if (!CursorManager.Instance.IsGameplayFocused)
        {
            CancelAim();
            parrySystem?.SetBlocking(false);
        }

        // T4：换/收起弓之后不能再保持格挡（右键这时归瞄准，举盾会互相顶）
        if (parrySystem != null && parrySystem.IsBlocking && IsRangedWeaponEquipped)
            parrySystem.SetBlocking(false);

        // 商店这类模态界面打开时冻结角色输入（HUD 仍然显示）
        if (UIRouter.IsOpen(UIPaths.ShopForm))
        {
            ClearInput();
            return;
        }

        //按顺序执行子组件逻辑
        playerLockOn.Tick();        //先检查锁定距离
        playerMovement.Tick();      //物理/重力/移动
        playerAnimator.Tick();      //同步动画参数
    }

    #region 输入相关
    /// <summary>
    /// 拾取 / 商店 / 世界交互输入（E）。优先级：关卡交互物 > 商店 NPC > 地面武器。
    ///
    /// 【为什么交互物排第一】篝火是「死亡 → 重生」闭环唯一的入口，站过去点不开会
    /// 直接卡住验收流程；商店与武器拾取在关卡里各有固定点位，重叠概率更低。
    /// 三个来源都只认「最近的一个」，改优先级只改这一个方法。
    /// </summary>
    /// <param name="context"></param>
    public void GetPickup_ShopInput(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        // 模态界面开着（背包 / 商店 / 暂停 / 死亡）时鼠标已解锁，不再响应世界交互。
        // 这条闸门原先 E 键没有，属于历史遗留：开着背包按 E 会隔空装备地上的武器。
        if (CursorManager.Instance != null && !CursorManager.Instance.IsGameplayFocused) return;

        IInteractable interactable = GetNearestInteractable();
        if (interactable != null)
        {
            interactable.Interact();
            return;
        }

        if(nearestShopNPC != null)
        {
            nearestShopNPC.OpenShop();
            return;
        }

        if (nearestPickup != null)
        {
            nearestPickup.TryEquip();
        }
    }

    /// <summary>
    /// 拾取输入。Prefab 上 PlayerInput 事件绑的是这个方法名。
    /// </summary>
    public void GetPickupInput(InputAction.CallbackContext context)
    {
        GetPickup_ShopInput(context);
    }
    
    /// <summary>
    /// 移动输入
    /// </summary>
    /// <param name="context"></param>
    public void GetMoveInput(InputAction.CallbackContext context)
    {
        playerMovement.HandleMoveInput(context);
    }

    /// <summary>
    /// Shift 双功能：按下计时；超过阈值进入疾跑；松开时若未疾跑则翻滚。
    /// 不再走独立的 Dodge 按键，避免与 Run 抢同一个键。
    /// </summary>
    public void GetRunInput(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            shiftHeld = true;
            shiftPressedRealtime = Time.unscaledTime;
            sprintEngaged = false;
            playerMovement.SetRunning(false);
            return;
        }

        if (context.canceled)
        {
            shiftHeld = false;
            bool wasSprint = sprintEngaged;
            sprintEngaged = false;
            playerMovement.SetRunning(false);

            // 短按 → 翻滚（长按疾跑松开不翻滚）
            if (!wasSprint && CursorManager.Instance != null && CursorManager.Instance.IsGameplayFocused)
            {
                playerDodge?.TryDodge();
            }
        }
    }
    
    /// <summary>
    /// 蹲下输入
    /// </summary>
    /// <param name="context"></param>
    public void GetCrouchInput(InputAction.CallbackContext context)
    {
        playerMovement.HandleCrouchInput(context);
    }
    
    /// <summary>
    /// 瞄准输入。
    /// 射击状态与相机机位必须同一事务切换，否则会出现「有准星没有右肩机位」或反过来的假瞄准。
    /// </summary>
    /// <param name="context"></param>
    public void GetAimInput(InputAction.CallbackContext context)
    {   
        if(!CursorManager.Instance.IsGameplayFocused) return;
        if(RangedFighter == null) return;

        // T4 右键分流：只有拿弓时右键才是瞄准；近战武器下这个键归格挡（见 GetBlockInput）。
        // 否则一手举盾一手拉弓，格挡/弹反永远测不准。
        if (context.performed && !IsRangedWeaponEquipped) return;

        if (context.performed)
        {
            // 参考行为：进入瞄准会退出近战锁定
            playerLockOn.ForceUnlock();
            ArmState = E_ArmState.Aim;
            RangedFighter.SetAiming(true);
            if (CameraManager.Instance != null)
                CameraManager.Instance.SetAiming(true);
        }
        else if (context.canceled)
        {
            RangedFighter.SetAiming(false);
            ArmState = playerLockOn.IsLocking
                ? E_ArmState.Lock
                : E_ArmState.Normal;
            if (CameraManager.Instance != null)
                CameraManager.Instance.SetAiming(false);
        }
    }

    /// <summary>
    /// 幂等取消瞄准。
    /// 失去 gameplay 焦点时 GetAimInput 开头的焦点判断会把 canceled 挡掉，
    /// 不补这一手会在 UI 后面留下 isAiming = true 与右肩机位。
    /// </summary>
    private void CancelAim()
    {
        if (RangedFighter == null || !RangedFighter.IsAiming)
            return;

        RangedFighter.SetAiming(false);
        ArmState = playerLockOn.IsLocking
            ? E_ArmState.Lock
            : E_ArmState.Normal;
        if (CameraManager.Instance != null)
            CameraManager.Instance.SetAiming(false);
    }

    /// <summary>
    /// 射击输入
    /// </summary>
    /// <param name="context"></param>
    public void GetFireInput(InputAction.CallbackContext context)
    {
        if(!CursorManager.Instance.IsGameplayFocused) return;
        if(RangedFighter == null) return;
        if(!context.performed) return;

        //获取瞄准方向(从摄像机中心发射射线)
        Vector3 aimDirection  = playerLockOn.GetAimDirection();

        //尝试射击
        RangedFighter.TryFire(aimDirection);
    }

   /// <summary>
   /// 背包输入（反引号）。GF 接管 UI 后直接开关 PackageForm：
   /// 暂停与光标由 PackageForm 继承的 GameUIForm 统一处理，这里不再手写 AddLock。
   /// </summary>
   /// <param name="context"></param>
    public void GetBackpackInput(InputAction.CallbackContext context)
    {
        if(!context.performed) return;

        // 已经开着 → 关掉（反引号即开关，与旧版行为一致）
        if (UIRouter.IsOpen(UIPaths.PackageForm))
        {
            UIRouter.Close(UIPaths.PackageForm);
            return;
        }

        // 打开背包前先关掉其它弹窗，避免两个模态叠在一起
        CloseSubPanels();

        UIRouter.Open(UIPaths.PackageForm, "Popup");
    }
    
    /// <summary>
    /// 轻攻击输入
    /// </summary>
    /// <param name="context"></param>
    public void GetLightAttack(InputAction.CallbackContext context)
    {
        if(!CursorManager.Instance.IsGameplayFocused) return;
        playerCombat.HandleLightAttack(context);
    }


    /// <summary>
    /// 锁定输入
    /// </summary>
    /// <param name="context"></param>
    public void GetLockInput(InputAction.CallbackContext context)
    {
        if(!CursorManager.Instance.IsGameplayFocused) return;

        // 瞄准中忽略锁定键：否则 LockEnemy 会把相机切回普通锁定、并把 ArmState 改成 Lock，
        // 而 RangedFighter 仍处于瞄准 → 出现「角色还在瞄、相机已经不在右肩」的假状态。
        // 想改成「按 Q 先取消瞄准、再进入锁定」，把下面这行替换成 CancelAim(); 后继续往下走。
        if (ArmState == E_ArmState.Aim) return;

        playerLockOn.HandleLockInput(context);
    }

    /// <summary>
    /// 跳跃输入。Prefab 上 PlayerInput 事件绑的是这个方法名，转发给 PlayerMovement。
    /// </summary>
    public void GetJumpInInput(InputAction.CallbackContext context)
    {
        if (!CursorManager.Instance.IsGameplayFocused) return;
        playerMovement.HandleJumpInput(context);
    }

    /// <summary>
    /// 翻滚输入。Shift 双功能走 GetRunInput；此方法保留给调试/其他调用。
    /// </summary>
    public void GetDodgeInput(InputAction.CallbackContext context)
    {
        if (!context.performed) return;
        if (!CursorManager.Instance.IsGameplayFocused) return;
        playerDodge?.TryDodge();
    }

    /// <summary>
    /// 格挡/弹反输入（T1 已接通）。按下 = 开始格挡（弹反窗口从这一刻起算），松开 = 结束。
    ///
    /// 右键同时绑了 Aim 与 Block（T4 才按武器类型分流），所以按下右键会同时进入瞄准 + 格挡，
    /// 这是 T1 结束时的已知状态，不是 bug。
    /// </summary>
    public void GetBlockInput(InputAction.CallbackContext context)
    {
        if (parrySystem == null) return;

        // T4 右键分流：拿弓时右键是瞄准，不举盾（弹反只属于近战 + 盾）。
        // canceled 分支不拦：万一换武器时还按着，松开必须无条件收格挡。
        if (context.performed && IsRangedWeaponEquipped) return;

        if (context.performed)
        {
            if (!CursorManager.Instance.IsGameplayFocused) return;
            parrySystem.SetBlocking(true);
        }
        else if (context.canceled)
        {
            // 松开必须无条件生效：模态界面/Alt 松光标时焦点已丢，若这里也被拦掉，
            // 关掉界面后格挡状态会一直挂着（与 GetAimInput 的 canceled 处理同理）
            parrySystem.SetBlocking(false);
        }
    }

    public void GetShowCursorInput(InputAction.CallbackContext context)
    {

        Debug.Log($"GetShowCursorInput: {context.phase}"); 
        if(context.performed)
        {
            CursorManager.Instance.HoldCursor();
        }
        else if (context.canceled)
        {
            CursorManager.Instance.ReleaseCursor();
        }
    }

    /// <summary>
    /// 暂停/恢复输入（Esc）。绑定在 PlayerActions 的 Pause action 上。
    ///
    /// 【为什么不走 CursorManager.IsGameplayFocused 闸门】暂停时鼠标锁已经解除，
    /// 若沿用「只有游戏聚焦才响应」，按 Esc 就永远恢复不了。
    /// 【为什么不在这里直接开关界面】界面与流程的开关只经 ProcedureGame 一处；
    /// 输入层只发菜单命令（GF Event），不持有 UI 状态。
    /// </summary>
    public void GetPauseInput(InputAction.CallbackContext context)
    {
        if (!context.performed) return;

        // 已经暂停 → Esc 恢复。真正解除暂停在 PauseForm.OnClose（UIPauseService 计数归零）
        if (UIRouter.IsOpen(UIPaths.PauseForm))
        {
            GameEntry.Event.Fire(this, MenuCommandEventArgs.Create(ProcedureGame.CommandResume));
            return;
        }

        // 其它模态（背包/商店/死亡/抽卡）开着时不抢 Esc：
        // 这些界面有自己的关闭路径，不要再叠一层暂停上去。
        if (UIPauseService.IsPausedByUI) return;

        GameEntry.Event.Fire(this, MenuCommandEventArgs.Create(ProcedureGame.CommandPause));
    }

    /// <summary>
    /// 清空所有输入状态
    /// </summary>
    void ClearInput()
    {
        shiftHeld = false;
        sprintEngaged = false;
        playerMovement?.ClearInput();
        // 死亡 / 进菜单 / 开商店都要收格挡：否则复活后没按右键也带着减伤
        parrySystem?.SetBlocking(false);
    }
     #endregion
     
    /// <summary>
    /// 关闭所有弹窗。Package / Lottery / Shop 都已迁到 GF，这里只剩 UIRouter。
    /// </summary>
    private void CloseSubPanels()
    {
        UIRouter.Close(UIPaths.PackageForm);
        UIRouter.Close(UIPaths.LotteryForm);
        UIRouter.Close(UIPaths.ShopForm);
    }
}
 