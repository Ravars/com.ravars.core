using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Ravars.Core.Stats;

namespace Ravars.Core.Tests.Runtime
{
    public class StatControllerTests
    {
        private GameObject _host;
        private StatController _statController;
        private UpgradeController _upgradeController;
        private StatDefinition _strengthDef;
        private StatDefinition _speedDef;
        private StatUpgradeSO _strengthUpgrade;

        [SetUp]
        public void SetUp()
        {
            _strengthDef = ScriptableObject.CreateInstance<StatDefinition>();
            _strengthDef.Initialize("strength", "Strength", 10.0, "Physical might");

            _speedDef = ScriptableObject.CreateInstance<StatDefinition>();
            _speedDef.Initialize("speed", "Movement Speed", 100.0, "Movement speed");

            _strengthUpgrade = ScriptableObject.CreateInstance<StatUpgradeSO>();
            _strengthUpgrade.Initialize("strength_upgrade", "Mighty Might", "+5 flat strength per level", 5, _strengthDef, 5.0, StatModifierType.Flat, 10.0, 1.5);

            _host = new GameObject("TestStatsHost");
            _statController = _host.AddComponent<StatController>();
            _upgradeController = _host.AddComponent<UpgradeController>();
            _upgradeController.RegisterUpgrade(_strengthUpgrade);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_host != null) Object.Destroy(_host);
            if (_strengthDef != null) Object.Destroy(_strengthDef);
            if (_speedDef != null) Object.Destroy(_speedDef);
            if (_strengthUpgrade != null) Object.Destroy(_strengthUpgrade);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SaveAndLoadState_RestoresBaseOverridesAndPersistentModifiersOnly()
        {
            yield return null;

            _statController.GetStat(_strengthDef);
            _statController.GetStat(_speedDef);

            // Persistent modifier (source == null)
            _statController.AddModifier(_strengthDef, 5.0, StatModifierType.Flat, null, "Permanent Boost");
            // Transient modifier (source != null)
            _statController.AddModifier(_strengthDef, 10.0, StatModifierType.Flat, new object(), "Equipped Sword");
            // Base value override
            _statController.SetBaseValue(_speedDef, 120.0);

            Assert.AreEqual(25.0, _statController.GetValue(_strengthDef), 0.0001);

            StatControllerState saved = _statController.SaveState();
            Assert.IsTrue(saved.BaseValueOverrides.ContainsKey("speed"));
            Assert.IsFalse(saved.BaseValueOverrides.ContainsKey("strength"));
            Assert.AreEqual(1, saved.PersistentModifiers.Count);

            _statController.SetBaseValue(_speedDef, 100.0);
            _statController.ClearAllModifiers();

            _statController.LoadState(saved);

            Assert.AreEqual(15.0, _statController.GetValue(_strengthDef), 0.0001);
            Assert.AreEqual(120.0, _statController.GetValue(_speedDef), 0.0001);
        }

        [UnityTest]
        public IEnumerator UpgradeController_PurchaseClampingAndSaveLoad()
        {
            yield return null;

            double insufficient = 5.0;
            Assert.IsFalse(_upgradeController.TryPurchaseUpgrade(_strengthUpgrade, ref insufficient));
            Assert.AreEqual(5.0, insufficient, 0.0001);

            double currency = 12.0;
            Assert.IsTrue(_upgradeController.TryPurchaseUpgrade(_strengthUpgrade, ref currency));
            Assert.AreEqual(2.0, currency, 0.0001);
            Assert.AreEqual(1, _upgradeController.GetUpgradeLevel(_strengthUpgrade));
            Assert.AreEqual(15.0, _upgradeController.GetCurrentCost(_strengthUpgrade), 0.0001);
            Assert.AreEqual(15.0, _statController.GetValue(_strengthDef), 0.0001);

            // Clamping above MaxLevel (5)
            _upgradeController.SetUpgradeLevel(_strengthUpgrade, 10);
            Assert.AreEqual(5, _upgradeController.GetUpgradeLevel(_strengthUpgrade));
            Assert.IsTrue(_upgradeController.IsMaxLevel(_strengthUpgrade));
            Assert.AreEqual(35.0, _statController.GetValue(_strengthDef), 0.0001);

            // Save & restore upgrade levels
            var savedLevels = _upgradeController.SaveState();
            _upgradeController.SetUpgradeLevel(_strengthUpgrade, 0);
            Assert.AreEqual(10.0, _statController.GetValue(_strengthDef), 0.0001);

            _upgradeController.LoadState(savedLevels);
            Assert.AreEqual(5, _upgradeController.GetUpgradeLevel(_strengthUpgrade));
            Assert.AreEqual(35.0, _statController.GetValue(_strengthDef), 0.0001);
        }
    }
}
