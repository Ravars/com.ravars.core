using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ravars.Core.Stats
{
    public class Stat
    {
        private readonly List<StatModifier> _modifiers = new List<StatModifier>();
        private double _baseValue;
        private double _cachedValue;
        private bool _isDirty = true;

        public StatDefinition Definition { get; }

        public double BaseValue
        {
            get => _baseValue;
            set
            {
                if (_baseValue != value)
                {
                    double oldValue = Value;
                    _baseValue = value;
                    _isDirty = true;

                    double newValue = Value;
                    if (oldValue != newValue)
                    {
                        OnValueChanged?.Invoke(oldValue, newValue);
                    }
                }
            }
        }

        public double Value
        {
            get
            {
                if (_isDirty)
                {
                    _cachedValue = CalculateFinalValue();
                    _isDirty = false;
                }
                return _cachedValue;
            }
        }

        public IReadOnlyList<StatModifier> Modifiers => _modifiers;

        public event Action<double, double> OnValueChanged;

        public Stat(StatDefinition definition)
        {
            Definition = definition;
            _baseValue = definition.DefaultBaseValue;
        }

        public void AddModifier(StatModifier modifier)
        {
            if (modifier == null) return;

            double oldValue = Value;
            _modifiers.Add(modifier);
            _isDirty = true;

            double newValue = Value;
            if (oldValue != newValue)
            {
                OnValueChanged?.Invoke(oldValue, newValue);
            }
        }

        public bool RemoveModifier(StatModifier modifier)
        {
            if (modifier == null) return false;

            double oldValue = Value;
            if (_modifiers.Remove(modifier))
            {
                _isDirty = true;
                double newValue = Value;
                if (oldValue != newValue)
                {
                    OnValueChanged?.Invoke(oldValue, newValue);
                }
                return true;
            }
            return false;
        }

        public bool RemoveAllModifiersFromSource(object source)
        {
            if (source == null) return false;

            double oldValue = Value;
            bool removedAny = false;

            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (_modifiers[i].Source == source)
                {
                    _modifiers.RemoveAt(i);
                    removedAny = true;
                }
            }

            if (removedAny)
            {
                _isDirty = true;
                double newValue = Value;
                if (oldValue != newValue)
                {
                    OnValueChanged?.Invoke(oldValue, newValue);
                }
            }

            return removedAny;
        }

        public void ClearModifiers()
        {
            if (_modifiers.Count == 0) return;

            double oldValue = Value;
            _modifiers.Clear();
            _isDirty = true;

            double newValue = Value;
            if (oldValue != newValue)
            {
                OnValueChanged?.Invoke(oldValue, newValue);
            }
        }

        private double CalculateFinalValue()
        {
            double flatSum = 0;
            double percentAddSum = 0;
            double percentMultProduct = 1.0;

            for (int i = 0; i < _modifiers.Count; i++)
            {
                var mod = _modifiers[i];
                switch (mod.Type)
                {
                    case StatModifierType.Flat:
                        flatSum += mod.Value;
                        break;
                    case StatModifierType.PercentAdd:
                        percentAddSum += mod.Value;
                        break;
                    case StatModifierType.PercentMult:
                        percentMultProduct *= (1.0 + mod.Value);
                        break;
                }
            }

            // Formula: Final = (Base + FlatSum + (Base * PercentAddSum)) * PercentMultProduct
            double preMultiplier = _baseValue + flatSum + (_baseValue * percentAddSum);
            return preMultiplier * percentMultProduct;
        }
    }
}
