using UnityEngine;

public class ShopManager : MonoBehaviour
{
    [SerializeField] ShopItemUi cardPrefab;
    [SerializeField] Transform content;
    [SerializeField] ShopItemData[] items;

    void Start()
    {
        foreach (var item in items)
            Instantiate(cardPrefab, content).Setup(item, OnBuy);
    }

    void OnBuy(ShopItemData data)
    {
        Debug.Log("Buy clicked: " + data.productId);
    }
}