using UnityEngine;

namespace Ravars.Core.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIView : MonoBehaviour
    {
        private CanvasGroup _canvasGroup;
        protected CanvasGroup CanvasGroup => _canvasGroup ??= GetComponent<CanvasGroup>();

        public virtual void Initialize() { }

        public virtual void Show()
        {
            gameObject.SetActive(true);
            CanvasGroup.alpha = 1;
            CanvasGroup.blocksRaycasts = true;
            CanvasGroup.interactable = true;
        }

        public virtual void Hide()
        {
            CanvasGroup.alpha = 0;
            CanvasGroup.blocksRaycasts = false;
            CanvasGroup.interactable = false;
            gameObject.SetActive(false);
        }

        public virtual void OnFocusGained() { }
        public virtual void OnFocusLost() { }
    }
}
