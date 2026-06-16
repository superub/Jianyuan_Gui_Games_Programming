public interface IPlayerInteractable
{
    string InteractionPrompt { get; }
    bool CanInteract(PlayerInventory inventory);
    void Interact(PlayerInventory inventory);
}
