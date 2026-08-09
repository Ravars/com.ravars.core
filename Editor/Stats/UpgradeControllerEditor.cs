using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Ravars.Core.Stats;

namespace Ravars.Core.Editor.Stats
{
    [CustomEditor(typeof(UpgradeController))]
    public class UpgradeControllerEditor : UnityEditor.Editor
    {
        private string _searchQuery = "";
        private readonly Dictionary<string, bool> _foldouts = new Dictionary<string, bool>();

        // Debug inputs per upgrade
        private readonly Dictionary<string, int> _debugLevels = new Dictionary<string, int>();

        public override void OnInspectorGUI()
        {
            var controller = (UpgradeController)target;

            // Draw default fields (statController and registeredUpgrades)
            serializedObject.Update();
            SerializedProperty statControllerProp = serializedObject.FindProperty("statController");
            SerializedProperty registeredUpgradesProp = serializedObject.FindProperty("registeredUpgrades");

            EditorGUILayout.PropertyField(statControllerProp);
            EditorGUILayout.PropertyField(registeredUpgradesProp, true);
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10);

            // Draw Play Mode debugger
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to inspect active upgrade levels, view scaling costs, and debug purchase mechanics in real-time.", MessageType.Info);
                return;
            }

            DrawPlayModeDebugger(controller);
        }

        private void DrawPlayModeDebugger(UpgradeController controller)
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("Play Mode Upgrade Debugger", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // Search Bar
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Search", GUILayout.Width(50));
            _searchQuery = EditorGUILayout.TextField(_searchQuery);
            if (GUILayout.Button("Clear", GUILayout.Width(50)))
            {
                _searchQuery = "";
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(5);

            int drawnUpgrades = 0;
            foreach (var upgrade in controller.RegisteredUpgrades)
            {
                if (upgrade == null) continue;

                string upgradeId = upgrade.Id;
                string upgradeName = upgrade.UpgradeName;

                // Filter by search query
                if (!string.IsNullOrEmpty(_searchQuery))
                {
                    bool matchName = upgradeName.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool matchId = upgradeId.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!matchName && !matchId)
                    {
                        continue;
                    }
                }

                drawnUpgrades++;
                DrawUpgradeInspectorRow(controller, upgrade);
            }

            if (drawnUpgrades == 0)
            {
                EditorGUILayout.HelpBox(string.IsNullOrEmpty(_searchQuery)
                    ? "No upgrades registered on this controller."
                    : "No upgrades match the search query.", MessageType.None);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawUpgradeInspectorRow(UpgradeController controller, StatUpgradeSO upgrade)
        {
            string upgradeId = upgrade.Id;
            int currentLevel = controller.GetUpgradeLevel(upgrade);
            bool isMax = controller.IsMaxLevel(upgrade);
            double nextCost = controller.GetCurrentCost(upgrade);

            if (!_foldouts.TryGetValue(upgradeId, out bool isExpanded))
            {
                isExpanded = false;
            }

            GUIStyle headerStyle = new GUIStyle(EditorStyles.foldoutHeader)
            {
                fontStyle = FontStyle.Bold
            };

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();

            bool newExpanded = EditorGUILayout.Foldout(isExpanded, $"{upgrade.UpgradeName} ({upgradeId})", true, headerStyle);
            if (newExpanded != isExpanded)
            {
                _foldouts[upgradeId] = newExpanded;
                isExpanded = newExpanded;
            }

            GUILayout.FlexibleSpace();

            // Format Level and Cost
            string lvlText = $"Lvl: {currentLevel} / {upgrade.MaxLevel}";
            string costText = isMax ? "MAX" : $"Cost: ${nextCost:F2}";

            GUIStyle levelStyle = new GUIStyle(EditorStyles.label);
            if (currentLevel > 0)
            {
                levelStyle.normal.textColor = new Color(0.12f, 0.73f, 0.23f); // Sleek green
                levelStyle.fontStyle = FontStyle.Bold;
            }

            EditorGUILayout.LabelField(lvlText, levelStyle, GUILayout.Width(110));
            EditorGUILayout.LabelField(costText, EditorStyles.miniLabel, GUILayout.Width(100));

            EditorGUILayout.EndHorizontal();

            if (isExpanded)
            {
                EditorGUILayout.Space(5);
                
                // Show metadata details
                EditorGUILayout.LabelField($"Description: {upgrade.Description}", EditorStyles.miniLabel);
                if (upgrade.TargetStat != null)
                {
                    EditorGUILayout.LabelField($"Target Stat: {upgrade.TargetStat.DisplayName} ({upgrade.TargetStat.Id})", EditorStyles.miniLabel);
                    string modifierDetail = "";
                    switch (upgrade.ModifierType)
                    {
                        case StatModifierType.Flat:
                            modifierDetail = $"+{upgrade.ModifierValuePerLevel:F2} flat per level";
                            break;
                        case StatModifierType.PercentAdd:
                            modifierDetail = $"+{(upgrade.ModifierValuePerLevel * 100):F1}% per level";
                            break;
                        case StatModifierType.PercentMult:
                            modifierDetail = $"*{1 + upgrade.ModifierValuePerLevel:F2} multiplier compound per level";
                            break;
                    }
                    EditorGUILayout.LabelField($"Modifier Effect: {modifierDetail}", EditorStyles.miniLabel);
                }
                
                EditorGUILayout.Space(5);

                // Control panel for debugging
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("Debug Level:", EditorStyles.boldLabel, GUILayout.Width(90));

                if (!_debugLevels.TryGetValue(upgradeId, out int targetLvl))
                {
                    targetLvl = currentLevel;
                }

                targetLvl = EditorGUILayout.IntField(targetLvl, GUILayout.Width(50));
                _debugLevels[upgradeId] = targetLvl;

                if (GUILayout.Button("Set", GUILayout.Width(40)))
                {
                    controller.SetUpgradeLevel(upgrade, targetLvl);
                    _debugLevels[upgradeId] = controller.GetUpgradeLevel(upgrade);
                }

                GUILayout.Space(10);

                if (GUILayout.Button("-1", GUILayout.Width(35)))
                {
                    controller.SetUpgradeLevel(upgrade, currentLevel - 1);
                    _debugLevels[upgradeId] = controller.GetUpgradeLevel(upgrade);
                }

                if (GUILayout.Button("+1", GUILayout.Width(35)))
                {
                    controller.SetUpgradeLevel(upgrade, currentLevel + 1);
                    _debugLevels[upgradeId] = controller.GetUpgradeLevel(upgrade);
                }

                GUILayout.EndHorizontal();
                EditorGUILayout.Space(5);
            }

            EditorGUILayout.EndVertical();
        }
    }
}
