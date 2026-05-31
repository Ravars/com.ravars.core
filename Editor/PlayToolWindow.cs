using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using System.Linq;

namespace Ravars.Core.Editor
{
    public class PlayToolWindow : EditorWindow
    {
        private PlayToolConfig _config;
        private Vector2 _scrollPos;

        [MenuItem("Ravars/Play Tool")]
        public static void ShowWindow()
        {
            GetWindow<PlayToolWindow>("Play Tool");
        }

        private void OnEnable()
        {
            RefreshConfig();
        }

        private void RefreshConfig()
        {
            string[] guids = AssetDatabase.FindAssets("t:PlayToolConfig");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                _config = AssetDatabase.LoadAssetAtPath<PlayToolConfig>(path);
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.BeginVertical(EditorStyles.inspectorFullWidthMargins);
            
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Ravars Play Tool", EditorStyles.boldLabel);
            
            if (_config == null)
            {
                EditorGUILayout.HelpBox("No PlayToolConfig found in project. Create one via Assets > Create > Ravars > Core > Play Tool Config", MessageType.Warning);
                if (GUILayout.Button("Search Again")) RefreshConfig();
                EditorGUILayout.EndVertical();
                return;
            }

            EditorGUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.7f, 1f, 0.7f);
            if (GUILayout.Button("Play from Menu", GUILayout.Height(40)))
            {
                PlayFromMenu();
            }

            GUI.backgroundColor = new Color(0.7f, 0.7f, 1f);
            if (GUILayout.Button("Play Current Scene", GUILayout.Height(40)))
            {
                PlayCurrentScene();
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(15);
            EditorGUILayout.LabelField("Quick Load Scenes", EditorStyles.boldLabel);
            
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            
            string scenesPath = _config.scenesDirectory;
            if (Directory.Exists(Path.Combine(Application.dataPath, "..", scenesPath)))
            {
                string[] scenes = Directory.GetFiles(scenesPath, "*.unity", SearchOption.TopDirectoryOnly);
                
                foreach (string scenePath in scenes)
                {
                    string sceneName = Path.GetFileNameWithoutExtension(scenePath);
                    string assetPath = scenePath.Replace("\\", "/");
                    
                    EditorGUILayout.BeginHorizontal("box");
                    EditorGUILayout.LabelField(sceneName, GUILayout.Width(150));
                    
                    if (GUILayout.Button("Single"))
                    {
                        LoadScene(assetPath, OpenSceneMode.Single);
                    }
                    
                    if (GUILayout.Button("Additive"))
                    {
                        LoadScene(assetPath, OpenSceneMode.Additive);
                    }
                    
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                EditorGUILayout.HelpBox($"Scenes path not found: {scenesPath}", MessageType.Error);
            }
            
            EditorGUILayout.EndScrollView();
            
            EditorGUILayout.Space(10);
            if (GUILayout.Button("Select Config Asset"))
            {
                Selection.activeObject = _config;
            }
            
            EditorGUILayout.EndVertical();
        }

        private void PlayFromMenu()
        {
            string menuPath = _config.GetMainMenuPath();
            if (string.IsNullOrEmpty(menuPath))
            {
                Debug.LogError("Main Menu scene not set in PlayToolConfig.");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Selection.activeObject = null;
                EditorSceneManager.OpenScene(menuPath);
                EditorApplication.isPlaying = true;
            }
        }

        private void PlayCurrentScene()
        {
            string[] additivePaths = _config.GetAdditiveScenePaths();
            
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Selection.activeObject = null;
                
                foreach (string path in additivePaths)
                {
                    bool loaded = false;
                    for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                    {
                        if (EditorSceneManager.GetSceneAt(i).path == path)
                        {
                            loaded = true;
                            break;
                        }
                    }

                    if (!loaded)
                    {
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    }
                }
                
                EditorApplication.isPlaying = true;
            }
        }

        private void LoadScene(string path, OpenSceneMode mode)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Selection.activeObject = null;
                EditorSceneManager.OpenScene(path, mode);
            }
        }
    }
}
