using UnityEngine;

public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic
}

[CreateAssetMenu(menuName = "Items/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public Sprite icon;
    [TextArea(2, 5)] public string description;
    public ItemRarity rarity = ItemRarity.Common;
    public bool isStackable = true;
    public int maxStack = 99;
}
