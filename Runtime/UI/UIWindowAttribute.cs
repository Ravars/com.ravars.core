using System;

namespace Ravars.Core.UI
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public class UIWindowAttribute : Attribute
    {
        public readonly string PrefabPath;
        public readonly UILayer Layer;
        public readonly bool DestroyOnClose;

        public UIWindowAttribute(string prefabPath, UILayer layer = UILayer.Windows, bool destroyOnClose = false)
        {
            PrefabPath = prefabPath;
            Layer = layer;
            DestroyOnClose = destroyOnClose;
        }
    }
}
