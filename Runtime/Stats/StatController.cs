using System;
using System.Collections.Generic;
using UnityEngine;
using Ravars.Core.Utils;

namespace Ravars.Core.Stats
{
    [AddComponentMenu("Ravars/Stats/Stat Controller")]
    public class StatController : Singleton<StatController>
    {
        [SerializeField] private List<StatDefinition> defaultStats = new List<StatDefinition>();

        private readonly Dictionary<StatDefinition, Stat> _stats = new Dictionary<StatDefinition, Stat>();
        
        // Lookup cache by ID for serialization
        private readonly Dictionary<string, StatDefinition> _definitionsById = new Dictionary<string, StatDefinition>();

        public event Action<StatDefinition, double, double> OnAnyStatChanged;

        public IEnumerable<Stat> ActiveStats => _stats.Values;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;

            InitializeStats();
        }

        private void InitializeStats()
        {
            foreach (var definition in defaultStats)
            {
                if (definition != null)
                {
                    GetOrCreateStat(definition);
                }
            }
        }

        private Stat GetOrCreateStat(StatDefinition definition)
        {
            if (definition == null) return null;

            if (!_stats.TryGetValue(definition, out var stat))
            {
                stat = new Stat(definition);
                _stats[definition] = stat;
                _definitionsById[definition.Id] = definition;
                stat.OnValueChanged += (oldVal, newVal) => OnStatValueChanged(definition, oldVal, newVal);
            }
            return stat;
        }

        private void OnStatValueChanged(StatDefinition definition, double oldValue, double newValue)
        {
            OnAnyStatChanged?.Invoke(definition, oldValue, newValue);
        }

        public double GetValue(StatDefinition definition)
        {
            var stat = GetOrCreateStat(definition);
            return stat != null ? stat.Value : 0;
        }

        public Stat GetStat(StatDefinition definition)
        {
            return GetOrCreateStat(definition);
        }

        public void SetBaseValue(StatDefinition definition, double value)
        {
            var stat = GetOrCreateStat(definition);
            if (stat != null)
            {
                stat.BaseValue = value;
            }
        }

        public StatModifier AddModifier(StatDefinition definition, double value, StatModifierType type, object source = null, string description = "")
        {
            var stat = GetOrCreateStat(definition);
            if (stat == null) return null;

            var modifier = new StatModifier(value, type, source, description);
            stat.AddModifier(modifier);
            return modifier;
        }

        public void AddModifier(StatDefinition definition, StatModifier modifier)
        {
            var stat = GetOrCreateStat(definition);
            if (stat != null && modifier != null)
            {
                stat.AddModifier(modifier);
            }
        }

        public bool RemoveModifier(StatDefinition definition, StatModifier modifier)
        {
            var stat = GetOrCreateStat(definition);
            return stat != null && stat.RemoveModifier(modifier);
        }

        public void RemoveAllModifiersFromSource(object source)
        {
            if (source == null) return;

            foreach (var stat in _stats.Values)
            {
                stat.RemoveAllModifiersFromSource(source);
            }
        }

        public void ClearAllModifiers()
        {
            foreach (var stat in _stats.Values)
            {
                stat.ClearModifiers();
            }
        }

        public StatControllerState SaveState()
        {
            var state = new StatControllerState();

            foreach (var kvp in _stats)
            {
                var definition = kvp.Key;
                var stat = kvp.Value;

                // Save base value if it differs from the default defined in the ScriptableObject
                if (stat.BaseValue != definition.DefaultBaseValue)
                {
                    state.BaseValueOverrides[definition.Id] = stat.BaseValue;
                }

                // Save persistent modifiers (only those with null source, considered permanent/un-sourced)
                foreach (var mod in stat.Modifiers)
                {
                    if (mod.Source == null)
                    {
                        state.PersistentModifiers.Add(new SerializableModifier
                        {
                            StatId = definition.Id,
                            Value = mod.Value,
                            Type = mod.Type,
                            Description = mod.Description
                        });
                    }
                }
            }

            return state;
        }

        public void LoadState(StatControllerState state)
        {
            if (state == null) return;

            // Clear active non-sourced modifiers first
            foreach (var stat in _stats.Values)
            {
                stat.RemoveAllModifiersFromSource(null);
            }

            // Restore base value overrides
            foreach (var kvp in state.BaseValueOverrides)
            {
                var definition = FindDefinitionById(kvp.Key);
                if (definition != null)
                {
                    SetBaseValue(definition, kvp.Value);
                }
            }

            // Restore persistent modifiers
            foreach (var serializableMod in state.PersistentModifiers)
            {
                var definition = FindDefinitionById(serializableMod.StatId);
                if (definition != null)
                {
                    AddModifier(definition, serializableMod.Value, serializableMod.Type, null, serializableMod.Description);
                }
            }
        }

        private StatDefinition FindDefinitionById(string id)
        {
            if (_definitionsById.TryGetValue(id, out var definition))
            {
                return definition;
            }

            // Look through defaultStats configuration
            foreach (var def in defaultStats)
            {
                if (def != null && def.Id == id)
                {
                    _definitionsById[id] = def;
                    return def;
                }
            }

            // Fallback: search loaded objects in memory
            var loadedDefs = Resources.FindObjectsOfTypeAll<StatDefinition>();
            foreach (var def in loadedDefs)
            {
                if (def != null && def.Id == id)
                {
                    _definitionsById[id] = def;
                    return def;
                }
            }

            return null;
        }
    }
}
