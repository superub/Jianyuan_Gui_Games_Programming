using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CraftingStationInteractable : MonoBehaviour, IPlayerInteractable
{
    public string stationName = "Forge";
    public string interactionVerb = "Craft";
    public CraftingRecipe[] recipes;

    public string InteractionPrompt => $"{interactionVerb} at {stationName}";

    private void Reset()
    {
        Collider2D stationCollider = GetComponent<Collider2D>();
        stationCollider.isTrigger = true;
    }

    public bool CanInteract(PlayerInventory inventory)
    {
        return GetFirstCraftableRecipe(inventory) != null;
    }

    public void Interact(PlayerInventory inventory)
    {
        CraftingRecipe recipe = GetFirstCraftableRecipe(inventory);
        recipe?.Craft(inventory);
    }

    private CraftingRecipe GetFirstCraftableRecipe(PlayerInventory inventory)
    {
        if (inventory == null || recipes == null)
        {
            return null;
        }

        foreach (CraftingRecipe recipe in recipes)
        {
            if (recipe != null && recipe.CanCraft(inventory))
            {
                return recipe;
            }
        }

        return null;
    }
}
