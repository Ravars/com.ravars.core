# Ravars Core (`com.ravars.core`)

Reusable Unity 6 core framework providing UI management, stats & upgrades, a versioned save system, an in-game debug console, and Editor workflow tools.

## Requirements

- **Unity**: `6000.0` or newer
- **Required UPM Dependencies** (installed automatically via `package.json`):
  - `com.unity.inputsystem` (`>= 1.4.4`)
  - `com.unity.nuget.newtonsoft-json` (`>= 3.2.1`)
  - `com.unity.ugui` (`>= 2.0.0`, includes TextMeshPro)
- **Optional Integrations** (enabled automatically via `versionDefines`):
  - `com.unity.netcode.gameobjects` (`>= 2.0.0`) — defines `RAVARS_NETCODE` to enable `NetworkSingleton<T>`, `PersistentNetworkSingleton<T>`, and `DebugConsoleNetworkBridge`.

## Installation

### Via Unity Package Manager (Git URL)

1. Open **Window > Package Manager** in Unity.
2. Click **+** > **Install package from git URL...**
3. Enter the repository URL with a version tag:

```text
https://github.com/Ravars/com.ravars.core.git#v1.3.1
```

Or add it directly to your project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.ravars.core": "https://github.com/Ravars/com.ravars.core.git#v1.3.1"
  }
}
```

## Modules

### Runtime (`Ravars.Core.Runtime`)

| Module | Namespace | Description |
| :--- | :--- | :--- |
| **UI Framework** | `Ravars.Core.UI` | Layered `UIManager`, `UIView`, `[UIWindow]` attribute, `UILayer`, `InputStateMonitor`, and `StatUpgradeShopUI`. See `Documentation~/UI_FRAMEWORK_GUIDE.md`. |
| **Debug Console** | `Ravars.Core.UI` | Plug-and-play in-game console (`DebugConsole`, `DebugConsoleView`, `[ConsoleCommand]`, `[ConsoleSuggestion]`, `[ConsoleQuickAction]`) toggled with `` ` ``, featuring argument autocomplete, inline signature hints, fuzzy/quoted matching, command aliases, clickable pills, pinned quick actions, and optional NGO 2.x server RPC execution (`DebugConsoleNetworkBridge`). See `Documentation~/DEBUG_CONSOLE_GUIDE.md`. |
| **Stats & Upgrades** | `Ravars.Core.Stats` | `StatController`, `UpgradeController`, `StatDefinition`, `StatUpgradeSO`, and Flat / PercentAdd / PercentMult modifiers. |
| **Save System** | `Ravars.Core.Save` | Generic `SaveManager<T>` supporting JSON and GZip-compressed binary slots, plus sequential schema migrations via `ISaveData` and `SaveMigrationRegistry`. |
| **Utilities** | `Ravars.Core.Utils` | `Singleton<T>` and `PersistentSingleton<T>`. |
| **Network** *(optional)* | `Ravars.Core.Network` | `NetworkSingleton<T>` and `PersistentNetworkSingleton<T>` (active when `com.unity.netcode.gameobjects >= 2.0.0` is installed). |

### Editor (`Ravars.Core.Editor`)

- **Ravars > Play Tool** (`PlayToolWindow` & `PlayToolConfig`): Quick-load scenes (Single or Additive), Play from Main Menu, or Play Current Scene with configured additive scenes.
- **Ravars > UI Dashboard** (`UIFrameworkDashboard`): Auto-discovers `[UIWindow]` views, sets up `UIManager` + layer canvases in the scene, generates prefabs, and spawns/clears UI previews.
- **Play Mode Debug Inspectors**: Custom inspectors for `StatController` and `UpgradeController` with live search, modifier inspection/injection, and upgrade level controls.

## License

See [LICENSE.md](LICENSE.md).
