using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Ravars.Core.Stats;

namespace Ravars.Core.Editor.Stats
{
    [CustomEditor(typeof(StatController))]
    public class StatControllerEditor : UnityEditor.Editor
    {
        private string _searchQuery = "";
        private readonly Dictionary<string, bool> _foldouts = new Dictionary<string, bool>();

        // Debug modifier inputs per stat
        private readonly Dictionary<string, double> _debugValues = new Dictionary<string, double>();
        private readonly Dictionary<string, StatModifierType> _debugTypes = new Dictionary<string, StatModifierType>();
        private readonly Dictionary<string, string> _debugDescriptions = new Dictionary<string, string>();
        
        // Keep track of debug modifiers added via the inspector so we can remove them
        private readonly Dictionary<string, List<StatModifier>> _addedDebugModifiers = new Dictionary<string, List<StatModifier>>();

        public override void OnInspectorGUI()
        {
            var controller = (StatController)target;

            // Draw default stats array (always editable in inspector)
            serializedObject.Update();
            SerializedProperty defaultStatsProperty = serializedObject.FindProperty("defaultStats");
            
            EditorGUILayout.LabelField("Configured Stats", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(defaultStatsProperty, true);
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10);

            // Draw Play Mode debugger
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to inspect active calculated stats and debug modifiers in real-time.", MessageType.Info);
                return;
            }

            DrawPlayModeDebugger(controller);
        }

        private void DrawPlayModeDebugger(StatController controller)
        {
            EditorGUILayout.BeginVertical("box");
            
            // Header and controls
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Play Mode Stat Debugger", EditorStyles.boldLabel);
            if (GUILayout.Button("Clear All Modifiers", GUILayout.Width(130)))
            {
                controller.ClearAllModifiers();
                _addedDebugModifiers.Clear();
            }
            EditorGUILayout.EndHorizontal();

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

            // List of Active Stats
            var stats = controller.ActiveStats;
            int drawnStats = 0;

            foreach (var stat in stats)
            {
                var definition = stat.Definition;
                string statId = definition.Id;
                string displayName = definition.DisplayName;

                // Filter by search query
                if (!string.IsNullOrEmpty(_searchQuery))
                {
                    bool matchDisplayName = displayName.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool matchId = statId.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!matchDisplayName && !matchId)
                    {
                        continue;
                    }
                }

                drawnStats++;
                DrawStatInspectorRow(controller, stat);
            }

            if (drawnStats == 0)
            {
                EditorGUILayout.HelpBox(string.IsNullOrEmpty(_searchQuery) 
                    ? "No active stats initialized on this controller." 
                    : "No stats match the search query.", MessageType.None);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawStatInspectorRow(StatController controller, Stat stat)
        {
            var definition = stat.Definition;
            string statId = definition.Id;
            
            // Generate clean styling
            string foldoutKey = statId;
            if (!_foldouts.TryGetValue(foldoutKey, out bool isExpanded))
            {
                isExpanded = false;
            }

            GUIStyle statHeaderStyle = new GUIStyle(EditorStyles.foldoutHeader)
            {
                fontStyle = FontStyle.Bold
            };

            // Draw header bar for stat: [Foldout] DisplayName (Id) -> Value (Base: X)
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            
            EditorGUILayout.BeginHorizontal();
            
            bool newExpanded = EditorGUILayout.Foldout(isExpanded, $"{definition.DisplayName} ({statId})", true, statHeaderStyle);
            if (newExpanded != isExpanded)
            {
                _foldouts[foldoutKey] = newExpanded;
                isExpanded = newExpanded;
            }

            GUILayout.FlexibleSpace();
            
            // Format current and base values
            string valText = $"Value: {stat.Value:F2}";
            string baseText = $"(Base: {stat.BaseValue:F2})";
            
            // If base and value differ (i.e. has active modifiers), highlight it!
            GUIStyle valStyle = new GUIStyle(EditorStyles.label);
            if (Math.Abs(stat.Value - stat.BaseValue) > 0.001f)
            {
                valStyle.normal.textColor = new Color(0.12f, 0.73f, 0.23f); // Sleek green for modified values in playmode
                valStyle.fontStyle = FontStyle.Bold;
            }

            EditorGUILayout.LabelField(valText, valStyle, GUILayout.Width(110));
            EditorGUILayout.LabelField(baseText, EditorStyles.miniLabel, GUILayout.Width(90));

            EditorGUILayout.EndHorizontal();

            if (isExpanded)
            {
                DrawStatModifiersTable(controller, stat);
                DrawDebugModifierPanel(controller, stat);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawStatModifiersTable(StatController controller, Stat stat)
        {
            var modifiers = stat.Modifiers;

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Active Modifiers", EditorStyles.boldLabel);

            if (modifiers.Count == 0)
            {
                EditorGUILayout.LabelField("  None", EditorStyles.miniLabel);
                return;
            }

            // Headers
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Value", EditorStyles.miniBoldLabel, GUILayout.Width(70));
            EditorGUILayout.LabelField("Type", EditorStyles.miniBoldLabel, GUILayout.Width(100));
            EditorGUILayout.LabelField("Source", EditorStyles.miniBoldLabel, GUILayout.Width(120));
            EditorGUILayout.LabelField("Description", EditorStyles.miniBoldLabel);
            EditorGUILayout.LabelField("Action", EditorStyles.miniBoldLabel, GUILayout.Width(50));
            EditorGUILayout.EndHorizontal();

            // Rows
            for (int i = 0; i < modifiers.Count; i++)
            {
                var mod = modifiers[i];
                EditorGUILayout.BeginHorizontal();

                // Format Value based on type
                string valStr = "";
                switch (mod.Type)
                {
                    case StatModifierType.Flat:
                        valStr = (mod.Value >= 0 ? "+" : "") + mod.Value.ToString("F2");
                        break;
                    case StatModifierType.PercentAdd:
                        valStr = (mod.Value >= 0 ? "+" : "") + (mod.Value * 100.0).ToString("F1") + "%";
                        break;
                    case StatModifierType.PercentMult:
                        valStr = "x" + (1.0 + mod.Value).ToString("F2") + $" ({(mod.Value >= 0 ? "+" : "")}{(mod.Value * 100.0).ToString("F1")}%)";
                        break;
                }

                EditorGUILayout.LabelField(valStr, GUILayout.Width(70));
                EditorGUILayout.LabelField(mod.Type.ToString(), GUILayout.Width(100));
                
                string sourceStr = mod.Source != null ? mod.Source.ToString() : "None";
                EditorGUILayout.LabelField(sourceStr, EditorStyles.miniLabel, GUILayout.Width(120));
                EditorGUILayout.LabelField(mod.Description, EditorStyles.miniLabel);

                // Check if this is a debug modifier we can remove
                string statId = stat.Definition.Id;
                bool isDebugMod = _addedDebugModifiers.TryGetValue(statId, out var debugList) && debugList.Contains(mod);

                if (GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(50)))
                {
                    controller.RemoveModifier(stat.Definition, mod);
                    if (isDebugMod)
                    {
                        debugList.Remove(mod);
                    }
                    i--; // adjust loop index after removal
                }

                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawDebugModifierPanel(StatController controller, Stat stat)
        {
            string statId = stat.Definition.Id;

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Add Test Modifier", EditorStyles.miniBoldLabel);

            // Initialize debug input structures if not present
            if (!_debugValues.ContainsKey(statId)) _debugValues[statId] = 0;
            if (!_debugTypes.ContainsKey(statId)) _debugTypes[statId] = StatModifierType.Flat;
            if (!_debugDescriptions.ContainsKey(statId)) _debugDescriptions[statId] = "Debug Modifier";

            EditorGUILayout.BeginHorizontal();

            _debugValues[statId] = EditorGUILayout.DoubleField(_debugValues[statId], GUILayout.Width(60));
            _debugTypes[statId] = (StatModifierType)EditorGUILayout.EnumPopup(_debugTypes[statId], GUILayout.Width(100));
            _debugDescriptions[statId] = EditorGUILayout.TextField(_debugDescriptions[statId]);

            if (GUILayout.Button("Add", GUILayout.Width(50)))
            {
                // Source is set to "this" editor object to identify it as inspector-added debug modifier
                var mod = controller.AddModifier(
                    stat.Definition, 
                    _debugValues[statId], 
                    _debugTypes[statId], 
                    this, 
                    _debugDescriptions[statId]
                );

                if (mod != null)
                {
                    if (!_addedDebugModifiers.TryGetValue(statId, out var debugList))
                    {
                        debugList = new List<StatModifier>();
                        _addedDebugModifiers[statId] = debugList;
                    }
                    debugList.Add(mod);
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(5);
        }
    }
}
