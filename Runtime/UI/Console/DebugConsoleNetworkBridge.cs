#if RAVARS_NETCODE
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Ravars.Core.Network;

namespace Ravars.Core.UI
{
    [RequireComponent(typeof(NetworkObject))]
    public class DebugConsoleNetworkBridge : PersistentNetworkSingleton<DebugConsoleNetworkBridge>
    {
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void ExecuteCommandOnServerRpc(string commandLine, RpcParams rpcParams = default)
        {
            ulong senderClientId = rpcParams.Receive.SenderClientId;
            
            DebugConsole.Instance.Log($"[Server] Executing remote command from client {senderClientId}: {commandLine}");

            string trimmed = commandLine.Trim();
            List<string> tokens = DebugConsole.ParseArguments(trimmed);
            if (tokens.Count == 0) return;

            string commandName = tokens[0].ToLower();
            if (!DebugConsole.Instance.Commands.TryGetValue(commandName, out var command))
            {
                DebugConsole.Instance.Log($"[Server Error] Command not found: '{commandName}'");
                return;
            }

            if (!command.RunOnServer)
            {
                DebugConsole.Instance.Log($"[Server Error] Command '{commandName}' is not marked as RunOnServer.");
                return;
            }

            // Execute the command locally on the server with sender context
            DebugConsole.CurrentExecutingClientId = senderClientId;
            try
            {
                DebugConsole.Instance.ExecuteLocalCommand(command, tokens.GetRange(1, tokens.Count - 1));
            }
            finally
            {
                DebugConsole.CurrentExecutingClientId = NetworkManager.Singleton.LocalClientId;
            }
        }
    }
}
#endif
