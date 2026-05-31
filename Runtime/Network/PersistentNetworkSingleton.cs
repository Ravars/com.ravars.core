#if RAVARS_NETCODE
using UnityEngine;
using Unity.Netcode;

namespace Ravars.Core.Network
{
    public abstract class PersistentNetworkSingleton<T> : NetworkBehaviour where T : PersistentNetworkSingleton<T>
    {
        public static T Instance {  get; private set; }
        public static bool InstanceExists => Instance != null;
        protected virtual void Awake()
        {
            if (InstanceExists)
            {
                Destroy(gameObject);
                return;
            }
            Instance = (T)this;
            DontDestroyOnLoad(gameObject);
        }

        public override void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            base.OnDestroy();
        }
    }
}
#endif
