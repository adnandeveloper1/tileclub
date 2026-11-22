using UnityEngine;

[CreateAssetMenu(menuName = "Shop/Item")]
public class ShopItemData : ScriptableObject
{
    public Sprite cardSprite;
    public string priceText;
    public string productId;
}