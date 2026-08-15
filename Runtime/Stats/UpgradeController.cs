using System;
using System.Collections.Generic;
using UnityEngine;
using Ravars.Core.Utils;

namespace Ravars.Core.Stats
{
    /// <summary>
    /// Controller tracking active upgrade levels and applying dynamic StatModifiers to StatController.
    /// Integrates seamlessly with Ravars Core Stats Controller.
    /// </summary>
    [AddComponentMenu("Ravars/Stats/Upgrade Controller")]
    public class UpgradeController : Singleton<UpgradeController>
    {
        [SerializeField] private StatController statController;
        [SerializeField] private List<StatUpgradeSO> registeredUpgrades = new List<StatUpgradeSO>();

        private readonly Dictionary<string, int> _upgradeLevels = new Dictionary<string, int>();
        private readonly Dictionary<string, StatModifier> _appliedModifiers = new Dictionary<string, StatModifier>();

        public event Action<StatUpgradeSO, int> OnUpgradePurchased;
        public IEnumerable<StatUpgradeSO> RegisteredUpgrades => registeredUpgrades;

        public StatController CurrentStatController
        {
            get
            {
                if (statController == null)
                {
                    statController = GetComponent<StatController>();
                }
                if (statController == null)
                {
                    statController = StatController.Instance;
                }
                return statController;
            }
        }

        public void RegisterUpgrade(StatUpgradeSO upgrade)
        {
            if (upgrade == null) return;
            if (!registeredUpgrades.Contains(upgrade))
            {
                registeredUpgrades.Add(upgrade);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;

            if (statController == null)
            {
                statController = GetComponent<StatController>();
            }
            if (statController == null)
            {
                statController = StatController.Instance;
            }
        }

        public int GetUpgradeLevel(StatUpgradeSO upgrade)
        {
            if (upgrade == null) return 0;
            return _upgradeLevels.TryGetValue(upgrade.Id, out int level) ? level : 0;
        }

        public bool IsMaxLevel(StatUpgradeSO upgrade)
        {
            if (upgrade == null) return false;
            return GetUpgradeLevel(upgrade) >= upgrade.MaxLevel;
        }

        public double GetCurrentCost(StatUpgradeSO upgrade)
        {
            if (upgrade == null) return 0;
            int level = GetUpgradeLevel(upgrade);
            return upgrade.CalculateCostForLevel(level);
        }

        public bool CanPurchase(StatUpgradeSO upgrade, double availableCurrency)
        {
            if (upgrade == null) return false;
            if (IsMaxLevel(upgrade)) return false;
            return availableCurrency >= GetCurrentCost(upgrade);
        }

        public bool TryPurchaseUpgrade(StatUpgradeSO upgrade, ref double currency)
        {
            if (!CanPurchase(upgrade, currency)) return false;

            double cost = GetCurrentCost(upgrade);
            currency -= cost;

            int currentLevel = GetUpgradeLevel(upgrade);
            int newLevel = currentLevel + 1;
            _upgradeLevels[upgrade.Id] = newLevel;

            ApplyUpgradeModifier(upgrade, newLevel);
            OnUpgradePurchased?.Invoke(upgrade, newLevel);
            return true;
        }

        public void SetUpgradeLevel(StatUpgradeSO upgrade, int level)
        {
            if (upgrade == null) return;
            int clampedLevel = Mathf.Clamp(level, 0, upgrade.MaxLevel);
            _upgradeLevels[upgrade.Id] = clampedLevel;
            ApplyUpgradeModifier(upgrade, clampedLevel);
        }

        private void ApplyUpgradeModifier(StatUpgradeSO upgrade, int level)
        {
            var controller = CurrentStatController;
            if (controller == null || upgrade == null || upgrade.TargetStat == null) return;

            // Remove existing modifier for this upgrade if present
            if (_appliedModifiers.TryGetValue(upgrade.Id, out var existingMod))
            {
                controller.RemoveModifier(upgrade.TargetStat, existingMod);
                _appliedModifiers.Remove(upgrade.Id);
            }

            if (level <= 0) return;

            // Calculate total accumulated modifier value for current level
            double totalModValue = upgrade.ModifierValuePerLevel * level;
            StatModifier newMod = controller.AddModifier(
                upgrade.TargetStat,
                totalModValue,
                upgrade.ModifierType,
                this,
                $"Upgrade: {upgrade.UpgradeName} (Lvl {level})"
            );

            _appliedModifiers[upgrade.Id] = newMod;
        }

        public Dictionary<string, int> SaveState()
        {
            return new Dictionary<string, int>(_upgradeLevels);
        }

        public void LoadState(Dictionary<string, int> savedLevels)
        {
            if (savedLevels == null) return;

            var controller = CurrentStatController;
            // Remove all currently applied modifiers
            foreach (var kvp in _appliedModifiers)
            {
                StatUpgradeSO upgrade = registeredUpgrades.Find(u => u != null && u.Id == kvp.Key);
                if (upgrade != null && controller != null)
                {
                    controller.RemoveModifier(upgrade.TargetStat, kvp.Value);
                }
            }
            _appliedModifiers.Clear();
            _upgradeLevels.Clear();

            foreach (var kvp in savedLevels)
            {
                _upgradeLevels[kvp.Key] = kvp.Value;
                StatUpgradeSO upgrade = registeredUpgrades.Find(u => u != null && u.Id == kvp.Key);
                if (upgrade != null)
                {
                    ApplyUpgradeModifier(upgrade, kvp.Value);
                }
            }
        }
    }
}
