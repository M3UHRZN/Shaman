using UnityEngine;

/// <summary>
/// Item nadirlik seviyesi.
/// </summary>
public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic
}

/// <summary>
/// Item verilerini tutan ScriptableObject.
/// Her item türü için bir tane oluştur.
/// </summary>
[CreateAssetMenu(fileName = "NewItem", menuName = "Items/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("Temel Bilgiler")]
    public string itemName = "New Item";
    public Sprite icon;
    [TextArea(2, 4)] public string description;

    [Header("Nadirlik")]
    public ItemRarity rarity = ItemRarity.Common;

    [Header("Yığın Ayarları")]
    public bool isStackable = true;
    public int maxStack = 99;
}
