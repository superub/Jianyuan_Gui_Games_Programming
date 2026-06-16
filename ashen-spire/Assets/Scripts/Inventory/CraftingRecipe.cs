using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Ashen Spire/Inventory/Crafting Recipe")]
public class CraftingRecipe : ScriptableObject
{
    public string recipeId = "new_recipe";
    public string displayName = "New Recipe";
    public CraftingIngredient[] ingredients;
    public ItemDefinition outputItem;
    public int outputQuantity = 1;

    private void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(recipeId))
        {
            recipeId = name;
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            displayName = name;
        }

        outputQuantity = Mathf.Max(1, outputQuantity);

        if (ingredients == null)
        {
            return;
        }

        foreach (CraftingIngredient ingredient in ingredients)
        {
            ingredient?.OnValidate();
        }
    }

    public bool CanCraft(PlayerInventory inventory)
    {
        if (inventory == null || outputItem == null || ingredients == null)
        {
            return false;
        }

        foreach (CraftingIngredient ingredient in ingredients)
        {
            if (ingredient == null || !ingredient.IsValid || inventory.GetItemCount(ingredient.item.itemId) < ingredient.quantity)
            {
                return false;
            }
        }

        return true;
    }

    public bool Craft(PlayerInventory inventory)
    {
        if (!CanCraft(inventory))
        {
            return false;
        }

        foreach (CraftingIngredient ingredient in ingredients)
        {
            inventory.RemoveItem(ingredient.item.itemId, ingredient.quantity);
        }

        return inventory.AddItem(outputItem, outputQuantity);
    }
}
