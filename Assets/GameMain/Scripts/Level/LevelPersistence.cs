using UnityEngine;

/// <summary>单档关卡进度。正式场景按名称分区，重生位置以当前场景锚点为准。</summary>
public static class LevelPersistence
{
    // ——— key（改这里之前先想清楚：老存档会读不到）———
    // 与当前单档货币共用 PlayerPrefs。同一键既是击败凭据，也记录实际发放数额。
    public static string BossKey(string level, string bossId) => $"Level/slot_0/{level}/boss/{bossId}";
    public static int BossReward(string key) => PlayerPrefs.GetInt(key, 0);

    public static bool TryAwardBoss(string key, int amount)
    {
        if (amount <= 0 || BossReward(key) > 0) return false;
        PlayerPrefs.SetInt(key, amount);
        // Earn 将余额与领取凭据一起 Save，随后才广播余额变化。
        CurrencyManager.Instance.Earn(amount);
        return true;
    }

    // 沙盒保留原键，正式关卡不读取沙盒的坐标、门和奖励。
    public static string SceneName => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
    public static string Prefix => SceneName == "TestScene" ? "" : $"Level/slot_0/{SceneName}/";
    public static int RouteFlags
    {
        get => PlayerPrefs.GetInt(Prefix + "route", 0);
        set
        {
            PlayerPrefs.SetInt(Prefix + "route", value);
            PlayerPrefs.Save();
        }
    }

    private static string BonfireLitPrefix => Prefix + "BonfireLit_";
    private static string CheckpointBonfireIdKey => Prefix + "Checkpoint_BonfireId";
    private static string CheckpointPosXKey => Prefix + "Checkpoint_PosX";
    private static string CheckpointPosYKey => Prefix + "Checkpoint_PosY";
    private static string CheckpointPosZKey => Prefix + "Checkpoint_PosZ";
    private static string CheckpointYawKey => Prefix + "Checkpoint_Yaw";

    /// <summary>这个篝火点亮过没有（第一次点燃后才为 true）</summary>
    public static bool IsBonfireLit(string bonfireId)
    {
        if (string.IsNullOrEmpty(bonfireId)) return false;
        return PlayerPrefs.GetInt(BonfireLitPrefix + bonfireId, 0) == 1;
    }

    /// <summary>记下「这个篝火点亮过」。休息不改变这个标记。</summary>
    public static void MarkBonfireLit(string bonfireId)
    {
        if (string.IsNullOrEmpty(bonfireId)) return;

        PlayerPrefs.SetInt(BonfireLitPrefix + bonfireId, 1);
        PlayerPrefs.Save();
    }

    /// <summary>存重生点（点篝火那一刻的落点与朝向）</summary>
    public static void SaveCheckpoint(string bonfireId, Vector3 position, Quaternion rotation)
    {
        if (string.IsNullOrEmpty(bonfireId)) return;

        PlayerPrefs.SetString(CheckpointBonfireIdKey, bonfireId);
        PlayerPrefs.SetFloat(CheckpointPosXKey, position.x);
        PlayerPrefs.SetFloat(CheckpointPosYKey, position.y);
        PlayerPrefs.SetFloat(CheckpointPosZKey, position.z);
        PlayerPrefs.SetFloat(CheckpointYawKey, rotation.eulerAngles.y);
        PlayerPrefs.Save();
    }

    /// <summary>读重生点；没有存档时返回 false</summary>
    public static bool TryLoadCheckpoint(out string bonfireId, out Vector3 position, out Quaternion rotation)
    {
        bonfireId = PlayerPrefs.GetString(CheckpointBonfireIdKey, string.Empty);
        if (string.IsNullOrEmpty(bonfireId))
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            return false;
        }

        if (SceneName == "Level01")
        {
            foreach (var fire in Object.FindObjectsOfType<Bonfire>())
            {
                if (fire.BonfireId != bonfireId || !IsBonfireLit(bonfireId)) continue;
                position = fire.RespawnPosition;
                rotation = fire.RespawnRotation;
                return true;
            }
            position = Vector3.zero;
            rotation = Quaternion.identity;
            return false;
        }

        position = new Vector3(
            PlayerPrefs.GetFloat(CheckpointPosXKey, 0f),
            PlayerPrefs.GetFloat(CheckpointPosYKey, 0f),
            PlayerPrefs.GetFloat(CheckpointPosZKey, 0f));

        // 只回填 yaw：篝火是直立摆放，pitch/roll 没有意义
        rotation = Quaternion.Euler(0f, PlayerPrefs.GetFloat(CheckpointYawKey, 0f), 0f);
        return true;
    }

    /// <summary>
    /// 清掉 Phase 4 的全部关卡存档（篝火点亮 + 重生点）。
    /// 测试用：想从「什么都没点亮」的状态重新验一遍时，用 Editor 菜单
    /// `ACDemo/Level/Clear Phase 4 Save`，或任何脚本里调这里。
    /// </summary>
    public static void ClearAll()
    {
        PlayerPrefs.DeleteKey(BossKey(SceneName, "boss_01"));
        PlayerPrefs.DeleteKey(Prefix + "route");
        foreach (string id in new[] { "bonfire_01", "fire_a", "fire_b", "fire_c" })
            PlayerPrefs.DeleteKey(BonfireLitPrefix + id);
        PlayerPrefs.DeleteKey(CheckpointBonfireIdKey);
        PlayerPrefs.DeleteKey(CheckpointPosXKey);
        PlayerPrefs.DeleteKey(CheckpointPosYKey);
        PlayerPrefs.DeleteKey(CheckpointPosZKey);
        PlayerPrefs.DeleteKey(CheckpointYawKey);
        PlayerPrefs.Save();

        Debug.Log("[LevelPersistence] Phase 4 关卡存档已清除（篝火点亮 / 重生点）");
    }
}