using System;
using UnityEngine;

[Serializable]
public class ShopListing
{
    public ItemDefinition item;
    public int quantity = 1;
    public int ashPrice = 10;
    public bool unlimitedStock = true;
    public int stock = 1;

    public bool IsAvailable => item != null && quantity > 0 && ashPrice >= 0 && (unlimitedStock || stock > 0);

    public void OnValidate()
    {
        quantity = Mathf.Max(1, quantity);
        ashPrice = Mathf.Max(0, ashPrice);
        stock = Mathf.Max(0, stock);
    }
}
