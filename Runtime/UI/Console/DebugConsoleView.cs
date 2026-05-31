using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Ravars.Core.UI;

#if RAVARS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ravars.Core.UI
{
    [UIWindow("UI/DebugConsoleView", UILayer.Overlays, false)]
    public class DebugConsoleView : UIView
    {
        [Header("UI References")]
        [SerializeField] private TMP_InputField inputField;
        [SerializeField] private TextMeshProUGUI logText;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TextMeshProUGUI suggestionText;

        private int _historyIndex = -1;
        private List<string> _matches = new List<string>();
        private int _matchIndex = 0;
        private bool _isUpdatingInput = false;

        public override void Initialize()
        {
            base.Initialize();

            // Self-assemble UI if references are missing (plug-and-play fallback)
            if (inputField == null || logText == null || suggestionText == null)
            {
                AssembleRuntimeUI();
            }

            // Register listeners
            inputField.onSubmit.AddListener(OnSubmit);
            inputField.onValueChanged.AddListener(OnInputValueChanged);

            DebugConsole.Instance.OnLogReceived += UpdateLogText;
            
            // Populating initial log
            RefreshLogs();
        }

        private void OnDestroy()
        {
            if (DebugConsole.InstanceExists)
            {
                DebugConsole.Instance.OnLogReceived -= UpdateLogText;
            }
        }

        public override void Show()
        {
            base.Show();
            _historyIndex = -1;
            inputField.text = "";
            suggestionText.text = "";
            inputField.ActivateInputField();
            inputField.Select();
            
            // Reset scroll position to bottom
            Canvas.ForceUpdateCanvases();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private void Update()
        {
            // Focus input field if it loses focus while console is open
            if (gameObject.activeInHierarchy && !inputField.isFocused)
            {
                // Only refocus if user didn't click outside deliberately or is writing
                // inputField.ActivateInputField();
            }

            HandleConsoleKeyboardInputs();
        }

        private void HandleTabKey()
        {
            // Tab: Autocomplete or cycle matches
            if (_matches.Count > 0)
            {
                _isUpdatingInput = true;
                inputField.text = _matches[_matchIndex];
                inputField.caretPosition = inputField.text.Length;
                _isUpdatingInput = false;

                // Cycle to next match for subsequent tab presses
                _matchIndex = (_matchIndex + 1) % _matches.Count;
                UpdateSuggestionsVisual();
            }
            
            // Prevent focus shifting (prevent tab from changing active UI element)
            inputField.ActivateInputField();
        }

        private void HandleUpArrowKey()
        {
            // Up Arrow: History backward
            var history = DebugConsole.Instance.CommandHistory;
            if (history.Count > 0)
            {
                if (_historyIndex == -1)
                {
                    _historyIndex = history.Count - 1;
                }
                else if (_historyIndex > 0)
                {
                    _historyIndex--;
                }

                _isUpdatingInput = true;
                inputField.text = history[_historyIndex];
                inputField.caretPosition = inputField.text.Length;
                _isUpdatingInput = false;
            }
        }

        private void HandleDownArrowKey()
        {
            // Down Arrow: History forward
            var history = DebugConsole.Instance.CommandHistory;
            if (_historyIndex != -1)
            {
                if (_historyIndex < history.Count - 1)
                {
                    _historyIndex++;
                    _isUpdatingInput = true;
                    inputField.text = history[_historyIndex];
                    inputField.caretPosition = inputField.text.Length;
                    _isUpdatingInput = false;
                }
                else
                {
                    _historyIndex = -1;
                    _isUpdatingInput = true;
                    inputField.text = "";
                    _isUpdatingInput = false;
                }
            }
        }

        private void HandleConsoleKeyboardInputs()
        {
#if RAVARS_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.tabKey.wasPressedThisFrame)
            {
                HandleTabKey();
            }
            if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                HandleUpArrowKey();
            }
            if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                HandleDownArrowKey();
            }
#else
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                HandleTabKey();
            }
            if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                HandleUpArrowKey();
            }
            if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                HandleDownArrowKey();
            }
#endif
        }

        private void OnInputValueChanged(string val)
        {
            if (_isUpdatingInput) return;

            _historyIndex = -1; // Reset history index as user started editing

            if (string.IsNullOrEmpty(val))
            {
                _matches.Clear();
                suggestionText.text = "";
                return;
            }

            string typedLower = val.ToLower();
            _matches = DebugConsole.Instance.Commands.Keys
                .Where(cmd => cmd.StartsWith(typedLower))
                .OrderBy(cmd => cmd)
                .ToList();

            _matchIndex = 0;
            UpdateSuggestionsVisual();
        }

        private void UpdateSuggestionsVisual()
        {
            if (_matches.Count == 0)
            {
                suggestionText.text = "";
                return;
            }

            var suggestionStr = new System.Text.StringBuilder("Suggestions: ");
            for (int i = 0; i < _matches.Count; i++)
            {
                if (i == _matchIndex)
                {
                    suggestionStr.Append($"<b><u>{_matches[i]}</u></b>");
                }
                else
                {
                    suggestionStr.Append(_matches[i]);
                }

                if (i < _matches.Count - 1)
                {
                    suggestionStr.Append(" | ");
                }
            }
            suggestionText.text = suggestionStr.ToString();
        }

        private void OnSubmit(string val)
        {
            if (string.IsNullOrEmpty(val)) return;

            DebugConsole.Instance.ExecuteCommand(val);
            inputField.text = "";
            suggestionText.text = "";
            _matches.Clear();
            
            // Re-focus input field
            inputField.ActivateInputField();
            inputField.Select();
        }

        private void UpdateLogText(string newLog)
        {
            if (newLog == null)
            {
                // Cleared
                logText.text = "";
                return;
            }

            logText.text += newLog + "\n";
            
            // Auto scroll to bottom
            Canvas.ForceUpdateCanvases();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private void RefreshLogs()
        {
            var logs = DebugConsole.Instance.LogHistory;
            var text = new System.Text.StringBuilder();
            foreach (var log in logs)
            {
                text.AppendLine(log);
            }
            logText.text = text.ToString();
        }

        public void AssembleRuntimeUI()
        {
            // Semitransparent background panel
            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(transform, false);
            var panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 0.5f);
            panelRect.anchorMax = new Vector2(1f, 1f); // Top half of screen
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            var bgImage = panelGo.GetComponent<Image>();
            bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);

            // Create ScrollRect
            var scrollGo = new GameObject("ScrollLog", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(panelGo.transform, false);
            var scrollRectTrans = scrollGo.GetComponent<RectTransform>();
            scrollRectTrans.anchorMin = new Vector2(0.02f, 0.25f);
            scrollRectTrans.anchorMax = new Vector2(0.98f, 0.95f);
            scrollRectTrans.offsetMin = Vector2.zero;
            scrollRectTrans.offsetMax = Vector2.zero;

            scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;

            // Viewport
            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRect = viewportGo.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportGo.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            viewportGo.GetComponent<Mask>().showMaskGraphic = false;
            scrollRect.viewport = viewportRect;

            // Log Content Text
            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(TextMeshProUGUI));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 0f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            logText = contentGo.GetComponent<TextMeshProUGUI>();
            logText.fontSize = 16;
            logText.color = Color.white;
            logText.alignment = TextAlignmentOptions.BottomLeft;
            logText.textWrappingMode = TextWrappingModes.Normal;
            scrollRect.content = contentRect;

            // Create InputField GameObject
            var inputGo = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inputGo.transform.SetParent(panelGo.transform, false);
            var inputRect = inputGo.GetComponent<RectTransform>();
            inputRect.anchorMin = new Vector2(0.02f, 0.08f);
            inputRect.anchorMax = new Vector2(0.98f, 0.2f);
            inputRect.offsetMin = Vector2.zero;
            inputRect.offsetMax = Vector2.zero;

            var inputBg = inputGo.GetComponent<Image>();
            inputBg.color = new Color(0.15f, 0.15f, 0.15f, 1f);

            // Input Text Viewport
            var textAreaGo = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textAreaGo.transform.SetParent(inputGo.transform, false);
            var textAreaRect = textAreaGo.GetComponent<RectTransform>();
            textAreaRect.anchorMin = Vector2.zero;
            textAreaRect.anchorMax = Vector2.one;
            textAreaRect.offsetMin = new Vector2(10f, 5f);
            textAreaRect.offsetMax = new Vector2(-10f, -5f);

            // Input Text Component
            var textInputGo = new GameObject("TextInput", typeof(RectTransform), typeof(TextMeshProUGUI));
            textInputGo.transform.SetParent(textAreaGo.transform, false);
            var textInputRect = textInputGo.GetComponent<RectTransform>();
            textInputRect.anchorMin = Vector2.zero;
            textInputRect.anchorMax = Vector2.one;
            textInputRect.offsetMin = Vector2.zero;
            textInputRect.offsetMax = Vector2.zero;

            var textInputText = textInputGo.GetComponent<TextMeshProUGUI>();
            textInputText.fontSize = 16;
            textInputText.color = Color.white;
            textInputText.alignment = TextAlignmentOptions.MidlineLeft;

            inputField = inputGo.GetComponent<TMP_InputField>();
            inputField.textViewport = textAreaRect;
            inputField.textComponent = textInputText;

            // Autocomplete Suggestion Area
            var suggestGo = new GameObject("Suggestions", typeof(RectTransform), typeof(TextMeshProUGUI));
            suggestGo.transform.SetParent(panelGo.transform, false);
            var suggestRect = suggestGo.GetComponent<RectTransform>();
            suggestRect.anchorMin = new Vector2(0.02f, 0.01f);
            suggestRect.anchorMax = new Vector2(0.98f, 0.07f);
            suggestRect.offsetMin = Vector2.zero;
            suggestRect.offsetMax = Vector2.zero;

            suggestionText = suggestGo.GetComponent<TextMeshProUGUI>();
            suggestionText.fontSize = 14;
            suggestionText.color = new Color(0.7f, 0.7f, 0.7f, 1f);
            suggestionText.alignment = TextAlignmentOptions.MidlineLeft;
            suggestionText.textWrappingMode = TextWrappingModes.Normal;
        }
    }
}
