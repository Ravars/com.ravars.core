# Ravars Core - Debug Console & Autocomplete Guide

The `DebugConsole` (`Ravars.Core.UI`) provides reflection-based commands, live argument autocomplete, inline signature hints, fuzzy/quoted matching, command aliases, clickable suggestion pills, and a 1-click Quick-Actions bar.

---

## 1. Setup in Any Project

1. Make sure your scene has a **`UIManager`** (via **Ravars > UI Dashboard > Setup Framework**) and an **`EventSystem`**.
2. `DebugConsole` auto-spawns in the **Unity Editor** and **Development Builds** (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`).
3. Press `` ` `` (Backquote) in Play Mode to toggle the console.

> **Upgrading from an older version?** If your project already has `Assets/Resources/UI/DebugConsoleView.prefab`, delete it (to use the runtime fallback) or regenerate it via **Ravars > UI Dashboard > Create Prefab** so you get the Suggestion Pills bar, Quick-Actions bar, and Pin button.

---

## 2. Add Argument Autocomplete to a Command

### Step A — Tag your command parameters with `[ConsoleSuggestion("key")]`

```csharp
using Ravars.Core.UI;

public static class ItemCheatCommands
{
    public enum ItemRarity { Common, Rare, Epic, Legendary }

    [ConsoleCommand("spawntable", "Spawn an item on a table", RunOnServer = true, Aliases = new[] { "st" })]
    public static void SpawnOnTable(
        [ConsoleSuggestion("items")] string itemId,
        int amount = 1,
        ItemRarity rarity = ItemRarity.Common)
    {
        // Your spawn logic here
        DebugConsole.Instance.Log($"Spawned {amount}x [{rarity}] {itemId}");
    }
}
```

- **`[ConsoleSuggestion("items")]`** tells the console to ask the `"items"` provider for suggestions when typing that parameter.
- **`enum` and `bool` parameters** (`ItemRarity`, `bool`) get autocomplete **automatically** — no attribute required.
- **`Aliases = new[] { "st" }`** lets you type `st ` instead of `spawntable ` (both show live hints and autocomplete).
- **Optional parameters** (`int amount = 1`) appear as `[amount: int = 1]` in the inline signature hint, with the active argument highlighted in yellow.

---

### Step B — Register the Suggestion Provider at Startup

Register a callback (`Func<IEnumerable<string>>`) once your database or manager is ready (typically in `Start()`):

```csharp
using System.Linq;
using UnityEngine;
using Ravars.Core.UI;

public class ConsoleAutocompleteBootstrap : MonoBehaviour
{
    [SerializeField] private ItemDatabase itemDatabase;

    private void Start()
    {
        if (!DebugConsole.InstanceExists) return;

        // Provider is evaluated lazily whenever the user types — always up to date!
        DebugConsole.Instance.RegisterSuggestionProvider(
            "items",
            () => itemDatabase.AllItems.Select(item => item.ItemName)
        );

        DebugConsole.Instance.RegisterSuggestionProvider(
            "scenes",
            () => new[] { "MainMenu", "Level1", "Level1.1", "BossArena" }
        );
    }

    private void OnDestroy()
    {
        if (DebugConsole.InstanceExists)
        {
            DebugConsole.Instance.UnregisterSuggestionProvider("items");
            DebugConsole.Instance.UnregisterSuggestionProvider("scenes");
        }
    }
}
```

> **Why a lambda (`() => ...`)?** Because it's evaluated dynamically when you type, any items/NPCs/scenes added at runtime appear in autocomplete immediately.

---

## 3. Using Autocomplete in Play Mode

Once registered:

1. **Command autocomplete**: Type `sp` → press **Tab** (or click a pill) to complete `spawntable ` (or type `st `).
2. **Argument autocomplete**: Type `spawntable sw` → press **Tab** to cycle matching items (`SwordBlade`, `"Sword Complete"`, etc.), or **click any pill** above the input box.
3. **Spaces in names**: Suggestions with spaces (like `Dispenser Ingot` or `Sword Complete`) are **automatically wrapped in quotes** (`"Dispenser Ingot"`) when completed so they parse as a single argument.
4. **Fuzzy matching**: `StartsWith` matches appear first, followed by `Contains` matches — e.g., typing `loadlevel 1` finds both `Level1` and `Level1.1`.
5. **History**: Use **Up / Down Arrow** to cycle previous commands.

---

## 4. Quick Actions & Pinning (1-Click Testing)

### Declarative (via `[ConsoleQuickAction]`)
Add attributes to any class or method to put permanent 1-click buttons in the top bar:

```csharp
[ConsoleQuickAction("Skip Prep", "skipprep", Order = 0)]
[ConsoleQuickAction("Spawn 2 Swords", "spawntable \"Sword Complete\" 2", Order = 1)]
public static class DevQuickActions { }
```

### Runtime / Ad-Hoc Pinning
- Type any command (or run it once) and click **Pin** next to the input box — it saves to `PlayerPrefs` and stays across Play Mode sessions.
- Click the red **`x`** next to any pinned button to unpin it.

---

## 5. Common Gotchas

- **Static vs. Instance methods**: `[ConsoleCommand]` auto-discovery only scans `static` methods. For instance methods on a `MonoBehaviour`, call `DebugConsole.Instance.RegisterCommand("mycmd", "desc", (Action<string>)MyMethod)` manually.
- **Double-toggle on `` ` ``**: `DebugConsole.Update()` already toggles on Backquote (`` ` ``). Avoid binding a second `` ` `` listener in your game's input script or it will open and close on the same frame.
- **Provider key mismatch**: Keys in `[ConsoleSuggestion("items")]` and `RegisterSuggestionProvider("items", ...)` are case-insensitive, but must match in spelling.
