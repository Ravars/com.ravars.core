using System;
using System.Collections;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Ravars.Core.Save;

namespace Ravars.Core.Tests.Runtime
{
    public class SaveManagerTests
    {
        [Serializable]
        private class TestSaveData : ISaveData
        {
            public int Version { get; set; } = 2;
            public string PlayerName { get; set; } = "DefaultHero";
            public int Score { get; set; } = 100;
            public string SelectedClass { get; set; } = "Warrior";
        }

        private class TestSaveManager : SaveManager<TestSaveData>
        {
            protected override void RegisterMigrations(SaveMigrationRegistry registry)
            {
                registry.AddStep(1, json =>
                {
                    if (json["PlayerName"] != null && json["PlayerName"].ToString() == "OldHero")
                    {
                        json["PlayerName"] = "NewHero";
                    }
                    json["SelectedClass"] = "Warrior";
                });
            }
        }

        private GameObject _host;
        private TestSaveManager _manager;
        private string _tempFolder;

        [SetUp]
        public void SetUp()
        {
            _tempFolder = $"RavarsCoreTests_{Guid.NewGuid():N}";
            _host = new GameObject("TestSaveManagerHost");
            _manager = _host.AddComponent<TestSaveManager>();
            _manager.SaveFolderName = _tempFolder;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            string dir = _manager != null ? _manager.GetSaveDirectory() : null;
            if (_host != null) UnityEngine.Object.Destroy(_host);
            yield return null;

            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }

        [UnityTest]
        public IEnumerator JsonSaveAndLoad_RoundTripsData()
        {
            yield return null;

            _manager.CreateNewData();
            _manager.Data.PlayerName = "Albert";
            _manager.Data.Score = 999;
            _manager.Data.SelectedClass = "Mage";
            _manager.Save("slot_json", SaveFormat.Json);

            Assert.IsTrue(_manager.SaveExists("slot_json"));

            _manager.CreateNewData();
            Assert.IsTrue(_manager.Load("slot_json", SaveFormat.Json));
            Assert.AreEqual("Albert", _manager.Data.PlayerName);
            Assert.AreEqual(999, _manager.Data.Score);
            Assert.AreEqual("Mage", _manager.Data.SelectedClass);
        }

        [UnityTest]
        public IEnumerator BinarySaveAndLoad_RoundTripsData()
        {
            yield return null;

            _manager.CreateNewData();
            _manager.Data.PlayerName = "Albert_Binary";
            _manager.Data.Score = 777;
            _manager.Data.SelectedClass = "Rogue";
            _manager.Save("slot_bin", SaveFormat.Binary);

            _manager.CreateNewData();
            Assert.IsTrue(_manager.Load("slot_bin", SaveFormat.Binary));
            Assert.AreEqual("Albert_Binary", _manager.Data.PlayerName);
            Assert.AreEqual(777, _manager.Data.Score);
            Assert.AreEqual("Rogue", _manager.Data.SelectedClass);
        }

        [UnityTest]
        public IEnumerator Load_MigratesV1SaveToV2()
        {
            yield return null;

            string dir = _manager.GetSaveDirectory();
            Directory.CreateDirectory(dir);
            string path = _manager.GetSaveFilePath("slot_v1");

            const string oldJson = @"{ ""Version"": 1, ""PlayerName"": ""OldHero"", ""Score"": 50 }";
            File.WriteAllText(path, oldJson, Encoding.UTF8);

            Assert.IsTrue(_manager.Load("slot_v1", SaveFormat.Json));
            Assert.AreEqual(2, _manager.Data.Version);
            Assert.AreEqual("NewHero", _manager.Data.PlayerName);
            Assert.AreEqual(50, _manager.Data.Score);
            Assert.AreEqual("Warrior", _manager.Data.SelectedClass);
        }
    }
}
