using UnityEngine;

/// <summary>触发点独立于可隐藏的门扇和梯子，保证两个方向都可使用。</summary>
[RequireComponent(typeof(InteractableSensor))]
public sealed class RoutePoint : MonoBehaviour, IInteractable
{
    public enum Action { Seal, Golden, Cemetery, Plaza, West, Upper, Lower }
    [SerializeField] private LevelRoute route;
    [SerializeField] private Action kind;

    public Action Kind => kind;
    public string InteractPrompt => route.Prompt(this);
    public bool CanInteract => isActiveAndEnabled && InteractPrompt != null;
    public Transform InteractAnchor => transform;
    public void Interact() => route.Use(this);
}