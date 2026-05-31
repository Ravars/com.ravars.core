using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Ravars.Core.Utils;

namespace Ravars.Core.Save
{
    public enum SaveFormat
    {
        Json,
        Binary
    }

    public class SaveManager<T> : PersistentSingleton<SaveManager<T>> where T : class, ISaveData, new()
    {
        [SerializeField] private SaveFormat defaultFormat = SaveFormat.Json;
        [SerializeField] private string saveFolderName = "Saves";

        public SaveFormat DefaultFormat
        {
            get => defaultFormat;
            set => defaultFormat = value;
        }

        public string SaveFolderName
        {
            get => saveFolderName;
            set => saveFolderName = value;
        }

        public T Data { get; private set; }

        private readonly SaveMigrationRegistry _migrationRegistry = new SaveMigrationRegistry();

        protected override void Awake()
        {
            base.Awake();
            RegisterMigrations(_migrationRegistry);
            CreateNewData();
        }

        public void CreateNewData()
        {
            Data = new T();
        }

        protected virtual void RegisterMigrations(SaveMigrationRegistry registry)
        {
            // Subclasses override this to register migrations
        }

        public string GetSaveDirectory()
        {
            return Path.Combine(Application.persistentDataPath, SaveFolderName);
        }

        public string GetSaveFilePath(string slotName)
        {
            return Path.Combine(GetSaveDirectory(), $"{slotName}.sav");
        }

        public bool SaveExists(string slotName)
        {
            return File.Exists(GetSaveFilePath(slotName));
        }

        public void DeleteSave(string slotName)
        {
            string path = GetSaveFilePath(slotName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public void Save(string slotName, SaveFormat? format = null)
        {
            SaveFormat selectedFormat = format ?? DefaultFormat;
            string dir = GetSaveDirectory();
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string path = GetSaveFilePath(slotName);
            
            // Generate a JObject first so we can serialize consistently
            JObject jsonObject = JObject.FromObject(Data);

            if (selectedFormat == SaveFormat.Json)
            {
                string jsonString = jsonObject.ToString(Formatting.Indented);
                File.WriteAllText(path, jsonString, Encoding.UTF8);
            }
            else if (selectedFormat == SaveFormat.Binary)
            {
                string jsonString = jsonObject.ToString(Formatting.None);
                byte[] rawBytes = Encoding.UTF8.GetBytes(jsonString);
                using (var fileStream = new FileStream(path, FileMode.Create, FileAccess.Write))
                using (var gzipStream = new GZipStream(fileStream, CompressionMode.Compress))
                {
                    gzipStream.Write(rawBytes, 0, rawBytes.Length);
                }
            }
        }

        public bool Load(string slotName, SaveFormat? format = null)
        {
            string path = GetSaveFilePath(slotName);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"SaveManager: Save file not found at {path}");
                return false;
            }

            SaveFormat selectedFormat = format ?? DefaultFormat;
            JObject jsonObject = null;

            try
            {
                if (selectedFormat == SaveFormat.Json)
                {
                    string jsonString = File.ReadAllText(path, Encoding.UTF8);
                    jsonObject = JObject.Parse(jsonString);
                }
                else if (selectedFormat == SaveFormat.Binary)
                {
                    using (var fileStream = new FileStream(path, FileMode.Open, FileAccess.Read))
                    using (var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress))
                    using (var ms = new MemoryStream())
                    {
                        gzipStream.CopyTo(ms);
                        string jsonString = Encoding.UTF8.GetString(ms.ToArray());
                        jsonObject = JObject.Parse(jsonString);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"SaveManager: Failed to parse save file '{slotName}' using format {selectedFormat}: {ex.Message}");
                return false;
            }

            if (jsonObject == null)
            {
                Debug.LogError($"SaveManager: Parsed data is null for file '{slotName}'");
                return false;
            }

            // Extract file version
            int fileVersion = 0;
            if (jsonObject.TryGetValue("Version", out var versionToken))
            {
                fileVersion = versionToken.Value<int>();
            }

            // Instantiating target type to find its current code version
            T currentObj = new T();
            int targetVersion = currentObj.Version;

            // Handle migrations sequentially
            if (fileVersion < targetVersion)
            {
                Debug.Log($"SaveManager: Migrating save '{slotName}' from version {fileVersion} to {targetVersion}");
                try
                {
                    _migrationRegistry.Migrate(jsonObject, fileVersion, targetVersion);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"SaveManager: Migration failed for save '{slotName}': {ex.Message}");
                    return false;
                }
            }

            // Deserialize into Data
            try
            {
                Data = jsonObject.ToObject<T>();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"SaveManager: Deserialization failed for save '{slotName}': {ex.Message}");
                return false;
            }
        }
    }
}
