using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Ravars.Core.Utils;

namespace Ravars.Core.UI
{
    public class UIManager : PersistentSingleton<UIManager>
    {
        [SerializeField] private Transform[] layerContainers; // Map to UILayer enum indices

        private readonly Dictionary<Type, UIView> _activeViews = new Dictionary<Type, UIView>();
        private readonly Dictionary<Type, UIView> _cachedViews = new Dictionary<Type, UIView>();
        private readonly Dictionary<UILayer, List<UIView>> _layers = new Dictionary<UILayer, List<UIView>>();

        protected override void Awake()
        {
            base.Awake();
            foreach (UILayer layer in Enum.GetValues(typeof(UILayer)))
            {
                _layers[layer] = new List<UIView>();
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public T Open<T>() where T : UIView
        {
            Type type = typeof(T);

            if (_activeViews.TryGetValue(type, out UIView existingView))
            {
                if (existingView != null)
                {
                    BringToFront(existingView);
                    return (T)existingView;
                }
                _activeViews.Remove(type);
            }

            UIWindowAttribute attribute = type.GetCustomAttribute<UIWindowAttribute>();
            if (attribute == null)
            {
                Debug.LogError($"View {type.Name} is missing UIWindowAttribute!");
                return null;
            }

            if (_cachedViews.TryGetValue(type, out UIView cachedView))
            {
                _cachedViews.Remove(type);
                if (cachedView != null)
                {
                    _activeViews[type] = cachedView;
                    ProcessLayerLogic(cachedView, attribute.Layer);
                    cachedView.Show();
                    return (T)cachedView;
                }
            }

            GameObject prefab = Resources.Load<GameObject>(attribute.PrefabPath);
            Transform container = GetContainer(attribute.Layer);
            GameObject go;
            T view;

            if (prefab != null)
            {
                go = Instantiate(prefab, container);
                view = go.GetComponent<T>();
            }
            else
            {
                Debug.LogWarning($"Prefab not found at {attribute.PrefabPath} for {type.Name}. Attempting dynamic fallback construction.");
                go = new GameObject(type.Name, typeof(RectTransform), type);
                go.transform.SetParent(container, false);
                
                // Ensure it expands to fill container by default
                RectTransform rect = go.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                }
                
                view = go.GetComponent<T>();
            }

            _activeViews[type] = view;
            ProcessLayerLogic(view, attribute.Layer);
            
            view.Initialize();
            view.Show();
            
            return view;
        }

        public void Close<T>() where T : UIView
        {
            Type type = typeof(T);
            if (_activeViews.TryGetValue(type, out UIView view))
            {
                UIWindowAttribute attribute = type.GetCustomAttribute<UIWindowAttribute>();
                
                view.Hide();
                _activeViews.Remove(type);
                _layers[attribute.Layer].Remove(view);

                if (attribute.DestroyOnClose)
                {
                    Destroy(view.gameObject);
                }
                else
                {
                    _cachedViews[type] = view;
                }

                // Handle layer restoration (e.g., if it was a Window with Swap)
                RestorePreviousInLayer(attribute.Layer);
            }
        }

        private void ProcessLayerLogic(UIView view, UILayer layer)
        {
            var layerList = _layers[layer];

            switch (layer)
            {
                case UILayer.Windows:
                    // Swap logic: Hide the previous one
                    if (layerList.Count > 0)
                    {
                        layerList[layerList.Count - 1].Hide();
                    }
                    break;
                
                case UILayer.Overlays:
                    // Additive logic: Just add on top
                    break;
            }

            layerList.Add(view);
            view.transform.SetAsLastSibling();
        }

        private void RestorePreviousInLayer(UILayer layer)
        {
            var layerList = _layers[layer];
            if (layerList.Count > 0)
            {
                UIView topView = layerList[layerList.Count - 1];
                if (!topView.gameObject.activeSelf)
                {
                    topView.Show();
                }
            }
        }

        private void BringToFront(UIView view)
        {
            UIWindowAttribute attribute = view.GetType().GetCustomAttribute<UIWindowAttribute>();
            var layerList = _layers[attribute.Layer];
            
            if (layerList.Contains(view))
            {
                layerList.Remove(view);
                ProcessLayerLogic(view, attribute.Layer);
            }
        }

        private Transform GetContainer(UILayer layer)
        {
            int index = (int)layer;
            if (layerContainers != null && index < layerContainers.Length && layerContainers[index] != null)
            {
                return layerContainers[index];
            }
            return transform;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        public bool IsOpen<T>() where T : UIView
        {
            return _activeViews.ContainsKey(typeof(T));
        }

        public T GetView<T>() where T : UIView
        {
            if (_activeViews.TryGetValue(typeof(T), out UIView view))
            {
                return (T)view;
            }
            return null;
        }

        public void CloseAll()
        {
            var viewsToClose = new List<UIView>(_activeViews.Values);

            foreach (var view in viewsToClose)
            {
                if (view != null)
                {
                    view.Hide();
                    Destroy(view.gameObject);
                }
            }

            foreach (var cachedView in _cachedViews.Values)
            {
                if (cachedView != null)
                {
                    Destroy(cachedView.gameObject);
                }
            }

            _activeViews.Clear();
            _cachedViews.Clear();

            foreach (var layerList in _layers.Values)
            {
                layerList.Clear();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                CloseAll();
            }
        }
    }
}
