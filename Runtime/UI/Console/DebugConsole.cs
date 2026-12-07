using System;
using System.Collections.Generic;
using System.Reflection;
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
        public class ConsoleCommand
        {
            public string Name { get; }
            public string Description { get; }
            public bool RunOnServer { get; }
            public MethodInfo Method { get; }
            public object Target { get; }

            public ConsoleCommand(string name, string description, bool runOnServer, MethodInfo method, object target)
            {
                Name = name;
                Description = description;
                RunOnServer = runOnServer;
                Method = method;
                Target = target;
            }
        }

        public static ulong CurrentExecutingClientId = 0;

        private readonly Dictionary<string, ConsoleCommand> _commands = new Dictionary<string, ConsoleCommand>();
        private readonly List<string> _commandHistory = new List<string>();
        private readonly List<string> _logHistory = new List<string>();

        public IReadOnlyDictionary<string, ConsoleCommand> Commands => _commands;
        public IReadOnlyList<string> CommandHistory => _commandHistory;
        public IReadOnlyList<string> LogHistory => _logHistory;

        public event Action<string> OnLogReceived;
        public event Action OnCommandsChanged;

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
            RegisterCommand("help", "Show all available commands", (Action)ShowHelp);
            RegisterCommand("clear", "Clear the console log history", (Action)ClearLogs);

            // Scan assemblies for [ConsoleCommand] attributes
            ScanForCommands();
        }

        private void Start()
        {
            // If Netcode is enabled and we are the host, ensure the ConsoleNetworkBridge is spawned
#if RAVARS_NETCODE
            // Let the game code handle spawning the bridge, or it can auto-attach if we are server.
#endif
        }

        public void RegisterCommand(string name, string description, Delegate callback, bool runOnServer = false)
        {
            if (callback == null) return;
            string key = name.ToLower().Trim();
            var command = new ConsoleCommand(name, description, runOnServer, callback.Method, callback.Target);
            _commands[key] = command;
            OnCommandsChanged?.Invoke();
        }

        public void UnregisterCommand(string name)
        {
            string key = name.ToLower().Trim();
            if (_commands.Remove(key))
            {
                OnCommandsChanged?.Invoke();
            }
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
                        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance))
                        {
                            var attribute = method.GetCustomAttribute<ConsoleCommandAttribute>();
                            if (attribute != null)
                            {
                                if (!method.IsStatic)
                                {
                                    // Instance method: We can't easily execute unless there is a singleton or registered target.
                                    // We will support it if we can find an instance (e.g. if the type is a MonoBehaviour singleton).
                                    // Or we can register it dynamically from the instance itself.
                                    // For auto-discovery, we warn if it's a non-static method on a non-singleton class.
                                    continue; 
                                }

                                RegisterCommand(attribute.Name, attribute.Description, CreateDelegate(method), attribute.RunOnServer);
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
            // Dynamically construct a Delegate of appropriate Action type for the static method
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
            OnLogReceived?.Invoke(null); // Signal redraw/clear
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

            string commandName = tokens[0].ToLower();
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
            bool inQuotes = false;
            var currentArg = new System.Text.StringBuilder();

            for (int i = 0; i < commandLine.Length; i++)
            {
                char c = commandLine[i];
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ' ' && !inQuotes)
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
            foreach (var kvp in _commands)
            {
                var cmd = kvp.Value;
                var paramDesc = new System.Text.StringBuilder();
                foreach (var param in cmd.Method.GetParameters())
                {
                    paramDesc.Append($" <{param.Name}:{param.ParameterType.Name}");
                    if (param.HasDefaultValue)
                    {
                        paramDesc.Append($"={param.DefaultValue}");
                    }
                    paramDesc.Append(">");
                }
                Log($"{cmd.Name}{paramDesc} - {cmd.Description} {(cmd.RunOnServer ? "[Server]" : "")}");
            }
        }
    }
}
