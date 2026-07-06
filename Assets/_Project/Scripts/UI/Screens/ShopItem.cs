using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SurfAndSubmerge.Data.Iap;

namespace SurfAndSubmerge.UI.Screens
{
    /// <summary>
    /// One card in the shop: icon, name, description and a buy button carrying the localized
    /// price. Owned non-consumables read as "OWNED" with the button disabled.
    /// </summary>
    public sealed class ShopItem : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _price;
        [SerializeField] private Button _buyButton;
        [SerializeField] private GameObject _ownedCheck;

        [Header("Labels")]
        [SerializeField] private string _ownedLabel = "OWNED";

        private IapProduct _product;
        private Action<IapProduct> _onClicked;

        public IapProduct Product => _product;

        private void Awake()
        {
            if (_buyButton != null)
                _buyButton.onClick.AddListener(() => _onClicked?.Invoke(_product));
        }

        public void Bind(IapProduct product, Action<IapProduct> onClicked)
        {
            _product = product;
            _onClicked = onClicked;

            if (_icon != null)
            {
                _icon.sprite = product.Icon;
                _icon.enabled = product.Icon != null;
            }

            if (_name != null)
                _name.text = product.DisplayName;

            if (_description != null)
                _description.text = product.Description;
        }

        public void Refresh(string price, bool owned)
        {
            if (_price != null)
                _price.text = owned ? _ownedLabel : price;

            if (_buyButton != null)
                _buyButton.interactable = !owned;

            if (_ownedCheck != null)
                _ownedCheck.SetActive(owned);
        }
    }
}
