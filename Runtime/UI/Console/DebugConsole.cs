using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using Ravars.Core.Utils;

#if RAVARS_NETCODE
using Unity.Netcode;
#endif

#if RAVARS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ravars.Core.UI
{
    public class DebugConsole : PersistentSingleton<DebugConsole>
    {
        private const string PinnedActionsPrefsKey = "Ravars.DebugConsole.PinnedActions";

        public class ConsoleCommand
        {
            public string Name { get; }
            public string Description { get; }
            public bool RunOnServer { get; }
            public MethodInfo Method { get; }
            public object Target { get; }
            public IReadOnlyList<string> Aliases { get; }

            public ConsoleCommand(string name, string description, bool runOnServer, MethodInfo method, object target, string[] aliases = null)
            {
                Name = name;
                Description = description;
                RunOnServer = runOnServer;
                Method = method;
                Target = target;
                Aliases = aliases != null
                    ? aliases.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
                    : Array.Empty<string>();
            }
        }

        [Serializable]
        public class QuickAction
        {
            public string Label;
            public string Command;
            public bool IsPinned;
            public int Order;
        }

        public readonly struct InputTokenContext
        {
            public readonly bool IsCompletingCommand;
            public readonly string CommandToken;
            public readonly int ActiveArgIndex;
            public readonly string CurrentToken;
            public readonly int TokenStartIndex;
            public readonly bool IsInsideQuotes;

            public InputTokenContext(bool isCompletingCommand, string commandToken, int activeArgIndex, string currentToken, int tokenStartIndex, bool isInsideQuotes)
            {
                IsCompletingCommand = isCompletingCommand;
                CommandToken = commandToken;
                ActiveArgIndex = activeArgIndex;
                CurrentToken = currentToken;
                TokenStartIndex = tokenStartIndex;
                IsInsideQuotes = isInsideQuotes;
            }
        }

        public static ulong CurrentExecutingClientId = 0;

        private readonly Dictionary<string, ConsoleCommand> _commands = new Dictionary<string, ConsoleCommand>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Func<IEnumerable<string>>> _suggestionProviders = new Dictionary<string, Func<IEnumerable<string>>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _commandHistory = new List<string>();
        private readonly List<string> _logHistory = new List<string>();
        private readonly List<QuickAction> _registeredQuickActions = new List<QuickAction>();
        private readonly List<QuickAction> _pinnedQuickActions = new List<QuickAction>();

        public IReadOnlyDictionary<string, ConsoleCommand> Commands => _commands;
        public IReadOnlyList<string> CommandHistory => _commandHistory;
        public IReadOnlyList<string> LogHistory => _logHistory;

        public IReadOnlyList<QuickAction> QuickActions
        {
            get
            {
                var combined = new List<QuickAction>(_registeredQuickActions.Count + _pinnedQuickActions.Count);
                combined.AddRange(_registeredQuickActions.OrderBy(a => a.Order).ThenBy(a => a.Label, StringComparer.OrdinalIgnoreCase));
                combined.AddRange(_pinnedQuickActions);
                return combined;
            }
        }

        public event Action<string> OnLogReceived;
        public event Action OnCommandsChanged;
        public event Action OnQuickActionsChanged;

#pragma warning disable 0414
        [SerializeField] private KeyCode toggleKey = KeyCode.BackQuote;
#pragma warning restore 0414

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeOnLoad()
        {
            if (FindFirstObjectByType<DebugConsole>() == null)
            {
                var go = new GameObject("DebugConsole", typeof(DebugConsole));
            }
        }
#endif

        private void Update()
        {
#if RAVARS_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.backquoteKey.wasPressedThisFrame)
            {
                ToggleConsole();
            }
#else
            if (Input.GetKeyDown(toggleKey))
            {
                ToggleConsole();
            }
#endif
        }

        protected override void Awake()
        {
            base.Awake();

            // Register built-in commands
            RegisterCommand("help", "Show all available commands", (Action)ShowHelp, aliases: new[] { "?" });
            RegisterCommand("clear", "Clear the console log history", (Action)ClearLogs, aliases: new[] { "cls" });

            // Load persisted pinned quick actions
            LoadPinnedActions();

            // Scan assemblies for [ConsoleCommand] and [ConsoleQuickAction] attributes
            ScanForCommands();
        }

        private void Start()
        {
#if RAVARS_NETCODE
            // Let the game code handle spawning the bridge, or it can auto-attach if we are server.
#endif
        }

        public void RegisterCommand(string name, string description, Delegate callback, bool runOnServer = false, string[] aliases = null)
        {
            if (callback == null || string.IsNullOrWhiteSpace(name)) return;

            string primaryKey = name.ToLowerInvariant().Trim();
            var command = new ConsoleCommand(name.Trim(), description, runOnServer, callback.Method, callback.Target, aliases);
            _commands[primaryKey] = command;

            foreach (string alias in command.Aliases)
            {
                string aliasKey = alias.ToLowerInvariant();
                if (!string.IsNullOrEmpty(aliasKey) && aliasKey != primaryKey)
                {
                    _commands[aliasKey] = command;
                }
            }

            OnCommandsChanged?.Invoke();
        }

        public void UnregisterCommand(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;

            string key = name.ToLowerInvariant().Trim();
            if (!_commands.TryGetValue(key, out var targetCommand)) return;

            var keysToRemove = _commands
                .Where(kvp => ReferenceEquals(kvp.Value, targetCommand))
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (string k in keysToRemove)
            {
                _commands.Remove(k);
            }

            OnCommandsChanged?.Invoke();
        }

        public void RegisterSuggestionProvider(string key, Func<IEnumerable<string>> provider)
        {
            if (string.IsNullOrWhiteSpace(key) || provider == null) return;
            _suggestionProviders[key.Trim()] = provider;
        }

        public void UnregisterSuggestionProvider(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return;
            _suggestionProviders.Remove(key.Trim());
        }

        public void RegisterQuickAction(string label, string command, int order = 0)
        {
            if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(command)) return;

            string trimmedCmd = command.Trim();
            if (_registeredQuickActions.Any(a => string.Equals(a.Command, trimmedCmd, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            _registeredQuickActions.Add(new QuickAction
            {
                Label = label.Trim(),
                Command = trimmedCmd,
                IsPinned = false,
                Order = order
            });

            OnQuickActionsChanged?.Invoke();
        }

        public void PinCommand(string command, string label = null)
        {
            if (string.IsNullOrWhiteSpace(command)) return;

            string trimmedCmd = command.Trim();
            if (_pinnedQuickActions.Any(a => string.Equals(a.Command, trimmedCmd, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            _pinnedQuickActions.Add(new QuickAction
            {
                Label = string.IsNullOrWhiteSpace(label) ? trimmedCmd : label.Trim(),
                Command = trimmedCmd,
                IsPinned = true,
                Order = 1000
            });

            SavePinnedActions();
            OnQuickActionsChanged?.Invoke();
        }

        public void UnpinCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return;

            string trimmedCmd = command.Trim();
            int removed = _pinnedQuickActions.RemoveAll(a => string.Equals(a.Command, trimmedCmd, StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                SavePinnedActions();
                OnQuickActionsChanged?.Invoke();
            }
        }

        private void LoadPinnedActions()
        {
            _pinnedQuickActions.Clear();
            string json = PlayerPrefs.GetString(PinnedActionsPrefsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                var loaded = JsonConvert.DeserializeObject<List<QuickAction>>(json);
                if (loaded != null)
                {
                    foreach (var action in loaded)
                    {
                        if (!string.IsNullOrWhiteSpace(action.Command))
                        {
                            action.IsPinned = true;
                            _pinnedQuickActions.Add(action);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"DebugConsole: Failed to load pinned quick actions: {ex.Message}");
            }
        }

        private void SavePinnedActions()
        {
            try
            {
                string json = JsonConvert.SerializeObject(_pinnedQuickActions);
                PlayerPrefs.SetString(PinnedActionsPrefsKey, json);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"DebugConsole: Failed to save pinned quick actions: {ex.Message}");
            }
        }

        public List<string> GetCommandSuggestions(string filter)
        {
            return FilterSuggestions(_commands.Keys, filter);
        }

        public List<string> GetSuggestionsForParameter(ParameterInfo param, string filter = "")
        {
            if (param == null) return new List<string>();

            IEnumerable<string> candidates = null;

            var suggestionAttr = param.GetCustomAttribute<ConsoleSuggestionAttribute>();
            if (suggestionAttr != null && _suggestionProviders.TryGetValue(suggestionAttr.ProviderKey, out var provider))
            {
                try
                {
                    candidates = provider?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"DebugConsole: Suggestion provider '{suggestionAttr.ProviderKey}' threw an exception: {ex.Message}");
                }
            }
            else if (param.ParameterType.IsEnum)
            {
                candidates = Enum.GetNames(param.ParameterType);
            }
            else if (param.ParameterType == typeof(bool))
            {
                candidates = new[] { "true", "false" };
            }

            return FilterSuggestions(candidates, filter);
        }

        public static List<string> FilterSuggestions(IEnumerable<string> candidates, string filter)
        {
            if (candidates == null) return new List<string>();

            var distinct = candidates
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrEmpty(filter))
            {
                return distinct
                    .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            var startsWith = new List<string>();
            var contains = new List<string>();

            foreach (string candidate in distinct)
            {
                if (candidate.StartsWith(filter, StringComparison.OrdinalIgnoreCase))
                {
                    startsWith.Add(candidate);
                }
                else if (candidate.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    contains.Add(candidate);
                }
            }

            startsWith.Sort(StringComparer.OrdinalIgnoreCase);
            contains.Sort(StringComparer.OrdinalIgnoreCase);
            startsWith.AddRange(contains);
            return startsWith;
        }

        public static InputTokenContext AnalyzeInput(string rawInput)
        {
            if (string.IsNullOrEmpty(rawInput))
            {
                return new InputTokenContext(true, string.Empty, -1, string.Empty, 0, false);
            }

            var tokens = new List<string>();
            var tokenStarts = new List<int>();
            var current = new StringBuilder();
            bool inQuotes = false;
            int currentStart = -1;

            for (int i = 0; i < rawInput.Length; i++)
            {
                char c = rawInput[i];
                if (c == '"')
                {
                    if (currentStart == -1) currentStart = i;
                    inQuotes = !inQuotes;
                }
                else if (char.IsWhiteSpace(c) && !inQuotes)
                {
                    if (currentStart != -1)
                    {
                        tokens.Add(current.ToString());
                        tokenStarts.Add(currentStart);
                        current.Clear();
                        currentStart = -1;
                    }
                }
                else
                {
                    if (currentStart == -1) currentStart = i;
                    current.Append(c);
                }
            }

            bool trailingSpace = !inQuotes && rawInput.Length > 0 && char.IsWhiteSpace(rawInput[rawInput.Length - 1]);

            if (currentStart != -1)
            {
                tokens.Add(current.ToString());
                tokenStarts.Add(currentStart);
            }

            if (tokens.Count == 0)
            {
                return new InputTokenContext(true, string.Empty, -1, string.Empty, rawInput.Length, false);
            }

            if (tokens.Count == 1 && !trailingSpace)
            {
                return new InputTokenContext(true, tokens[0], -1, tokens[0], tokenStarts[0], inQuotes);
            }

            if (trailingSpace)
            {
                int argIndex = tokens.Count - 1;
                return new InputTokenContext(false, tokens[0], argIndex, string.Empty, rawInput.Length, false);
            }

            int activeArgIndex = tokens.Count - 2;
            int lastIdx = tokens.Count - 1;
            return new InputTokenContext(false, tokens[0], activeArgIndex, tokens[lastIdx], tokenStarts[lastIdx], inQuotes);
        }

        public static string FormatSuggestionToken(string suggestion)
        {
            if (string.IsNullOrEmpty(suggestion)) return string.Empty;
            if (suggestion.Any(char.IsWhiteSpace) && !(suggestion.StartsWith("\"") && suggestion.EndsWith("\"")))
            {
                return $"\"{suggestion}\"";
            }
            return suggestion;
        }

        public static string FormatSignatureHint(ConsoleCommand command, int activeParamIndex)
        {
            if (command == null) return string.Empty;

            var sb = new StringBuilder();
            sb.Append($"<b>{command.Name}</b>");

            var parameters = command.Method.GetParameters();
            for (int i = 0; i < parameters.Length; i++)
            {
                var p = parameters[i];
                string typeName = GetFriendlyTypeName(p.ParameterType);
                string paramText = p.HasDefaultValue
                    ? $"[{p.Name}: {typeName} = {p.DefaultValue ?? "null"}]"
                    : $"<{p.Name}: {typeName}>";

                sb.Append(' ');
                if (i == activeParamIndex)
                {
                    sb.Append($"<color=#FFD166><b>{paramText}</b></color>");
                }
                else
                {
                    sb.Append(paramText);
                }
            }

            return sb.ToString();
        }

        private static string GetFriendlyTypeName(Type type)
        {
            if (type == typeof(string)) return "string";
            if (type == typeof(int)) return "int";
            if (type == typeof(float)) return "float";
            if (type == typeof(double)) return "double";
            if (type == typeof(bool)) return "bool";
            return type.Name;
        }

        private void ScanForCommands()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (var assembly in assemblies)
            {
                // Skip system assemblies to speed up scanning
                string asmName = assembly.FullName;
                if (asmName.StartsWith("System") || asmName.StartsWith("Microsoft") || asmName.StartsWith("Unity") || asmName.StartsWith("mscorlib"))
                {
                    continue;
                }

                try
                {
                    foreach (var type in assembly.GetTypes())
                    {
                        foreach (var quickAttr in type.GetCustomAttributes<ConsoleQuickActionAttribute>())
                        {
                            RegisterQuickAction(quickAttr.Label, quickAttr.Command, quickAttr.Order);
                        }

                        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance))
                        {
                            foreach (var quickAttr in method.GetCustomAttributes<ConsoleQuickActionAttribute>())
                            {
                                RegisterQuickAction(quickAttr.Label, quickAttr.Command, quickAttr.Order);
                            }

                            var attribute = method.GetCustomAttribute<ConsoleCommandAttribute>();
                            if (attribute != null)
                            {
                                if (!method.IsStatic)
                                {
                                    continue;
                                }

                                RegisterCommand(attribute.Name, attribute.Description, CreateDelegate(method), attribute.RunOnServer, attribute.Aliases);
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Ignore types that can't be loaded
                }
            }
        }

        private Delegate CreateDelegate(MethodInfo method)
        {
            var parameterTypes = new List<Type>();
            foreach (var param in method.GetParameters())
            {
                parameterTypes.Add(param.ParameterType);
            }

            Type delegateType;
            if (method.ReturnType == typeof(void))
            {
                delegateType = System.Linq.Expressions.Expression.GetActionType(parameterTypes.ToArray());
            }
            else
            {
                parameterTypes.Add(method.ReturnType);
                delegateType = System.Linq.Expressions.Expression.GetFuncType(parameterTypes.ToArray());
            }

            return Delegate.CreateDelegate(delegateType, method);
        }

        public void Log(string message)
        {
            _logHistory.Add(message);
            if (_logHistory.Count > 100)
            {
                _logHistory.RemoveAt(0);
            }
            OnLogReceived?.Invoke(message);
        }

        public void ClearLogs()
        {
            _logHistory.Clear();
            OnLogReceived?.Invoke(null);
        }

        public void ToggleConsole()
        {
            if (UIManager.InstanceExists)
            {
                if (UIManager.Instance.IsOpen<DebugConsoleView>())
                {
                    UIManager.Instance.Close<DebugConsoleView>();
                }
                else
                {
                    UIManager.Instance.Open<DebugConsoleView>();
                }
            }
            else
            {
                Debug.LogWarning("DebugConsole: UIManager instance does not exist!");
            }
        }

        public void ExecuteCommand(string commandLine)
        {
            if (string.IsNullOrEmpty(commandLine)) return;

            string trimmed = commandLine.Trim();
            if (trimmed.Length == 0) return;

            // Add to command history
            if (_commandHistory.Count == 0 || _commandHistory[_commandHistory.Count - 1] != trimmed)
            {
                _commandHistory.Add(trimmed);
                if (_commandHistory.Count > 50)
                {
                    _commandHistory.RemoveAt(0);
                }
            }

            Log($"> {trimmed}");

            List<string> tokens = ParseArguments(trimmed);
            if (tokens.Count == 0) return;

            string commandName = tokens[0].ToLowerInvariant();
            if (!_commands.TryGetValue(commandName, out var command))
            {
                Log($"Command not found: '{tokens[0]}'. Type 'help' for a list of commands.");
                return;
            }

            // Check if command should run on the server
            if (command.RunOnServer)
            {
#if RAVARS_NETCODE
                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                {
                    if (!NetworkManager.Singleton.IsServer)
                    {
                        if (DebugConsoleNetworkBridge.InstanceExists)
                        {
                            Log($"[Client] Forwarding '{command.Name}' to server...");
                            DebugConsoleNetworkBridge.Instance.ExecuteCommandOnServerRpc(trimmed);
                        }
                        else
                        {
                            Log($"[Error] DebugConsoleNetworkBridge not found in scene. Cannot run server commands from client.");
                        }
                        return;
                    }
                }
#endif
            }

            // Run command locally (either local-only command, or we are the server/host)
            ExecuteLocalCommand(command, tokens.GetRange(1, tokens.Count - 1));
        }

        public void ExecuteLocalCommand(ConsoleCommand command, List<string> args)
        {
            var parameters = command.Method.GetParameters();
            object[] parsedArgs = new object[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                var param = parameters[i];

                if (i < args.Count)
                {
                    try
                    {
                        parsedArgs[i] = ConvertParameter(args[i], param.ParameterType);
                    }
                    catch (Exception ex)
                    {
                        Log($"[Error] Failed to convert argument '{args[i]}' to type {param.ParameterType.Name}: {ex.Message}");
                        return;
                    }
                }
                else
                {
                    if (param.HasDefaultValue)
                    {
                        parsedArgs[i] = param.DefaultValue;
                    }
                    else
                    {
                        Log($"[Error] Missing required parameter: {param.Name} ({param.ParameterType.Name})");
                        return;
                    }
                }
            }

            try
            {
                command.Method.Invoke(command.Target, parsedArgs);
            }
            catch (TargetInvocationException ex)
            {
                Log($"[Error] Exception during command execution: {ex.InnerException?.Message ?? ex.Message}");
            }
            catch (Exception ex)
            {
                Log($"[Error] Exception: {ex.Message}");
            }
        }

        private object ConvertParameter(string input, Type targetType)
        {
            if (targetType == typeof(string)) return input;
            if (targetType == typeof(int)) return int.Parse(input);
            if (targetType == typeof(float)) return float.Parse(input);
            if (targetType == typeof(double)) return double.Parse(input);
            if (targetType == typeof(bool)) return bool.Parse(input);

            if (targetType.IsEnum)
            {
                return Enum.Parse(targetType, input, true);
            }

            throw new NotSupportedException($"Unsupported parameter type: {targetType.Name}");
        }

        public static List<string> ParseArguments(string commandLine)
        {
            List<string> args = new List<string>();
            if (string.IsNullOrEmpty(commandLine)) return args;

            bool inQuotes = false;
            var currentArg = new StringBuilder();

            for (int i = 0; i < commandLine.Length; i++)
            {
                char c = commandLine[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (char.IsWhiteSpace(c) && !inQuotes)
                {
                    if (currentArg.Length > 0)
                    {
                        args.Add(currentArg.ToString());
                        currentArg.Clear();
                    }
                }
                else
                {
                    currentArg.Append(c);
                }
            }

            if (currentArg.Length > 0)
            {
                args.Add(currentArg.ToString());
            }

            return args;
        }

        private void ShowHelp()
        {
            Log("=== Available Commands ===");
            var uniqueCommands = new HashSet<ConsoleCommand>(_commands.Values);
            foreach (var cmd in uniqueCommands.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase))
            {
                var paramDesc = new StringBuilder();
                foreach (var param in cmd.Method.GetParameters())
                {
                    string typeName = GetFriendlyTypeName(param.ParameterType);
                    if (param.HasDefaultValue)
                    {
                        paramDesc.Append($" [{param.Name}:{typeName}={param.DefaultValue ?? "null"}]");
                    }
                    else
                    {
                        paramDesc.Append($" <{param.Name}:{typeName}>");
                    }
                }

                string aliasText = cmd.Aliases.Count > 0 ? $" ({string.Join(", ", cmd.Aliases)})" : string.Empty;
                string serverTag = cmd.RunOnServer ? " [Server]" : string.Empty;
                Log($"{cmd.Name}{aliasText}{paramDesc} - {cmd.Description}{serverTag}");
            }
        }
    }
}
