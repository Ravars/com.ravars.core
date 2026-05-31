# Mad Smith - Advanced UI Framework Guide

This framework implements a **Hybrid Agnostic UI Architecture**, focused on reducing verbosity, improving scalability, and providing native support for both Mouse/Keyboard and Gamepad.

---

## 🚀 The 3-Step Workflow

### 1. Create the Script
Inherit from `UIView` instead of `MonoBehaviour`. Use the `[UIWindow]` attribute to define its metadata.

```csharp
using Ravars.Core.UI;

// [UIWindow(ResourcePath, Layer, DestroyOnClose)]
[UIWindow("UI/InventoryMenu", UILayer.Windows, true)]
public class InventoryUI : UIView
{
    public override void Initialize()
    {
        // Equivalent to Awake/Start. Use this for button listeners.
    }

    public override void Show() 
    {
        base.Show();
        // Trigger animations or SFX here
    }
}
```

### 2. Prepare the Prefab
1. Create your UI Panel in Unity.
2. Attach your script (e.g., `InventoryUI`) to the root of the prefab.
3. Ensure a `CanvasGroup` is attached (the system will add one automatically if missing).
4. Save the prefab in `Assets/Resources/UI/` with the name matching your attribute path (e.g., `InventoryMenu`).

### 3. Call from Anywhere
No references needed in the Inspector. Simply use the Generic API:

```csharp
// To Open
UIManager.Instance.Open<InventoryUI>();

// To Close
UIManager.Instance.Close<InventoryUI>();
```

---

## 🏗 Understanding UILayers

The system uses **Semantic Layers** to decide how panels overlap and behave.

| Layer | Priority | Strategy | Behavior | Use Case |
| :--- | :--- | :--- | :--- | :--- |
| **Background** | -100 | Singleton | Always at the bottom. | 3D Animated Menus, Vignettes. |
| **GameplayHUD** | 0 | Persistent | Stays visible behind windows. | Health bars, Mini-map, Timers. |
| **Windows** | 100 | **Swap** | Opening a new one **hides** the previous. | Main Menu, Options, Inventory. |
| **Overlays** | 200 | **Additive** | Stacks on top of everything. | Pause Menu, Confirm Dialogs. |
| **SystemCritical**| 500 | Queue | Forced priority. | Loading screens, Connection errors. |

---

## 🎮 Input Management

The `InputStateMonitor` automatically handles the switch between Mouse and Gamepad.

- **Gamepad Mode**: Automatically hides the hardware cursor and locks it to the center. This prevents the "Ghost Cursor" from accidentally hovering over background buttons while you navigate a menu with a joystick.
- **Mouse Mode**: Restores the cursor and enables free movement.

---

## 💡 Best Practices

1. **DestroyOnClose**: Set to `true` for heavy menus (like a Shop with many icons) and `false` for menus that open/close frequently (like a Pause menu) to avoid instantiation spikes.
2. **Canvas Splitting**: For better performance, avoid putting the HUD and Windows in the same root Canvas. The `UIManager` containers handle this by keeping layers separated.
3. **Clean Teardown**: Always use `UIManager.Instance.Close<T>()` instead of `Destroy(gameObject)` to ensure the internal stacks and layers are updated correctly.
