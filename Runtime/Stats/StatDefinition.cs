using UnityEngine;

namespace Ravars.Core.Stats
{
    [CreateAssetMenu(fileName = "NewStatDefinition", menuName = "Ravars/Stats/Stat Definition")]
    public class StatDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private double defaultBaseValue;
        [SerializeField, TextArea(3, 5)] private string description;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public double DefaultBaseValue => defaultBaseValue;
        public string Description => description;

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id))
            {
                id = name;
            }
        }

        public void Initialize(string id, string displayName, double defaultBaseValue, string description = "")
        {
            this.id = id;
            this.displayName = displayName;
            this.defaultBaseValue = defaultBaseValue;
            this.description = description;
        }
    }
}
