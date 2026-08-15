using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ravars.Core.Stats;

namespace Ravars.Core.UI
{
    /// <summary>
    /// UI Window managing Stat Upgrades shop cards using Ravars Core UpgradeController & StatUpgradeSO assets.
    /// Supports single-level (Max Level = 1) and multi-level upgrades with price escalation curves.
    /// </summary>
    [AddComponentMenu("Ravars/UI/Stat Upgrade Shop UI")]
    public class StatUpgradeShopUI : MonoBehaviour
    {
        [System.Serializable]
        public struct UpgradeCardUI
        {
            public StatUpgradeSO UpgradeAsset;
            public TextMeshProUGUI TitleText;
            public TextMeshProUGUI LevelText;
            public TextMeshProUGUI DescriptionText;
            public TextMeshProUGUI CostText;
            public Button BuyButton;
        }

        [Header("References")]
        [SerializeField] private UpgradeController upgradeController;
        [SerializeField] private StatController statController;
        [SerializeField] private StatDefinition currencyStat;

        [Header("Shop Cards Setup")]
        [SerializeField] private List<UpgradeCardUI> shopCards = new List<UpgradeCardUI>();

        private void OnEnable()
        {
            if (upgradeController == null)
            {
                upgradeController = UpgradeController.Instance;
            }
            if (statController == null)
            {
                statController = StatController.Instance;
            }

            if (upgradeController != null)
            {
                upgradeController.OnUpgradePurchased += HandleUpgradePurchased;
            }
            if (statController != null)
            {
                statController.OnAnyStatChanged += HandleStatChanged;
            }
            RefreshAllCards();
        }

        private void OnDisable()
        {
            if (upgradeController != null)
            {
                upgradeController.OnUpgradePurchased -= HandleUpgradePurchased;
            }
            if (statController != null)
            {
                statController.OnAnyStatChanged -= HandleStatChanged;
            }
        }

        private void HandleStatChanged(StatDefinition stat, double oldValue, double newValue)
        {
            if (stat == currencyStat)
            {
                RefreshAllCards();
            }
        }

        private void Start()
        {
            InitializeButtons();
            RefreshAllCards();
        }

        private void InitializeButtons()
        {
            for (int i = 0; i < shopCards.Count; i++)
            {
                int index = i;
                if (shopCards[i].BuyButton != null)
                {
                    shopCards[i].BuyButton.onClick.AddListener(() => OnBuyClicked(index));
                }
            }
        }

        private void OnBuyClicked(int index)
        {
            if (index < 0 || index >= shopCards.Count) return;

            UpgradeCardUI card = shopCards[index];
            if (card.UpgradeAsset == null || upgradeController == null || statController == null || currencyStat == null) return;

            double currentCurrency = statController.GetValue(currencyStat);

            if (upgradeController.TryPurchaseUpgrade(card.UpgradeAsset, ref currentCurrency))
            {
                statController.SetBaseValue(currencyStat, currentCurrency);
                RefreshCard(index);
            }
        }

        private void HandleUpgradePurchased(StatUpgradeSO upgrade, int newLevel)
        {
            RefreshAllCards();
        }

        public void RefreshAllCards()
        {
            for (int i = 0; i < shopCards.Count; i++)
            {
                RefreshCard(i);
            }
        }

        private void RefreshCard(int index)
        {
            if (index < 0 || index >= shopCards.Count) return;

            UpgradeCardUI card = shopCards[index];
            if (card.UpgradeAsset == null) return;

            int currentLevel = upgradeController != null ? upgradeController.GetUpgradeLevel(card.UpgradeAsset) : 0;
            bool isMax = upgradeController != null && upgradeController.IsMaxLevel(card.UpgradeAsset);
            double currentCost = card.UpgradeAsset.CalculateCostForLevel(currentLevel);
            double currentCurrency = (statController != null && currencyStat != null) ? statController.GetValue(currencyStat) : 0.0;

            if (card.TitleText != null) card.TitleText.text = card.UpgradeAsset.UpgradeName;

            if (card.LevelText != null)
            {
                if (card.UpgradeAsset.IsSingleLevel)
                {
                    card.LevelText.text = isMax ? "UNLOCKED" : "LOCKED";
                }
                else
                {
                    card.LevelText.text = $"Lvl {currentLevel} / {card.UpgradeAsset.MaxLevel}";
                }
            }

            if (card.DescriptionText != null) card.DescriptionText.text = card.UpgradeAsset.Description;

            if (card.CostText != null)
            {
                card.CostText.text = isMax ? "MAX" : $"${currentCost:F0}";
            }

            if (card.BuyButton != null)
            {
                bool canAfford = currentCurrency >= currentCost && !isMax;
                card.BuyButton.interactable = canAfford;
            }
        }
    }
}
