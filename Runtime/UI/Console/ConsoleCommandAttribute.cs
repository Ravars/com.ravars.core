using System;

namespace Ravars.Core.UI
{
    [AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
    public class ConsoleCommandAttribute : Attribute
    {
        public string Name { get; }
        public string Description { get; }
        public bool RunOnServer { get; set; }
        public string[] Aliases { get; set; }

        public ConsoleCommandAttribute(string name, string description = "")
        {
            Name = name;
            Description = description;
            RunOnServer = false;
            Aliases = Array.Empty<string>();
        }
    }
}
