using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

namespace Ravars.Core.Editor
{
    [CreateAssetMenu(fileName = "PlayToolConfig", menuName = "Ravars/Core/Play Tool Config")]
    public class PlayToolConfig : ScriptableObject
    {
        [Header("Paths")]
        public string scenesDirectory = "Assets/Game/_Scenes";
        public SceneAsset mainMenuScene;
        
        [Header("Play Modes")]
        public List<SceneAsset> additiveScenes = new List<SceneAsset>();

        public string GetMainMenuPath() => AssetDatabase.GetAssetPath(mainMenuScene);
        
        public string[] GetAdditiveScenePaths()
        {
            if (additiveScenes == null) return new string[0];
            return additiveScenes
                .Where(s => s != null)
                .Select(s => AssetDatabase.GetAssetPath(s))
                .ToArray();
        }
    }
}
