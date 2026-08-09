using System;
using UnityEngine;

namespace Ravars.Core.Stats
{
    /// <summary>
    /// ScriptableObject defining a Stat Upgrade for Ravars Core Stats Controller.
    /// Supports single-level upgrades (Max Level = 1) and multi-level scaling upgrades with price escalation curves.
    /// </summary>
    [CreateAssetMenu(fileName = "NewStatUpgrade", menuName = "Ravars/Stats/Stat Upgrade")]
    public class StatUpgradeSO : ScriptableObject
    {
        [Header("Upgrade Identity")]
        [SerializeField] private string id;
        [SerializeField] private string upgradeName;
        [TextArea(2, 4)]
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;

        [Header("Level Settings")]
        [Tooltip("Max upgrade level. Set to 1 for single-level / one-time purchases.")]
        [SerializeField] private int maxLevel = 1;

        [Header("Target Stat & Modifier")]
        [SerializeField] private StatDefinition targetStat;
        [SerializeField] private double modifierValuePerLevel = 1.0;
        [SerializeField] private StatModifierType modifierType = StatModifierType.Flat;

        [Header("Cost Escalation Math")]
        [SerializeField] private double baseCost = 10.0;
        [SerializeField] private double costMultiplier = 1.15;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string UpgradeName => upgradeName;
        public string Description => description;
        public Sprite Icon => icon;
        public int MaxLevel => Mathf.Max(1, maxLevel);
        public bool IsSingleLevel => maxLevel == 1;
        public StatDefinition TargetStat => targetStat;
        public double ModifierValuePerLevel => modifierValuePerLevel;
        public StatModifierType ModifierType => modifierType;
        public double BaseCost => baseCost;
        public double CostMultiplier => costMultiplier;

        public double CalculateCostForLevel(int currentLevel)
        {
            return baseCost * Math.Pow(costMultiplier, currentLevel);
        }

        public void Initialize(
            string id, 
            string upgradeName, 
            string description, 
            int maxLevel, 
            StatDefinition targetStat, 
            double modifierValuePerLevel, 
            StatModifierType modifierType, 
            double baseCost, 
            double costMultiplier)
        {
            this.id = id;
            this.upgradeName = upgradeName;
            this.description = description;
            this.maxLevel = maxLevel;
            this.targetStat = targetStat;
            this.modifierValuePerLevel = modifierValuePerLevel;
            this.modifierType = modifierType;
            this.baseCost = baseCost;
            this.costMultiplier = costMultiplier;
        }
    }
}
