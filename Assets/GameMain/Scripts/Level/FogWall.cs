using UnityEngine;

/// <summary>单向 E 交互。临时封路由房间管理，永久清除才停用雾门。</summary>
public class FogWall : MonoBehaviour, IInteractable
{
    [SerializeField] private string fogWallId = "fog_01";
    public BossEncounterController Room { get; set; }
    public string FogWallId => fogWallId;
    public string InteractPrompt => "按 E 穿过雾门";
    public bool CanInteract => isActiveAndEnabled && (Room == null || Room.CanEnter);
    public Transform InteractAnchor => transform;
    public void Interact() => Enter();

    public void Enter()
    {
        if (CanInteract) GameEvents.RaiseFogWallEntered(fogWallId);
    }

    public void Clear()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        GameEvents.RaiseFogWallCleared(fogWallId);
    }
}
