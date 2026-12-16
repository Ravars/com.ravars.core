using UnityEditor;
using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Ravars.Core.UI;
namespace Ravars.Core.Editor
{
    public class UIFrameworkDashboard : EditorWindow
    {
        private List<Type> _viewTypes = new List<Type>();
        private Vector2 _scrollPos;

        [MenuItem("Ravars/UI Dashboard")]
        public static void ShowWindow()
        {
            GetWindow<UIFrameworkDashboard>("UI Dashboard");
        }

        private void OnEnable()
        {
            RefreshList();
        }

        private void RefreshList()
        {
            // Find all types inheriting from UIView that have the UIWindowAttribute
            _viewTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(s => s.GetTypes())
                .Where(p => typeof(UIView).IsAssignableFrom(p) && !p.IsAbstract && p.GetCustomAttribute<UIWindowAttribute>() != null)
                .OrderBy(p => p.Name)
                .ToList();
        }

        private void OnGUI()
        {
            EditorGUILayout.BeginVertical(EditorStyles.inspectorFullWidthMargins);
            
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Ravars UI Framework", EditorStyles.boldLabel);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Refresh List", GUILayout.Height(30)))
            {
                RefreshList();
            }

            if (GUILayout.Button("Setup Framework", GUILayout.Height(30)))
            {
                SetupFrameworkInScene();
            }

            GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
            if (GUILayout.Button("Clear UI", GUILayout.Height(30)))
            {
                ClearSceneUI();
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            foreach (var type in _viewTypes)
            {
                var attr = type.GetCustomAttribute<UIWindowAttribute>();
                
                EditorGUILayout.BeginVertical("box");
                
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"{type.Name}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField($"[{attr.Layer}]", EditorStyles.miniLabel, GUILayout.Width(80));
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.LabelField($"Path: {attr.PrefabPath}", EditorStyles.miniLabel);

                GameObject prefab = Resources.Load<GameObject>(attr.PrefabPath);
                bool prefabExists = prefab != null;

                EditorGUILayout.BeginHorizontal();
                
                if (prefabExists)
                {
                    if (GUILayout.Button("Find Prefab", GUILayout.Width(100)))
                    {
                        PingPrefab(attr.PrefabPath);
                    }

                    if (GUILayout.Button("Spawn in Scene"))
                    {
                        SpawnInScene(type, attr);
                    }
                }
                else
                {
                    GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
                    if (GUILayout.Button("Create Prefab", GUILayout.Height(24)))
                    {
                        CreatePrefabForView(type, attr);
                    }
                    GUI.backgroundColor = Color.white;
                }

                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space(5);
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void PingPrefab(string path)
        {
            // Resources.Load works with the name, but for Editor we need to find the asset
            GameObject prefab = Resources.Load<GameObject>(path);
            if (prefab != null)
            {
                EditorGUIUtility.PingObject(prefab);
            }
            else
            {
                Debug.LogError($"Could not find prefab at Resources/{path}");
            }
        }

        private void SpawnInScene(Type type, UIWindowAttribute attr)
        {
            GameObject prefab = Resources.Load<GameObject>(attr.PrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"Could not find prefab at Resources/{attr.PrefabPath}");
                return;
            }

            // Try to find UIManager to place in correct layer
            UIManager uiManager = FindFirstObjectByType<UIManager>();
            Transform container = null;

            if (uiManager != null)
            {
                // Accessing the private field layerContainers via reflection or just looking for children
                // Since this is a dashboard, let's look for a child with the layer name
                container = uiManager.transform.GetComponentsInChildren<Transform>()
                    .FirstOrDefault(t => t.name.Contains(attr.Layer.ToString()));
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, container);
            instance.name = $"PREVIEW_{type.Name}";
            
            // Focus on it
            Selection.activeGameObject = instance;
            Undo.RegisterCreatedObjectUndo(instance, $"Spawn {type.Name}");
        }

        private void CreatePrefabForView(Type type, UIWindowAttribute attr)
        {
            // 1. Create a temporary GameObject with the component in the scene
            GameObject tempGo = new GameObject(type.Name, typeof(RectTransform), type);
            var rootRect = tempGo.GetComponent<RectTransform>();
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
                rootRect.pivot = new Vector2(0.5f, 0.5f);
            }
            
            // 2. Call AssembleRuntimeUI on the component to build the UI structure
            var method = type.GetMethod("AssembleRuntimeUI", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (method != null)
            {
                var component = tempGo.GetComponent(type);
                try
                {
                    method.Invoke(component, null);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error assembling UI for {type.Name}: {ex.Message}");
                }
            }

            // 3. Ensure the folder exists in the project
            string resourcesRoot = Path.Combine(Application.dataPath, "Resources");
            string relativeDir = Path.GetDirectoryName(attr.PrefabPath);
            string fullDir = string.IsNullOrEmpty(relativeDir) ? resourcesRoot : Path.Combine(resourcesRoot, relativeDir);
            
            if (!Directory.Exists(fullDir))
            {
                Directory.CreateDirectory(fullDir);
                AssetDatabase.Refresh();
            }

            string relativePrefabPath = $"Assets/Resources/{attr.PrefabPath}.prefab";
            
            // 4. Save as a prefab asset
            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(tempGo, relativePrefabPath);
            
            // 5. Clean up temporary GameObject
            DestroyImmediate(tempGo);
            
            if (prefabAsset != null)
            {
                Debug.Log($"Successfully created and saved prefab for {type.Name} at {relativePrefabPath}!");
                AssetDatabase.Refresh();
            }
            else
            {
                Debug.LogError($"Failed to save prefab asset at {relativePrefabPath}");
            }
        }

        private void ClearSceneUI()
        {
            UIManager uiManager = FindFirstObjectByType<UIManager>();
            if (uiManager == null)
            {
                Debug.LogWarning("UIManager not found in scene. Cannot clear layers.");
                return;
            }

            int count = 0;
            // First try to use the serialized array if it has data
            SerializedObject so = new SerializedObject(uiManager);
            SerializedProperty sp = so.FindProperty("layerContainers");
            
            if (sp != null && sp.arraySize > 0)
            {
                for (int i = 0; i < sp.arraySize; i++)
                {
                    Transform container = sp.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                    if (container != null)
                    {
                        for (int j = container.childCount - 1; j >= 0; j--)
                        {
                            Undo.DestroyObjectImmediate(container.GetChild(j).gameObject);
                            count++;
                        }
                    }
                }
            }
            else
            {
                // Fallback to name-based search if array is empty
                foreach (string layerName in Enum.GetNames(typeof(UILayer)))
                {
                    Transform container = uiManager.transform.Find(layerName);
                    if (container != null)
                    {
                        for (int i = container.childCount - 1; i >= 0; i--)
                        {
                            Undo.DestroyObjectImmediate(container.GetChild(i).gameObject);
                            count++;
                        }
                    }
                }
            }

            Debug.Log($"Cleared {count} UI elements from layers.");
        }

        private void SetupFrameworkInScene()
        {
            // 1. Find or Create UIManager
            UIManager uiManager = FindFirstObjectByType<UIManager>();
            if (uiManager == null)
            {
                GameObject go = new GameObject("UIManager", typeof(UIManager));
                uiManager = go.GetComponent<UIManager>();
                Undo.RegisterCreatedObjectUndo(go, "Create UIManager");
            }

            // 2. Setup Root Components
            SetupRootCanvas(uiManager.gameObject);

            // 3. Setup Layers
            string[] layerNames = Enum.GetNames(typeof(UILayer));
            int[] sortingOrders = { -100, 0, 100, 200, 500 };
            Transform[] containers = new Transform[layerNames.Length];

            for (int i = 0; i < layerNames.Length; i++)
            {
                string layerName = layerNames[i];
                Transform container = uiManager.transform.Find(layerName);
                
                if (container == null)
                {
                    GameObject layerGo = new GameObject(layerName);
                    layerGo.transform.SetParent(uiManager.transform);
                    container = layerGo.transform;
                    Undo.RegisterCreatedObjectUndo(layerGo, $"Create Layer {layerName}");
                }

                SetupSubCanvas(container.gameObject, sortingOrders[i]);
                containers[i] = container;
            }

            // 4. Assign to UIManager private field via SerializedObject
            SerializedObject so = new SerializedObject(uiManager);
            so.Update();
            SerializedProperty sp = so.FindProperty("layerContainers");
            
            if (sp != null)
            {
                sp.ClearArray();
                sp.arraySize = containers.Length;
                for (int i = 0; i < containers.Length; i++)
                {
                    sp.GetArrayElementAtIndex(i).objectReferenceValue = containers[i];
                }
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(uiManager);
                Debug.Log("UI Framework Setup Complete: Assigned " + containers.Length + " layers.");
            }
            else
            {
                Debug.LogError("Could not find 'layerContainers' property in UIManager. Check if the field name matches.");
                
                // Fallback: Try setting it via reflection if SerializedObject fails
                var field = typeof(UIManager).GetField("layerContainers", BindingFlags.NonPublic | BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(uiManager, containers);
                    EditorUtility.SetDirty(uiManager);
                    Debug.Log("UI Framework Setup Complete: Assigned layers via Reflection fallback.");
                }
                else
                {
                    Debug.LogError("Reflection fallback also failed to find 'layerContainers'.");
                }
            }
        }

        private void SetupRootCanvas(GameObject go)
        {
            Canvas canvas = GetOrAddComponent<Canvas>(go);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            UnityEngine.UI.CanvasScaler scaler = GetOrAddComponent<UnityEngine.UI.CanvasScaler>(go);
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GetOrAddComponent<UnityEngine.UI.GraphicRaycaster>(go);
        }

        private void SetupSubCanvas(GameObject go, int sortingOrder)
        {
            Canvas canvas = GetOrAddComponent<Canvas>(go);
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;

            GetOrAddComponent<UnityEngine.UI.GraphicRaycaster>(go);

            // Ensure it expands to fill root
            RectTransform rect = go.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.sizeDelta = Vector2.zero;
                rect.anchoredPosition = Vector2.zero;
            }
        }

        private T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            if (component == null)
            {
                component = Undo.AddComponent<T>(go);
            }
            return component;
        }
    }
}
