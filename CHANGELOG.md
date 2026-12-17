# Changelog

All notable changes to `com.ravars.core` will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.3.1]

### Fixed
- Fixed `UIManager` leaking and re-instantiating `UIView` instances when `DestroyOnClose = false` (such as `DebugConsoleView`). Closed non-destroyed views are now cached in `_cachedViews`, reused on re-open without re-initializing, and cleaned up on `CloseAll()`.

### Added
- Added `UIManagerTests` PlayMode regression tests covering cached view reuse and `CloseAll()` cleanup.
- Added `Documentation~/DEBUG_CONSOLE_GUIDE.md` tutorial for Debug Console autocomplete, aliases, and quick actions.

## [1.3.0]

### Added
- **Debug Console Argument Autocomplete**: Added `[ConsoleSuggestion("key")]` attribute and `DebugConsole.RegisterSuggestionProvider` / `UnregisterSuggestionProvider`, plus automatic built-in suggestions for `enum` and `bool` parameters.
- **Inline Parameter Signature Hints**: `DebugConsoleView` now displays live command signatures with the active parameter highlighted as you type.
- **Fuzzy & Quoted Autocomplete**: Added `DebugConsole.AnalyzeInput`, `FilterSuggestions` (`StartsWith` prioritized before `Contains`), and `FormatSuggestionToken` (auto-quotes suggestions containing spaces).
- **Clickable Suggestion Pills & Quick-Actions Bar**: Added `[ConsoleQuickAction("Label", "command")]`, `PinCommand` / `UnpinCommand` (persisted via `PlayerPrefs`), clickable autocomplete pills, and a 1-click Quick-Actions bar in `DebugConsoleView`.
- **Command Aliases**: Added `Aliases` support to `[ConsoleCommand]` and `DebugConsole.RegisterCommand`, with deduplicated alias display in `help` (including built-in `?` and `cls`).
- **Automated Tests & UPM Sample**: Added `Tests/Editor` (`StatTests`, `SaveMigrationRegistryTests`, `DebugConsoleParserTests`), `Tests/Runtime` (`StatControllerTests`, `SaveManagerTests`), and importable `Samples~/IncrementalGame` sample.
- **CI & Repo Guardrails**: Added GitHub Actions UPM validation workflow (`.github/workflows/validate-package.yml`) checking JSON validity, `.meta` completeness, and release tag/version parity, plus expanded `.gitignore`.

### Changed
- Guarded `DebugConsole.InitializeOnLoad()` with `#if UNITY_EDITOR || DEVELOPMENT_BUILD` so it does not auto-spawn in production release builds.

### Fixed
- Fixed `DivideByZeroException` in `DebugConsoleView.HandleTabKey` when Tab-completing a 0-parameter command.
- Fixed `DebugConsoleView` scroll log clipping and invisible text by adding `ContentSizeFitter` to `ScrollLog/Content` and replacing `Image` + `Mask` (0 alpha) on `Viewport` with `RectMask2D`.
- Fixed root `RectTransform` stretching in `DebugConsoleView.AssembleRuntimeUI` and `UIFrameworkDashboard.CreatePrefabForView`.

## [1.2.2]

### Changed
- Updated minimum Unity version in `package.json` from `2021.3` to `6000.0` to match Unity 6 APIs (`FindFirstObjectByType`, `com.unity.ugui` 2.0).
- Added missing `com.unity.ugui` (`2.0.0`) dependency to `package.json`.
- Cleaned up assembly definition references: removed unnecessary `Newtonsoft.Json` entry from `Ravars.Core.Runtime.asmdef` and unused `Unity.InputSystem` reference from `Ravars.Core.Editor.asmdef`.
- Updated `RAVARS_NETCODE` `versionDefines` expression to `2.0.0` for Netcode for GameObjects 2.x compatibility and `RAVARS_INPUT_SYSTEM` expression to `""`.
- Updated default `PlayToolConfig.scenesDirectory` to `Assets/Scenes` and renamed `Documentation~/UI_FRAMEWORK_GUIDE.md` title to `Ravars Core - UI Framework Guide`.

### Added
- Added `README.md`, `CHANGELOG.md`, and `LICENSE.md`.

## [1.2.1]

### Changed
- Applied `Singleton<T>` pattern to `StatController` and `UpgradeController`.

## [1.2.0]

### Added
- ScriptableObject-based stat upgrade system (`StatUpgradeSO`, `UpgradeController`, `UpgradeControllerEditor`, `StatUpgradeShopUI`).

## [1.1.0]

### Added
- Stats controller system (`Stat`, `StatDefinition`, `StatModifier`, `StatController`, `StatControllerEditor`).
- Tracked Unity `.meta` files for UPM GUID stability.

## [1.0.0]

### Added
- Initial release with UI Framework, Debug Console, Save System, Singleton/NetworkSingleton utilities, and Play Tool window.
