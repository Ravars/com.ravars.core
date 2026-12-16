using System;

namespace Ravars.Core.UI
{
    /// <summary>
    /// Binds a console command parameter to a named suggestion provider registered on <see cref="DebugConsole"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Parameter, Inherited = false, AllowMultiple = false)]
    public class ConsoleSuggestionAttribute : Attribute
    {
        public string ProviderKey { get; }

        public ConsoleSuggestionAttribute(string providerKey)
        {
            ProviderKey = providerKey;
        }
    }
}
