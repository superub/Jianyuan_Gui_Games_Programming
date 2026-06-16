using System;
using UnityEngine;

[Serializable]
public class CraftingIngredient
{
    public ItemDefinition item;
    public int quantity = 1;

    public bool IsValid => item != null && quantity > 0;

    public void OnValidate()
    {
        quantity = Mathf.Max(1, quantity);
    }
}
