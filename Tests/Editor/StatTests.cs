using NUnit.Framework;
using UnityEngine;
using Ravars.Core.Stats;

namespace Ravars.Core.Tests.Editor
{
    public class StatTests
    {
        private StatDefinition _speedDef;

        [SetUp]
        public void SetUp()
        {
            _speedDef = ScriptableObject.CreateInstance<StatDefinition>();
            _speedDef.Initialize("speed", "Movement Speed", 100.0, "How fast the entity moves");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_speedDef);
        }

        [Test]
        public void InitialValue_MatchesDefinitionDefaultBaseValue()
        {
            var stat = new Stat(_speedDef);

            Assert.AreEqual(100.0, stat.BaseValue);
            Assert.AreEqual(100.0, stat.Value);
        }

        [Test]
        public void Modifiers_CalculateFlatPercentAddAndCompoundingPercentMult()
        {
            var stat = new Stat(_speedDef);

            var flat = new StatModifier(10.0, StatModifierType.Flat);
            var percentAdd = new StatModifier(0.20, StatModifierType.PercentAdd);
            var percentMult1 = new StatModifier(0.10, StatModifierType.PercentMult);
            var percentMult2 = new StatModifier(0.10, StatModifierType.PercentMult);

            stat.AddModifier(flat);
            Assert.AreEqual(110.0, stat.Value, 0.0001);

            stat.AddModifier(percentAdd);
            // Base (100) + Flat (10) + PercentAdd (100 * 0.20 = 20) = 130
            Assert.AreEqual(130.0, stat.Value, 0.0001);

            stat.AddModifier(percentMult1);
            // 130 * 1.10 = 143
            Assert.AreEqual(143.0, stat.Value, 0.0001);

            stat.AddModifier(percentMult2);
            // 143 * 1.10 = 157.3
            Assert.AreEqual(157.3, stat.Value, 0.0001);

            stat.RemoveModifier(flat);
            stat.RemoveModifier(percentAdd);
            stat.RemoveModifier(percentMult1);
            stat.RemoveModifier(percentMult2);

            Assert.AreEqual(100.0, stat.Value, 0.0001);
        }

        [Test]
        public void Events_FireOnlyWhenFinalValueChanges()
        {
            var stat = new Stat(_speedDef);
            int eventCount = 0;
            double lastOld = 0;
            double lastNew = 0;

            stat.OnValueChanged += (oldVal, newVal) =>
            {
                eventCount++;
                lastOld = oldVal;
                lastNew = newVal;
            };

            stat.BaseValue = 120.0;
            Assert.AreEqual(1, eventCount);
            Assert.AreEqual(100.0, lastOld, 0.0001);
            Assert.AreEqual(120.0, lastNew, 0.0001);

            // Setting the same base value should not fire
            stat.BaseValue = 120.0;
            Assert.AreEqual(1, eventCount);

            // Adding a zero modifier should not fire
            stat.AddModifier(new StatModifier(0.0, StatModifierType.Flat));
            Assert.AreEqual(1, eventCount);

            // Adding a non-zero modifier should fire
            stat.AddModifier(new StatModifier(5.0, StatModifierType.Flat));
            Assert.AreEqual(2, eventCount);
            Assert.AreEqual(120.0, lastOld, 0.0001);
            Assert.AreEqual(125.0, lastNew, 0.0001);
        }

        [Test]
        public void RemoveAllModifiersFromSource_RemovesOnlyMatchingSource()
        {
            var stat = new Stat(_speedDef);
            object weapon = new object();
            object buff = new object();

            stat.AddModifier(new StatModifier(10.0, StatModifierType.Flat, weapon));
            stat.AddModifier(new StatModifier(0.50, StatModifierType.PercentAdd, weapon));
            stat.AddModifier(new StatModifier(5.0, StatModifierType.Flat, buff));

            // 100 + 10 + 5 + (100 * 0.5) = 165
            Assert.AreEqual(165.0, stat.Value, 0.0001);

            stat.RemoveAllModifiersFromSource(weapon);

            // 100 + 5 = 105
            Assert.AreEqual(105.0, stat.Value, 0.0001);
        }

        [Test]
        public void StatUpgradeSO_CalculatesExponentialCost()
        {
            var upgrade = ScriptableObject.CreateInstance<StatUpgradeSO>();
            try
            {
                upgrade.Initialize("speed_up", "Speed Up", "Boosts speed", 5, _speedDef, 5.0, StatModifierType.Flat, 10.0, 1.5);

                Assert.AreEqual(10.0, upgrade.CalculateCostForLevel(0), 0.0001);
                Assert.AreEqual(15.0, upgrade.CalculateCostForLevel(1), 0.0001);
                Assert.AreEqual(22.5, upgrade.CalculateCostForLevel(2), 0.0001);
            }
            finally
            {
                Object.DestroyImmediate(upgrade);
            }
        }
    }
}
