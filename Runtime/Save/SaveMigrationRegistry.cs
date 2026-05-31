using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Ravars.Core.Save
{
    public class SaveMigrationRegistry
    {
        private readonly Dictionary<int, Action<JObject>> _steps = new Dictionary<int, Action<JObject>>();

        /// <summary>
        /// Registers a migration function to go from a specific version to the next (+1).
        /// </summary>
        /// <param name="fromVersion">The starting version before applying the migration.</param>
        /// <param name="migrationAction">The action that mutates the save data representation.</param>
        public void AddStep(int fromVersion, Action<JObject> migrationAction)
        {
            _steps[fromVersion] = migrationAction;
        }

        /// <summary>
        /// Sequentially runs all registered migration steps from the file's current version up to targetVersion.
        /// </summary>
        public void Migrate(JObject json, int fromVersion, int targetVersion)
        {
            int current = fromVersion;
            while (current < targetVersion)
            {
                if (_steps.TryGetValue(current, out var step))
                {
                    step(json);
                    current++;
                    
                    // Force the serialized version field to stay updated as we progress
                    json["Version"] = current;
                }
                else
                {
                    throw new Exception($"Missing save migration step from version {current} to {current + 1}");
                }
            }
        }
    }
}
