using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#if RAVARS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Ravars.Core.UI
{
    [UIWindow("UI/DebugConsoleView", UILayer.Overlays, false)]
    public class DebugConsoleView : UIView
    {
        private const int MaxSuggestionPills = 8;

        [Header("UI References")]
        [SerializeField] private TMP_InputField inputField;
        [SerializeField] private TextMeshProUGUI logText;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TextMeshProUGUI suggestionText;

        [Header("Optional Interactive Bars")]
        [SerializeField] private RectTransform suggestionPillsContainer;
        [SerializeField] private RectTransform quickActionsContainer;
        [SerializeField] private Button pinButton;

        private int _historyIndex = -1;
        private List<string> _matches = new List<string>();
        private int _matchIndex = 0;
        private bool _isUpdatingInput = false;

        private DebugConsole.InputTokenContext _currentContext;
        private DebugConsole.ConsoleCommand _activeCommand;

        public override void Initialize()
        {
            base.Initialize();

            // Self-assemble UI if core references are missing (plug-and-play fallback)
            if (inputField == null || logText == null || suggestionText == null)
            {
                AssembleRuntimeUI();
            }

            // Register listeners
            inputField.onSubmit.AddListener(OnSubmit);
            inputField.onValueChanged.AddListener(OnInputValueChanged);

            if (pinButton != null)
            {
                pinButton.onClick.AddListener(OnPinButtonClicked);
            }

            DebugConsole.Instance.OnLogReceived += UpdateLogText;
            DebugConsole.Instance.OnQuickActionsChanged += RefreshQuickActions;

            RefreshLogs();
            RefreshQuickActions();
            ClearSuggestionPills();
        }

        private void OnDestroy()
        {
            if (DebugConsole.InstanceExists)
            {
                DebugConsole.Instance.OnLogReceived -= UpdateLogText;
                DebugConsole.Instance.OnQuickActionsChanged -= RefreshQuickActions;
            }
        }

        public override void Show()
        {
            base.Show();
            _historyIndex = -1;
            _matches.Clear();
            _activeCommand = null;

            _isUpdatingInput = true;
            inputField.text = "";
            _isUpdatingInput = false;

            suggestionText.text = "";
            ClearSuggestionPills();
            RefreshQuickActions();

            inputField.ActivateInputField();
            inputField.Select();

            Canvas.ForceUpdateCanvases();
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private void Update()
        {
            HandleConsoleKeyboardInputs();
        }

        private void HandleTabKey()
        {
            if (_matches.Count > 0)
            {
                bool singleMatch = _matches.Count == 1;
                string selected = _matches[_matchIndex];
                ApplySuggestion(selected, appendTrailingSpace: singleMatch);

                // Only cycle when multiple matches remain (singleMatch re-evaluates the next token)
                if (!singleMatch && _matches.Count > 0)
                {
                    _matchIndex = (_matchIndex + 1) % _matches.Count;
                    UpdateSuggestionsVisual();
                }
            }

            // Prevent Tab from shifting focus away from the input field
            inputField.ActivateInputField();
        }

        private void ApplySuggestion(string suggestion, bool appendTrailingSpace)
        {
            string currentText = inputField.text ?? string.Empty;
            int start = Mathf.Clamp(_currentContext.TokenStartIndex, 0, currentText.Length);
            string prefix = currentText.Substring(0, start);
            string formatted = _currentContext.IsCompletingCommand
                ? suggestion
                : DebugConsole.FormatSuggestionToken(suggestion);

            string result = prefix + formatted + (appendTrailingSpace ? " " : string.Empty);

            _isUpdatingInput = true;
            inputField.text = result;
            inputField.caretPosition = result.Length;
            _isUpdatingInput = false;

            if (appendTrailingSpace)
            {
                // Re-evaluate context so signature hints & next argument suggestions appear immediately
                OnInputValueChanged(result);
            }
        }

        private void HandleUpArrowKey()
        {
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
                OnInputValueChanged(inputField.text);
            }
        }

        private void HandleDownArrowKey()
        {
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
                    OnInputValueChanged(inputField.text);
                }
                else
                {
                    _historyIndex = -1;
                    _isUpdatingInput = true;
                    inputField.text = "";
                    _isUpdatingInput = false;
                    OnInputValueChanged(string.Empty);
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

            _historyIndex = -1;
            _activeCommand = null;

            if (string.IsNullOrEmpty(val))
            {
                _matches.Clear();
                suggestionText.text = "";
                ClearSuggestionPills();
                return;
            }

            _currentContext = DebugConsole.AnalyzeInput(val);

            if (_currentContext.IsCompletingCommand)
            {
                _matches = DebugConsole.Instance.GetCommandSuggestions(_currentContext.CurrentToken);
            }
            else if (DebugConsole.Instance.Commands.TryGetValue(_currentContext.CommandToken, out var command))
            {
                _activeCommand = command;
                var parameters = command.Method.GetParameters();
                if (_currentContext.ActiveArgIndex >= 0 && _currentContext.ActiveArgIndex < parameters.Length)
                {
                    _matches = DebugConsole.Instance.GetSuggestionsForParameter(
                        parameters[_currentContext.ActiveArgIndex],
                        _currentContext.CurrentToken
                    );
                }
                else
                {
                    _matches.Clear();
                }
            }
            else
            {
                _matches.Clear();
            }

            _matchIndex = 0;
            UpdateSuggestionsVisual();
            RefreshSuggestionPills();
        }

        private void UpdateSuggestionsVisual()
        {
            var sb = new StringBuilder();

            if (_activeCommand != null)
            {
                sb.Append(DebugConsole.FormatSignatureHint(_activeCommand, _currentContext.ActiveArgIndex));
            }

            if (_matches.Count > 0)
            {
                if (sb.Length > 0)
                {
                    sb.Append("   <color=#888888>|</color>   ");
                }
                else
                {
                    sb.Append("Suggestions: ");
                }

                int displayCount = Mathf.Min(_matches.Count, MaxSuggestionPills);
                for (int i = 0; i < displayCount; i++)
                {
                    if (i == _matchIndex)
                    {
                        sb.Append($"<color=#7DD3FC><b><u>{_matches[i]}</u></b></color>");
                    }
                    else
                    {
                        sb.Append(_matches[i]);
                    }

                    if (i < displayCount - 1)
                    {
                        sb.Append(" | ");
                    }
                }

                if (_matches.Count > displayCount)
                {
                    sb.Append($" (+{_matches.Count - displayCount} more)");
                }
            }

            suggestionText.text = sb.ToString();
        }

        private void RefreshSuggestionPills()
        {
            if (suggestionPillsContainer == null) return;

            ClearSuggestionPills();

            if (_matches.Count == 0)
            {
                suggestionPillsContainer.gameObject.SetActive(false);
                return;
            }

            suggestionPillsContainer.gameObject.SetActive(true);
            int count = Mathf.Min(_matches.Count, MaxSuggestionPills);

            for (int i = 0; i < count; i++)
            {
                string matchValue = _matches[i];
                var pillBtn = CreateBarButton(
                    suggestionPillsContainer,
                    matchValue,
                    new Color(0.20f, 0.30f, 0.42f, 0.95f),
                    Color.white,
                    13
                );
                pillBtn.onClick.AddListener(() =>
                {
                    ApplySuggestion(matchValue, appendTrailingSpace: true);
                    inputField.ActivateInputField();
                });
            }
        }

        private void ClearSuggestionPills()
        {
            if (suggestionPillsContainer == null) return;
            for (int i = suggestionPillsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(suggestionPillsContainer.GetChild(i).gameObject);
            }
            suggestionPillsContainer.gameObject.SetActive(false);
        }

        private void RefreshQuickActions()
        {
            if (quickActionsContainer == null || !DebugConsole.InstanceExists) return;

            for (int i = quickActionsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(quickActionsContainer.GetChild(i).gameObject);
            }

            var actions = DebugConsole.Instance.QuickActions;
            if (actions.Count == 0)
            {
                quickActionsContainer.gameObject.SetActive(false);
                return;
            }

            quickActionsContainer.gameObject.SetActive(true);
            foreach (var action in actions)
            {
                string cmd = action.Command;
                Color bg = action.IsPinned
                    ? new Color(0.28f, 0.24f, 0.38f, 0.95f)
                    : new Color(0.18f, 0.34f, 0.26f, 0.95f);

                var btn = CreateBarButton(quickActionsContainer, action.Label, bg, Color.white, 13);
                btn.onClick.AddListener(() =>
                {
                    DebugConsole.Instance.ExecuteCommand(cmd);
                    inputField.ActivateInputField();
                });

                if (action.IsPinned)
                {
                    var unpinBtn = CreateBarButton(quickActionsContainer, "x", new Color(0.45f, 0.18f, 0.18f, 0.95f), Color.white, 12, fixedWidth: 22f);
                    unpinBtn.onClick.AddListener(() => DebugConsole.Instance.UnpinCommand(cmd));
                }
            }
        }

        private void OnPinButtonClicked()
        {
            if (!DebugConsole.InstanceExists) return;

            string candidate = inputField != null ? inputField.text.Trim() : string.Empty;
            if (string.IsNullOrEmpty(candidate) && DebugConsole.Instance.CommandHistory.Count > 0)
            {
                candidate = DebugConsole.Instance.CommandHistory[DebugConsole.Instance.CommandHistory.Count - 1];
            }

            if (!string.IsNullOrEmpty(candidate))
            {
                DebugConsole.Instance.PinCommand(candidate);
            }

            inputField.ActivateInputField();
        }

        private void OnSubmit(string val)
        {
            if (string.IsNullOrEmpty(val)) return;

            DebugConsole.Instance.ExecuteCommand(val);

            _isUpdatingInput = true;
            inputField.text = "";
            _isUpdatingInput = false;

            suggestionText.text = "";
            _matches.Clear();
            _activeCommand = null;
            ClearSuggestionPills();

            inputField.ActivateInputField();
            inputField.Select();
        }

        private void UpdateLogText(string newLog)
        {
            if (newLog == null)
            {
                logText.text = "";
                return;
            }

            logText.text += newLog + "\n";

            if (scrollRect != null && scrollRect.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private void RefreshLogs()
        {
            var logs = DebugConsole.Instance.LogHistory;
            var text = new StringBuilder();
            foreach (var log in logs)
            {
                text.AppendLine(log);
            }
            logText.text = text.ToString();
        }

        private static Button CreateBarButton(Transform parent, string label, Color bgColor, Color textColor, int fontSize, float fixedWidth = -1f)
        {
            var go = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.color = bgColor;

            var layoutElem = go.GetComponent<LayoutElement>();
            layoutElem.minHeight = 24f;
            if (fixedWidth > 0f)
            {
                layoutElem.minWidth = fixedWidth;
                layoutElem.preferredWidth = fixedWidth;
            }
            else
            {
                layoutElem.minWidth = 48f;
            }

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 2f);
            textRect.offsetMax = new Vector2(-8f, -2f);

            var tmp = textGo.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;

            if (fixedWidth <= 0f)
            {
                layoutElem.preferredWidth = Mathf.Max(60f, label.Length * (fontSize * 0.62f) + 20f);
            }

            return go.GetComponent<Button>();
        }

        private static RectTransform CreateHorizontalBar(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            return rect;
        }

        public void AssembleRuntimeUI()
        {
            // Stretch root RectTransform to fill its parent layer container
            var rootRect = GetComponent<RectTransform>();
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
                rootRect.pivot = new Vector2(0.5f, 0.5f);
            }

            // Semitransparent background panel
            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(transform, false);
            var panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 0.45f);
            panelRect.anchorMax = new Vector2(1f, 1f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            var bgImage = panelGo.GetComponent<Image>();
            bgImage.color = new Color(0.1f, 0.1f, 0.1f, 0.88f);

            // Top Quick-Actions Bar
            quickActionsContainer = CreateHorizontalBar(
                panelGo.transform,
                "QuickActionsBar",
                new Vector2(0.02f, 0.90f),
                new Vector2(0.98f, 0.98f)
            );

            // ScrollLog
            var scrollGo = new GameObject("ScrollLog", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(panelGo.transform, false);
            var scrollRectTrans = scrollGo.GetComponent<RectTransform>();
            scrollRectTrans.anchorMin = new Vector2(0.02f, 0.30f);
            scrollRectTrans.anchorMax = new Vector2(0.98f, 0.89f);
            scrollRectTrans.offsetMin = Vector2.zero;
            scrollRectTrans.offsetMax = Vector2.zero;

            scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;

            var viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            var viewportRect = viewportGo.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            scrollRect.viewport = viewportRect;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(1f, 0f);
            contentRect.pivot = new Vector2(0.5f, 0f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            var contentFitter = contentGo.GetComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            logText = contentGo.GetComponent<TextMeshProUGUI>();
            logText.fontSize = 16;
            logText.color = Color.white;
            logText.alignment = TextAlignmentOptions.BottomLeft;
            logText.textWrappingMode = TextWrappingModes.Normal;
            scrollRect.content = contentRect;

            // Clickable Suggestion Pills Bar (above InputField)
            suggestionPillsContainer = CreateHorizontalBar(
                panelGo.transform,
                "SuggestionPillsBar",
                new Vector2(0.02f, 0.21f),
                new Vector2(0.98f, 0.29f)
            );

            // InputField
            var inputGo = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            inputGo.transform.SetParent(panelGo.transform, false);
            var inputRect = inputGo.GetComponent<RectTransform>();
            inputRect.anchorMin = new Vector2(0.02f, 0.10f);
            inputRect.anchorMax = new Vector2(0.89f, 0.20f);
            inputRect.offsetMin = Vector2.zero;
            inputRect.offsetMax = Vector2.zero;

            var inputBg = inputGo.GetComponent<Image>();
            inputBg.color = new Color(0.15f, 0.15f, 0.15f, 1f);

            var textAreaGo = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textAreaGo.transform.SetParent(inputGo.transform, false);
            var textAreaRect = textAreaGo.GetComponent<RectTransform>();
            textAreaRect.anchorMin = Vector2.zero;
            textAreaRect.anchorMax = Vector2.one;
            textAreaRect.offsetMin = new Vector2(10f, 5f);
            textAreaRect.offsetMax = new Vector2(-10f, -5f);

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

            // Pin Button next to InputField
            var pinGo = new GameObject("PinButton", typeof(RectTransform), typeof(Image), typeof(Button));
            pinGo.transform.SetParent(panelGo.transform, false);
            var pinRect = pinGo.GetComponent<RectTransform>();
            pinRect.anchorMin = new Vector2(0.90f, 0.10f);
            pinRect.anchorMax = new Vector2(0.98f, 0.20f);
            pinRect.offsetMin = Vector2.zero;
            pinRect.offsetMax = Vector2.zero;
            pinGo.GetComponent<Image>().color = new Color(0.28f, 0.24f, 0.38f, 1f);

            var pinLabelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            pinLabelGo.transform.SetParent(pinGo.transform, false);
            var pinLabelRect = pinLabelGo.GetComponent<RectTransform>();
            pinLabelRect.anchorMin = Vector2.zero;
            pinLabelRect.anchorMax = Vector2.one;
            pinLabelRect.offsetMin = Vector2.zero;
            pinLabelRect.offsetMax = Vector2.zero;
            var pinTmp = pinLabelGo.GetComponent<TextMeshProUGUI>();
            pinTmp.text = "Pin";
            pinTmp.fontSize = 14;
            pinTmp.color = Color.white;
            pinTmp.alignment = TextAlignmentOptions.Center;

            pinButton = pinGo.GetComponent<Button>();

            // Signature & Autocomplete Hint Area
            var suggestGo = new GameObject("Suggestions", typeof(RectTransform), typeof(TextMeshProUGUI));
            suggestGo.transform.SetParent(panelGo.transform, false);
            var suggestRect = suggestGo.GetComponent<RectTransform>();
            suggestRect.anchorMin = new Vector2(0.02f, 0.01f);
            suggestRect.anchorMax = new Vector2(0.98f, 0.09f);
            suggestRect.offsetMin = Vector2.zero;
            suggestRect.offsetMax = Vector2.zero;

            suggestionText = suggestGo.GetComponent<TextMeshProUGUI>();
            suggestionText.fontSize = 14;
            suggestionText.color = new Color(0.75f, 0.75f, 0.75f, 1f);
            suggestionText.alignment = TextAlignmentOptions.MidlineLeft;
            suggestionText.textWrappingMode = TextWrappingModes.Normal;
        }
    }
}
