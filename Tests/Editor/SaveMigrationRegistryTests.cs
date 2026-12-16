using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Ravars.Core.Save;

namespace Ravars.Core.Tests.Editor
{
    public class SaveMigrationRegistryTests
    {
        [Test]
        public void Migrate_AppliesSequentialStepsAndUpdatesVersion()
        {
            var registry = new SaveMigrationRegistry();

            registry.AddStep(1, json =>
            {
                if (json["PlayerName"]?.ToString() == "OldHero")
                {
                    json["PlayerName"] = "NewHero";
                }
                json["SelectedClass"] = "Warrior";
            });

            registry.AddStep(2, json =>
            {
                json["Gold"] = 250;
            });

            var saveJson = JObject.Parse(@"{ ""Version"": 1, ""PlayerName"": ""OldHero"", ""Score"": 50 }");

            registry.Migrate(saveJson, 1, 3);

            Assert.AreEqual(3, saveJson["Version"].Value<int>());
            Assert.AreEqual("NewHero", saveJson["PlayerName"].Value<string>());
            Assert.AreEqual("Warrior", saveJson["SelectedClass"].Value<string>());
            Assert.AreEqual(50, saveJson["Score"].Value<int>());
            Assert.AreEqual(250, saveJson["Gold"].Value<int>());
        }

        [Test]
        public void Migrate_ThrowsWhenIntermediateStepIsMissing()
        {
            var registry = new SaveMigrationRegistry();
            registry.AddStep(1, json => { });

            var saveJson = JObject.Parse(@"{ ""Version"": 1 }");

            Assert.Throws<Exception>(() => registry.Migrate(saveJson, 1, 3));
        }
    }
}
