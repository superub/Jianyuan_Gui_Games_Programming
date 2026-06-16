using System;
using UnityEngine;

[Serializable]
public class ShopBuybackListing
{
    public ItemDefinition item;
    public int quantity = 1;
    public int ashReward = 5;

    public bool IsAvailable => item != null && quantity > 0 && ashReward >= 0;

    public void OnValidate()
    {
        quantity = Mathf.Max(1, quantity);
        ashReward = Mathf.Max(0, ashReward);
    }
}
