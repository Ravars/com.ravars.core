using System;

namespace Ravars.Core.Stats
{
    public class StatModifier
    {
        public double Value { get; }
        public StatModifierType Type { get; }
        public object Source { get; }
        public string Description { get; }

        public StatModifier(double value, StatModifierType type, object source = null, string description = "")
        {
            Value = value;
            Type = type;
            Source = source;
            Description = description;
        }
    }
}
