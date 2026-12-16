using System;

namespace Ravars.Core.UI
{
    /// <summary>
    /// Declares a 1-click quick-action button shown in the Debug Console's quick-actions bar.
    /// Can be placed on any class or method discovered by <see cref="DebugConsole"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = false, AllowMultiple = true)]
    public class ConsoleQuickActionAttribute : Attribute
    {
        public string Label { get; }
        public string Command { get; }
        public int Order { get; set; }

        public ConsoleQuickActionAttribute(string label, string command)
        {
            Label = label;
            Command = command;
            Order = 0;
        }
    }
}
