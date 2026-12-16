using System;
using System.Collections.Generic;
using UnityEngine;
using Ravars.Core.Stats;

namespace Ravars.Core.Samples.IncrementalGame
{
    public class IncrementalGameExample : MonoBehaviour
    {
        [Header("Simulation Settings")]
        [Tooltip("Multiplier for the game update speed. Adjust this to speed up money accumulation.")]
        [SerializeField] private float gameSpeedMultiplier = 1f;

        [Header("Initial Values")]
        [SerializeField] private double initialMoney = 0.0;
        [SerializeField] private double initialClickPower = 1.0;
        [SerializeField] private double initialAutoIncomeRate = 0.0;
        [SerializeField] private double initialCritChance = 0.05; // 5%
        [SerializeField] private double initialCritMult = 3.0;    // 3x

        [Header("Store Upgrades Configuration")]
        [SerializeField] private List<StatUpgradeSO> upgrades = new List<StatUpgradeSO>();

        // Stat Definitions
        private StatDefinition _moneyDef;
        private StatDefinition _clickPowerDef;
        private StatDefinition _autoIncomeRateDef;
        private StatDefinition _critChanceDef;
        private StatDefinition _critMultDef;

        // References
        private StatController _statController;
        private UpgradeController _upgradeController;

        // UI Feedback
        private string _clickFeedbackMessage = "Click the button to earn money!";
        private float _clickFeedbackTimer = 0f;
        private bool _isLastClickCrit = false;

        // Save/Load testing
        private StatControllerState _savedState;
        private Dictionary<string, int> _savedUpgradeLevels;
        private bool _hasSavedState = false;

        // GUI Style Cache
        private GUIStyle _panelStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _disabledButtonStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _moneyStyle;
        private GUIStyle _feedbackStyle;
        private GUIStyle _critFeedbackStyle;
        private GUIStyle _dividerStyle;

        private void Awake()
        {
            // 1. Setup Stat Controller reference or add one automatically
            _statController = GetComponent<StatController>();
            if (_statController == null)
            {
                _statController = gameObject.AddComponent<StatController>();
            }

            _upgradeController = GetComponent<UpgradeController>();
            if (_upgradeController == null)
            {
                _upgradeController = gameObject.AddComponent<UpgradeController>();
            }

            // 2. Programmatically create and initialize the 5 stat definitions
            _moneyDef = ScriptableObject.CreateInstance<StatDefinition>();
            _moneyDef.Initialize("money", "Total Money", initialMoney, "Current wealth of the player");

            _clickPowerDef = ScriptableObject.CreateInstance<StatDefinition>();
            _clickPowerDef.Initialize("click_power", "Click Power", initialClickPower, "Money gained per manual click");

            _autoIncomeRateDef = ScriptableObject.CreateInstance<StatDefinition>();
            _autoIncomeRateDef.Initialize("auto_income_rate", "Auto Income Rate", initialAutoIncomeRate, "Money gained per second");

            _critChanceDef = ScriptableObject.CreateInstance<StatDefinition>();
            _critChanceDef.Initialize("crit_chance", "Critical Click Chance", initialCritChance, "Chance for manual clicks to critically strike");

            _critMultDef = ScriptableObject.CreateInstance<StatDefinition>();
            _critMultDef.Initialize("crit_mult", "Critical Multiplier", initialCritMult, "Multiplier applied to critical clicks");

            // 3. Register definitions inside the StatController by querying them
            _statController.GetStat(_moneyDef);
            _statController.GetStat(_clickPowerDef);
            _statController.GetStat(_autoIncomeRateDef);
            _statController.GetStat(_critChanceDef);
            _statController.GetStat(_critMultDef);

            // 4. Initialize store upgrades if none are configured in the inspector
            if (upgrades == null || upgrades.Count == 0)
            {
                upgrades = new List<StatUpgradeSO>();

                var clickPowerUpgrade = ScriptableObject.CreateInstance<StatUpgradeSO>();
                clickPowerUpgrade.Initialize("click_power_upgrade", "Sharper Pointer", "Adds +1.0 flat to manual Click Power", 99, _clickPowerDef, 1.0, StatModifierType.Flat, 10.0, 1.15);
                upgrades.Add(clickPowerUpgrade);

                var autoClickerUpgrade = ScriptableObject.CreateInstance<StatUpgradeSO>();
                autoClickerUpgrade.Initialize("auto_clicker_upgrade", "Hire Auto-Clicker", "Adds +0.5 flat to Auto Income Rate", 99, _autoIncomeRateDef, 0.5, StatModifierType.Flat, 25.0, 1.15);
                upgrades.Add(autoClickerUpgrade);

                var synergyUpgrade = ScriptableObject.CreateInstance<StatUpgradeSO>();
                synergyUpgrade.Initialize("synergy_upgrade", "Efficiency Synergy", "Adds +20% (PercentAdd) to Auto Income Rate", 99, _autoIncomeRateDef, 0.20, StatModifierType.PercentAdd, 100.0, 1.25);
                upgrades.Add(synergyUpgrade);

                var cloverUpgrade = ScriptableObject.CreateInstance<StatUpgradeSO>();
                cloverUpgrade.Initialize("clover_upgrade", "Four-Leaf Clover", "Adds +5% (+0.05 flat) to Crit Chance", 99, _critChanceDef, 0.05, StatModifierType.Flat, 50.0, 1.20);
                upgrades.Add(cloverUpgrade);

                var hammerUpgrade = ScriptableObject.CreateInstance<StatUpgradeSO>();
                hammerUpgrade.Initialize("hammer_upgrade", "Golden Hammer", "Adds +1.0 flat to Critical Multiplier", 99, _critMultDef, 1.0, StatModifierType.Flat, 75.0, 1.18);
                upgrades.Add(hammerUpgrade);
            }

            // 5. Register all upgrades with the UpgradeController
            foreach (var upgrade in upgrades)
            {
                _upgradeController.RegisterUpgrade(upgrade);
            }
        }

        private void Update()
        {
            // 1. Accumulate auto income over time
            double autoRate = _statController.GetValue(_autoIncomeRateDef);
            if (autoRate > 0)
            {
                double incomeThisFrame = autoRate * gameSpeedMultiplier * Time.deltaTime;
                double currentMoney = _statController.GetValue(_moneyDef);
                _statController.SetBaseValue(_moneyDef, currentMoney + incomeThisFrame);
            }

            // 2. Handle feedback timer fade-out
            if (_clickFeedbackTimer > 0f)
            {
                _clickFeedbackTimer -= Time.deltaTime;
            }
        }

        public void PerformManualClick()
        {
            double clickPower = _statController.GetValue(_clickPowerDef);
            double critChance = _statController.GetValue(_critChanceDef);
            double critMult = _statController.GetValue(_critMultDef);

            double earned = clickPower;
            _isLastClickCrit = UnityEngine.Random.value <= critChance;

            if (_isLastClickCrit)
            {
                earned *= critMult;
                _clickFeedbackMessage = $"CRITICAL CLICK! +${earned:F2} ({critMult:F1}x)";
            }
            else
            {
                _clickFeedbackMessage = $"Click! +${earned:F2}";
            }

            double currentMoney = _statController.GetValue(_moneyDef);
            _statController.SetBaseValue(_moneyDef, currentMoney + earned);

            _clickFeedbackTimer = 1.2f; // Fade out over 1.2 seconds
        }

        public void BuyUpgrade(StatUpgradeSO upgrade)
        {
            double currentMoney = _statController.GetValue(_moneyDef);
            if (_upgradeController.TryPurchaseUpgrade(upgrade, ref currentMoney))
            {
                _statController.SetBaseValue(_moneyDef, currentMoney);
            }
        }

        // --- Save / Load & Reset Operations ---
        public void SaveGameInMemory()
        {
            _savedState = _statController.SaveState();
            _savedUpgradeLevels = _upgradeController.SaveState();
            _hasSavedState = true;
            Debug.Log("Incremental game state saved in-memory!");
        }

        public void LoadGameFromMemory()
        {
            if (!_hasSavedState) return;

            // 1. Load StatControllerState (clears non-sourced modifiers and overrides base values)
            _statController.LoadState(_savedState);

            // 2. Restore upgrade levels and their modifiers
            _upgradeController.LoadState(_savedUpgradeLevels);
            
            Debug.Log("Incremental game state loaded from memory!");
        }

        public void ResetGame()
        {
            // 1. Reset base values of stats
            _statController.SetBaseValue(_moneyDef, initialMoney);
            _statController.SetBaseValue(_clickPowerDef, initialClickPower);
            _statController.SetBaseValue(_autoIncomeRateDef, initialAutoIncomeRate);
            _statController.SetBaseValue(_critChanceDef, initialCritChance);
            _statController.SetBaseValue(_critMultDef, initialCritMult);

            // 2. Clear all active modifiers
            _statController.ClearAllModifiers();

            // 3. Reset upgrades count
            foreach (var upgrade in upgrades)
            {
                _upgradeController.SetUpgradeLevel(upgrade, 0);
            }

            _clickFeedbackMessage = "Game Reset completed.";
            _clickFeedbackTimer = 1.0f;
            _isLastClickCrit = false;
            Debug.Log("Incremental game reset!");
        }

        // --- GUI Drawing & Themes ---
        private Texture2D MakeTex(int width, int height, Color col)
        {
            Color[] pix = new Color[width * height];
            for (int i = 0; i < pix.Length; ++i)
            {
                pix[i] = col;
            }
            Texture2D result = new Texture2D(width, height);
            result.SetPixels(pix);
            result.Apply();
            return result;
        }

        private void InitStyles()
        {
            if (_panelStyle != null) return;

            // Colors representing a premium dark HSL themed palette
            Color panelColor = new Color(0.12f, 0.12f, 0.16f, 0.95f);      // Dark slate grey
            Color btnNormalColor = new Color(0.18f, 0.24f, 0.35f, 1f);     // Premium muted blue
            Color btnHoverColor = new Color(0.24f, 0.32f, 0.46f, 1f);      // Muted light blue
            Color btnActiveColor = new Color(0.12f, 0.16f, 0.24f, 1f);     // Dark navy blue
            Color btnDisabledColor = new Color(0.2f, 0.2f, 0.22f, 0.6f);   // Charcoal grey
            Color dividerColor = new Color(0.25f, 0.25f, 0.3f, 0.5f);

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = MakeTex(2, 2, panelColor);

            _headerStyle = new GUIStyle(GUI.skin.label);
            _headerStyle.fontSize = 20;
            _headerStyle.fontStyle = FontStyle.Bold;
            _headerStyle.alignment = TextAnchor.MiddleCenter;
            _headerStyle.normal.textColor = new Color(0.9f, 0.9f, 0.95f);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontSize = 14;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.normal.textColor = new Color(0.35f, 0.75f, 1f); // Vibrant light blue

            _moneyStyle = new GUIStyle(GUI.skin.label);
            _moneyStyle.fontSize = 26;
            _moneyStyle.fontStyle = FontStyle.Bold;
            _moneyStyle.normal.textColor = new Color(1f, 0.85f, 0.2f); // Golden amber

            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.fontSize = 13;
            _labelStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);

            _buttonStyle = new GUIStyle(GUI.skin.button);
            _buttonStyle.normal.background = MakeTex(2, 2, btnNormalColor);
            _buttonStyle.hover.background = MakeTex(2, 2, btnHoverColor);
            _buttonStyle.active.background = MakeTex(2, 2, btnActiveColor);
            _buttonStyle.normal.textColor = Color.white;
            _buttonStyle.hover.textColor = Color.white;
            _buttonStyle.active.textColor = Color.white;
            _buttonStyle.fontSize = 12;
            _buttonStyle.fontStyle = FontStyle.Bold;

            _disabledButtonStyle = new GUIStyle(GUI.skin.button);
            _disabledButtonStyle.normal.background = MakeTex(2, 2, btnDisabledColor);
            _disabledButtonStyle.normal.textColor = new Color(0.5f, 0.5f, 0.55f);
            _disabledButtonStyle.fontSize = 12;
            _disabledButtonStyle.fontStyle = FontStyle.Bold;

            _feedbackStyle = new GUIStyle(GUI.skin.label);
            _feedbackStyle.fontSize = 15;
            _feedbackStyle.alignment = TextAnchor.MiddleCenter;
            _feedbackStyle.normal.textColor = new Color(0.7f, 0.85f, 1f);

            _critFeedbackStyle = new GUIStyle(GUI.skin.label);
            _critFeedbackStyle.fontSize = 18;
            _critFeedbackStyle.fontStyle = FontStyle.Bold;
            _critFeedbackStyle.alignment = TextAnchor.MiddleCenter;
            _critFeedbackStyle.normal.textColor = new Color(1f, 0.3f, 0.3f); // Critical crimson red

            _dividerStyle = new GUIStyle();
            _dividerStyle.normal.background = MakeTex(2, 2, dividerColor);
        }

        private void OnGUI()
        {
            InitStyles();

            // Main container rect (Centered on screen)
            float width = 800f;
            float height = 700f;
            float x = (Screen.width - width) / 2f;
            float y = (Screen.height - height) / 2f;

            GUILayout.BeginArea(new Rect(x, y, width, height), _panelStyle);
            
            // --- Header ---
            GUILayout.Space(15);
            GUILayout.Label("RAVARS CORE - STATS SYSTEM DEMO", _headerStyle);
            GUILayout.Label("A fully custom tool-testing incremental game", new GUIStyle(_labelStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic });
            GUILayout.Space(10);
            
            // Horizontal divider
            GUILayout.Box(GUIContent.none, _dividerStyle, GUILayout.Height(2));
            GUILayout.Space(15);

            // --- Columns Layout ---
            GUILayout.BeginHorizontal();

            // Column 1: Stats & Info Panel (Width: 250px)
            GUILayout.BeginVertical(GUILayout.Width(250));
            GUILayout.Label("CHARACTER STATS", _titleStyle);
            GUILayout.Space(8);

            double moneyVal = _statController.GetValue(_moneyDef);
            double clickPowerVal = _statController.GetValue(_clickPowerDef);
            double autoIncomeVal = _statController.GetValue(_autoIncomeRateDef);
            double critChanceVal = _statController.GetValue(_critChanceDef);
            double critMultVal = _statController.GetValue(_critMultDef);

            GUILayout.Label($"Total Wealth:", _labelStyle);
            GUILayout.Label($"${moneyVal:F2}", _moneyStyle);
            GUILayout.Space(10);

            GUILayout.Label($"â€¢ Click Power: {clickPowerVal:F1}", _labelStyle);
            GUILayout.Label($"â€¢ Auto Income: {autoIncomeVal:F1}/sec", _labelStyle);
            GUILayout.Label($"â€¢ Crit Chance: {critChanceVal * 100.0:F0}%", _labelStyle);
            GUILayout.Label($"â€¢ Crit Multiplier: {critMultVal:F1}x", _labelStyle);
            
            GUILayout.Space(25);
            GUILayout.Label("SIMULATION SPEED", _titleStyle);
            GUILayout.Space(5);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Multiplier: {gameSpeedMultiplier:F1}x", _labelStyle, GUILayout.Width(130));
            gameSpeedMultiplier = GUILayout.HorizontalSlider(gameSpeedMultiplier, 0.1f, 10f, GUILayout.Width(100));
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();

            // Vertical divider
            GUILayout.Box(GUIContent.none, _dividerStyle, GUILayout.Width(2), GUILayout.ExpandHeight(true));
            GUILayout.Space(15);

            // Column 2: Clicker Panel (Width: 240px)
            GUILayout.BeginVertical(GUILayout.Width(240));
            GUILayout.Label("MANUAL GENERATOR", _titleStyle);
            GUILayout.Space(30);

            if (GUILayout.Button("CLICK ME!", _buttonStyle, GUILayout.Height(100)))
            {
                PerformManualClick();
            }

            GUILayout.Space(20);

            // Render clicking feedback with fade out micro-animation
            if (_clickFeedbackTimer > 0f)
            {
                float elapsed = 1.2f - _clickFeedbackTimer;
                float alpha = Mathf.Clamp01(1f - (elapsed / 1.2f));
                
                // Temporary apply transparency
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUILayout.Label(_clickFeedbackMessage, _isLastClickCrit ? _critFeedbackStyle : _feedbackStyle);
                GUI.color = Color.white;
            }
            else
            {
                GUILayout.Label("Click the button above to start earning!", _feedbackStyle);
            }

            GUILayout.EndVertical();

            // Vertical divider
            GUILayout.Box(GUIContent.none, _dividerStyle, GUILayout.Width(2), GUILayout.ExpandHeight(true));
            GUILayout.Space(15);

            // Column 3: Upgrade Shop (Width: 260px)
            GUILayout.BeginVertical(GUILayout.Width(260));
            GUILayout.Label("UPGRADE STORE (MODIFIERS)", _titleStyle);
            GUILayout.Space(8);

            // List Upgrades
            for (int i = 0; i < upgrades.Count; i++)
            {
                StatUpgradeSO upgrade = upgrades[i];
                int currentLevel = _upgradeController.GetUpgradeLevel(upgrade);
                bool isMax = _upgradeController.IsMaxLevel(upgrade);
                double cost = _upgradeController.GetCurrentCost(upgrade);
                bool canAfford = _upgradeController.CanPurchase(upgrade, moneyVal);

                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                GUILayout.Label($"<b>{upgrade.UpgradeName} (Lvl {currentLevel}/{upgrade.MaxLevel})</b>", _labelStyle);
                GUILayout.Label($"<size=10>{upgrade.Description}</size>", new GUIStyle(_labelStyle) { normal = { textColor = new Color(0.7f, 0.7f, 0.7f) } });
                
                string costText = isMax ? "MAX" : $"Cost: ${cost:F2}";
                Color costColor = isMax ? new Color(0.7f, 0.7f, 0.7f) : (canAfford ? new Color(0.2f, 1f, 0.2f) : new Color(1f, 0.2f, 0.2f));
                GUILayout.Label(costText, new GUIStyle(_labelStyle) { normal = { textColor = costColor } });
                GUILayout.EndVertical();

                // Buy button
                GUIStyle btnStyle = canAfford ? _buttonStyle : _disabledButtonStyle;
                if (GUILayout.Button(isMax ? "MAX" : "BUY", btnStyle, GUILayout.Width(50), GUILayout.Height(35)))
                {
                    if (canAfford)
                    {
                        BuyUpgrade(upgrade);
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(6);
            }

            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            // Horizontal divider
            GUILayout.Space(10);
            GUILayout.Box(GUIContent.none, _dividerStyle, GUILayout.Height(2));
            GUILayout.Space(10);

            // --- Footer (System Buttons) ---
            GUILayout.BeginHorizontal();
            
            if (GUILayout.Button("RESET GAME", _buttonStyle, GUILayout.Height(30)))
            {
                ResetGame();
            }

            GUILayout.Space(10);

            if (GUILayout.Button("SAVE STATE (IN-MEMORY)", _buttonStyle, GUILayout.Height(30)))
            {
                SaveGameInMemory();
            }

            GUILayout.Space(10);

            // Disable Load Button if no saved state
            GUIStyle loadBtnStyle = _hasSavedState ? _buttonStyle : _disabledButtonStyle;
            if (GUILayout.Button("LOAD STATE (IN-MEMORY)", loadBtnStyle, GUILayout.Height(30)))
            {
                if (_hasSavedState)
                {
                    LoadGameFromMemory();
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(10);

            GUILayout.EndArea();
        }
    }

}
