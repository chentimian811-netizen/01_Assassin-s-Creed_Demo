using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Boss 1 沙盒部署工具（M0 产出，M1b 使用）。
///
/// 【为什么是工具，不是手动拖预制体】
///   1. TestScene 在 Editor 里是打开状态，手写 .unity YAML 会在下一次保存时被覆盖；
///   2. Boss 的落点要贴地 + 落在 NavMesh 上，手拖容易悬空或被地形挡住；
///   3. 部署动作要幂等、可撤销、可回滚，重复执行不能生成第二份。
///   做法与 Phase4DeployMenu 保持一致：只依赖 C# 类型与 API，不写任何 GUID。
///
/// 【一次性自动执行】
///   存在 Temp/boss_deploy.request 时，回到 Unity 触发重编译后自动跑一次
///   （Temp/ 在 .gitignore 里）。没有这个文件就什么都不做。
///
/// 【本工具在 M0 阶段能做什么】
///   Boss01.prefab 还不存在（M1b 才建），所以「部署」会明确报错并给出下一步，
///   而不是静默失败。「校验预制体」可以提前把 M1b 需要补的组件列清楚。
/// </summary>
public static class BossDeployMenu
{
    /// <summary>一次性自动执行请求文件（相对工程根目录）</summary>
    private const string RequestRelativePath = "Temp/boss_deploy.request";

    /// <summary>一次性自动生成 4 个 Boss 招式资产的请求文件（相对工程根目录）</summary>
    private const string AttackAssetRequestRelativePath = "Temp/boss_attack_assets.request";

    /// <summary>Boss 招式数据资产目录（只保存 ID/动画状态名/命中盒类型，不存数值）</summary>
    private const string AttackAssetDirectory = "Assets/GameMain/Scripts/Entity/Enemy/Boss/Attacks";

    /// <summary>当前只允许在开发沙盒场景里部署</summary>
    private const string RequiredSceneName = "TestScene";

    /// <summary>Boss 1 预制体路径（M1b 创建）</summary>
    private const string BossPrefabPath = "Assets/GameMain/Entities/Enemy/Boss/Boss01.prefab";

    /// <summary>场景实例名：幂等查重与移除都按这个名字</summary>
    private const string BossInstanceName = "Boss01_Sandbox";

    /// <summary>
    /// Boss 相对玩家出生点的偏移：正前方 10m（暂定值）。
    /// 定这个数是让 Boss 一开始在视野里、但不会立刻贴脸；
    /// 正式位置等 M1b 在 Scene 视图里确认后再改这里，别在场景里手拖（会被下次部署覆盖）。
    /// </summary>
    private static readonly Vector3 BossSpawnOffset = new Vector3(0f, 0f, 10f);

    /// <summary>M1b 的 Boss 预制体上必须存在的组件（缺一个都会在运行时报错）</summary>
    private static readonly Type[] RequiredComponents =
    {
        typeof(EnemyController),
        typeof(MeleeFighter),
        typeof(Health),
        typeof(CharacterConfigIdentity),
        typeof(BossPhaseController),
        typeof(BossAttackSelector),
        typeof(Animator),
        typeof(NavMeshAgent),
        typeof(CharacterController),
    };

    /// <summary>M1b 要在 Boss01.controller 的 Override Layer(1) 上准备好的状态名</summary>
    private static readonly string[] RequiredAnimatorStates =
    {
        "Boss_SlashHorizontal",
        "Boss_SlashVertical",
        "Boss_ShieldSwing",
        "Boss_PowerSlash",
        "Roar",
    };

    [MenuItem("ACDemo/Level/Deploy Boss 01 Sandbox", priority = 210)]
    public static void DeployBoss01Menu()
    {
        TryDeployBoss01();
    }

    [MenuItem("ACDemo/Level/Remove Boss 01 Sandbox", priority = 211)]
    public static void RemoveBoss01Menu()
    {
        TryRemoveBoss01();
    }

    [MenuItem("ACDemo/Level/Validate Boss 01 Prefab", priority = 212)]
    public static void ValidateBoss01PrefabMenu()
    {
        ValidateBoss01Prefab();
    }

    [MenuItem("ACDemo/Level/Create Boss 01 Attack Assets", priority = 213)]
    public static void CreateBoss01AttackAssetsMenu()
    {
        CreateBoss01AttackAssets();
    }

    // ==================== M1a 招式数据资产 ====================

    private struct AttackAssetSpec
    {
        public string Id;
        public E_AttackHitbox Hitbox;
    }

    private static readonly AttackAssetSpec[] AttackAssetSpecs =
    {
        new AttackAssetSpec { Id = "Boss_SlashHorizontal", Hitbox = E_AttackHitbox.Weapon },
        new AttackAssetSpec { Id = "Boss_SlashVertical", Hitbox = E_AttackHitbox.Weapon },
        new AttackAssetSpec { Id = "Boss_ShieldSwing", Hitbox = E_AttackHitbox.Shield },
        new AttackAssetSpec { Id = "Boss_PowerSlash", Hitbox = E_AttackHitbox.Weapon },
    };

    /// <summary>
    /// 通过 Unity AssetDatabase 创建/校正 4 个 AttackData 壳。
    /// 动画状态名与 attackId 首版同名；数值仍只来自 Attack 表，不写进 SO。
    /// </summary>
    private static bool CreateBoss01AttackAssets()
    {
        Directory.CreateDirectory(AttackAssetDirectory);
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

        bool ok = true;
        foreach (var spec in AttackAssetSpecs)
        {
            string path = $"{AttackAssetDirectory}/{spec.Id}.asset";
            AttackData asset = AssetDatabase.LoadAssetAtPath<AttackData>(path);
            if (asset == null)
            {
                if (File.Exists(path))
                {
                    Debug.LogError($"[BossDeploy] {path} 已存在但不是 AttackData，已跳过", asset);
                    ok = false;
                    continue;
                }

                asset = ScriptableObject.CreateInstance<AttackData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            var serialized = new SerializedObject(asset);
            serialized.FindProperty("attackId").stringValue = spec.Id;
            serialized.FindProperty("<AnimName>k__BackingField").stringValue = spec.Id;
            serialized.FindProperty("<HitboxToUse>k__BackingField").enumValueIndex = (int)spec.Hitbox;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        Debug.Log(ok
            ? $"[BossDeploy] Boss 01 的 {AttackAssetSpecs.Length} 个 AttackData 已创建/校正：{AttackAssetDirectory}"
            : "[BossDeploy] Boss AttackData 创建未全部完成，请按上面的错误处理");
        return ok;
    }

    // ==================== 部署 ====================

    /// <summary>把 Boss 1 放进当前场景。返回 false = 前置条件不满足（日志里写了原因）</summary>
    private static bool TryDeployBoss01()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != RequiredSceneName)
        {
            Debug.LogError($"[BossDeploy] 当前打开的是「{scene.name}」，本阶段只在 {RequiredSceneName} 里部署，已取消");
            return false;
        }

        // 幂等：已经部署过就不再生成第二份
        GameObject existing = FindBossInstance(scene);
        if (existing != null)
        {
            Debug.Log($"[BossDeploy] 场景里已有 {BossInstanceName}（{existing.transform.position}），跳过");
            return true;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (prefab == null)
        {
            Debug.LogError(
                $"[BossDeploy] 找不到 {BossPrefabPath}。这个预制体由 M1b 创建：" +
                "复制 Assets/GameMain/Entities/Enemy/Enemy.prefab → Boss/Boss01.prefab，" +
                "改 CharacterConfigIdentity.configId=boss_01、MeleeFighter.weaponID=10001，" +
                "并挂上 BossPhaseController（bossId=boss_01）。建好后再执行本菜单。");
            return false;
        }

        PlayerController player = UnityEngine.Object.FindObjectOfType<PlayerController>(true);
        if (player == null)
        {
            Debug.LogError("[BossDeploy] 场景里找不到 PlayerController，无法定位出生点，已取消");
            return false;
        }

        Vector3 position = player.transform.position + BossSpawnOffset;
        position = SnapToGround(position, player.transform.position.y);
        position = SnapToNavMesh(position);

        // InstantiatePrefab 而不是 Object.Instantiate：保留预制体链接，
        // 以后改 Boss01.prefab 时场景实例能跟着变
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (instance == null)
        {
            Debug.LogError($"[BossDeploy] 实例化 {BossPrefabPath} 失败");
            return false;
        }

        Undo.RegisterCreatedObjectUndo(instance, "Deploy Boss 01 Sandbox");
        instance.name = BossInstanceName;
        instance.transform.position = position;

        // 朝向玩家：Boss 背对玩家开局会先绕半圈，调试时容易误判成"不追人"
        Vector3 toPlayer = player.transform.position - position;
        toPlayer.y = 0f;
        if (toPlayer != Vector3.zero) instance.transform.rotation = Quaternion.LookRotation(toPlayer);

        WarnMissingComponents(instance);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();

        Debug.Log($"[BossDeploy] Boss 1 已部署：{BossInstanceName} @ {position}" +
                  $"（玩家出生点 {player.transform.position} 正前方 10m）。可在 Scene 视图里拖动调整；" +
                  "改完记得保存场景。");
        return true;
    }

    // ==================== 移除 ====================

    /// <summary>只移除场景实例，不删预制体（改坏了重新部署即可）</summary>
    private static bool TryRemoveBoss01()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject existing = FindBossInstance(scene);
        if (existing == null)
        {
            Debug.Log($"[BossDeploy] 场景里没有 {BossInstanceName}，无需移除");
            return true;
        }

        Undo.DestroyObjectImmediate(existing);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();

        Debug.Log($"[BossDeploy] 已移除 {BossInstanceName}（预制体 {BossPrefabPath} 保留）");
        return true;
    }

    // ==================== 预制体校验 ====================

    /// <summary>
    /// 校验 Boss01.prefab 是否已经具备 M1b 要求的全部件。
    /// 在 M1b 创建预制体后先跑这个，比进 Play 才发现缺组件省时间。
    /// </summary>
    private static bool ValidateBoss01Prefab()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (prefab == null)
        {
            Debug.LogError($"[BossDeploy] 找不到 {BossPrefabPath}（M1b 才创建）");
            return false;
        }

        bool ok = true;

        // 1) 必备组件
        foreach (Type type in RequiredComponents)
        {
            if (prefab.GetComponent(type) == null)
            {
                Debug.LogError($"[BossDeploy] {BossPrefabPath} 缺少组件 {type.Name}", prefab);
                ok = false;
            }
        }

        // 2) 配置 ID：Character / Enemy 两张表都按它取行，填错等于没配置
        CharacterConfigIdentity identity = prefab.GetComponent<CharacterConfigIdentity>();
        if (identity != null)
        {
            if (!identity.HasConfigId)
            {
                Debug.LogError($"[BossDeploy] {BossPrefabPath} 的 CharacterConfigIdentity 没有填配置 ID", prefab);
                ok = false;
            }
            else if (identity.ConfigId != "boss_01")
            {
                Debug.LogWarning($"[BossDeploy] 配置 ID 是「{identity.ConfigId}」，本阶段约定为 boss_01", prefab);
            }
        }

        // 3) Boss ID：与 BossPhase / BossAttack 的 boss_id 关联
        BossPhaseController phaseController = prefab.GetComponent<BossPhaseController>();
        if (phaseController != null && phaseController.BossId != "boss_01")
        {
            Debug.LogWarning($"[BossDeploy] BossPhaseController.bossId 是「{phaseController.BossId}」，本阶段约定为 boss_01", prefab);
        }

        // 4) 招式表：M1b 至少要挂 4 个 AttackData（横扫/竖劈/盾挥/强力斩）
        MeleeFighter fighter = prefab.GetComponent<MeleeFighter>();
        if (fighter != null)
        {
            int count = fighter.Attacks != null ? fighter.Attacks.Count : 0;
            if (count < 4)
            {
                Debug.LogWarning($"[BossDeploy] Boss 只挂了 {count} 个招式（首版要求 4 个 AttackData）", prefab);
            }

            for (int i = 0; i < count; i++)
            {
                AttackData move = fighter.Attacks[i];
                if (move == null || string.IsNullOrEmpty(move.AttackId))
                {
                    Debug.LogError($"[BossDeploy] 第 {i + 1} 个招式没有 attackId（读不到 Attack 表，伤害会为 0）", prefab);
                    ok = false;
                }
            }
        }

        // 5) Animator 控制器：状态名要在 Boss01.controller 的 Override Layer(1) 上存在
        Animator animator = prefab.GetComponent<Animator>();
        if (animator != null)
        {
            if (animator.runtimeAnimatorController == null)
            {
                Debug.LogError($"[BossDeploy] {BossPrefabPath} 的 Animator 没有控制器", prefab);
                ok = false;
            }
            else
            {
                Debug.Log("[BossDeploy] 请确认 Boss01.controller 的 Override Layer(1) 上有这些状态：" +
                          string.Join(" / ", RequiredAnimatorStates));
            }
        }

        // 6) 阶段表：表里没有行时 BossPhaseController 会静默什么都不做（空表是合法结果）
        try
        {
            var phases = DataRepository.GetBossPhases(phaseController != null ? phaseController.BossId : "boss_01");
            if (phases == null || phases.Count == 0)
            {
                Debug.LogWarning("[BossDeploy] BossPhase 表里还没有该 boss_id 的行，" +
                                 "阶段切换不会发生（M1a 约定两行：阈值 1.0 / 0.6）", prefab);
            }
            else
            {
                Debug.Log($"[BossDeploy] BossPhase 已配置 {phases.Count} 个阶段", prefab);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[BossDeploy] 读取 BossPhase 表失败（不影响预制体校验）：" + e.Message);
        }

        Debug.Log(ok
            ? $"[BossDeploy] {BossPrefabPath} 校验通过（警告项按 M1b 计划补）"
            : $"[BossDeploy] {BossPrefabPath} 校验未通过，先修上面标红的问题");
        return ok;
    }

    // ==================== 辅助 ====================

    /// <summary>按名字在场景根物体里找实例（GameObject.Find 找不到 inactive 对象）</summary>
    private static GameObject FindBossInstance(Scene scene)
    {
        if (!scene.IsValid()) return null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root != null && root.name == BossInstanceName) return root;
        }
        return null;
    }

    /// <summary>
    /// 从给定位置向下打一条射线落到地面上；打不到就退回玩家脚下高度。
    /// 关卡有高低差，直接沿用玩家 y 会让 Boss 悬空或埋进地里。
    /// </summary>
    private static Vector3 SnapToGround(Vector3 position, float fallbackY)
    {
        Vector3 rayStart = new Vector3(position.x, fallbackY + 3f, position.z);
        if (Physics.Raycast(rayStart, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
        {
            return new Vector3(position.x, hit.point.y, position.z);
        }

        return new Vector3(position.x, fallbackY, position.z);
    }

    /// <summary>
    /// 对齐到 NavMesh：Boss 靠 NavMeshAgent 追击，落点不在导航网格上会原地不动，
    /// 表现为"Boss 不追人"，很容易被误判成 AI 没接。
    /// </summary>
    private static Vector3 SnapToNavMesh(Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            return hit.position;
        }

        Debug.LogWarning("[BossDeploy] 目标点 3m 内没有 NavMesh，Boss 会站不住 —— 先烘焙 NavMesh 再部署");
        return position;
    }

    /// <summary>部署后立刻报缺失件：不阻断部署，但要让问题当帧就可见</summary>
    private static void WarnMissingComponents(GameObject instance)
    {
        foreach (Type type in RequiredComponents)
        {
            if (instance.GetComponent(type) == null)
            {
                Debug.LogWarning($"[BossDeploy] 场景实例缺少组件 {type.Name}（预制体本身不完整）", instance);
            }
        }
    }

    // ==================== 一次性自动执行 ====================

    /// <summary>存在一次性请求时自动创建 AttackData，避免手工 YAML 或依赖本机菜单点击</summary>
    [InitializeOnLoadMethod]
    private static void TryAutoCreateAttackAssets()
    {
        if (Application.isBatchMode) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string requestPath = Path.Combine(projectRoot, AttackAssetRequestRelativePath);
        if (!File.Exists(requestPath)) return;

        EditorApplication.delayCall += () =>
        {
            try
            {
                if (CreateBoss01AttackAssets()) File.Delete(requestPath);
            }
            catch (Exception e)
            {
                Debug.LogError("[BossDeploy] 自动创建 Boss AttackData 失败：" + e);
            }
        };
    }

    [InitializeOnLoadMethod]
    private static void TryAutoDeploy()
    {
        if (Application.isBatchMode) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string requestPath = Path.Combine(projectRoot, RequestRelativePath);
        if (!File.Exists(requestPath)) return;

        EditorApplication.delayCall += () =>
        {
            try
            {
                // 部署成功才删请求文件：场景没打开 / 预制体还没建时保留，下次重编译再试
                if (TryDeployBoss01()) File.Delete(requestPath);
            }
            catch (Exception e)
            {
                Debug.LogError("[BossDeploy] 自动部署失败：" + e);
            }
        };
    }
}
