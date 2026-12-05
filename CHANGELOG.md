# Changelog

All notable changes to `com.ravars.core` will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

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
