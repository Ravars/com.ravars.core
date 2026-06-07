using System;
using System.Collections.Generic;

namespace Ravars.Core.Stats
{
    [Serializable]
    public class SerializableModifier
    {
        public string StatId;
        public double Value;
        public StatModifierType Type;
        public string Description;
    }

    [Serializable]
    public class StatControllerState
    {
        public Dictionary<string, double> BaseValueOverrides = new Dictionary<string, double>();
        public List<SerializableModifier> PersistentModifiers = new List<SerializableModifier>();
    }
}
