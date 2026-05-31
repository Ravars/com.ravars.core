namespace Ravars.Core.UI
{
    public enum UILayer
    {
        Background = 0,     // Priority -100, Singleton
        GameplayHUD = 1,    // Priority 0, Persistent
        Windows = 2,        // Priority 100, Stack with Swap
        Overlays = 3,       // Priority 200, Stack Additive
        SystemCritical = 4  // Priority 500, Queue
    }
}
