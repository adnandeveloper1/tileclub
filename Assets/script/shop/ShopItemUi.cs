using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopItemUi : MonoBehaviour
{
    [SerializeField] Image cardImage;
    [SerializeField] TMP_Text priceText;
    [SerializeField] Button buyButton;

    public void Setup(ShopItemData data, Action<ShopItemData> onBuy)
    {
        cardImage.sprite = data.cardSprite;
        priceText.text = data.priceText;
        buyButton.onClick.RemoveAllListeners();
        buyButton.onClick.AddListener(() => onBuy(data));
    }
}