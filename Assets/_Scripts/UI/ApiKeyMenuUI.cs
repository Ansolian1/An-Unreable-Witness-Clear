using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ApiKeyMenuUI : MonoBehaviour
{
    private TMP_InputField _input;
    private TMP_Text _status;
    private Button _saveButton;
    private TMP_FontAsset _font;
    private Action<bool> _onAvailabilityChanged;
    private bool _lastHasKey;

    public bool HasKey => ApiKeyProvider.HasKey;

    public void Initialize(Transform parent, Action<bool> onAvailabilityChanged)
    {
        _onAvailabilityChanged = onAvailabilityChanged;

        var sample = parent.GetComponentInChildren<TMP_Text>(true);
        if (sample != null) _font = sample.font;

        Build(parent);
        Refresh();
        _lastHasKey = HasKey;
        _onAvailabilityChanged?.Invoke(_lastHasKey);
    }

    private void Build(Transform parent)
    {
        CreateText(parent, "ApiKeyLabel", "API-ключ", new Vector2(0f, -110f), new Vector2(430f, 26f), 18f, TextAlignmentOptions.Left);

        _input = CreateInput(parent, new Vector2(0f, -145f), new Vector2(430f, 40f));
        _input.onEndEdit.AddListener(OnInputEndEdit);

        _saveButton = CreateButton(parent, "ApiKeySaveButton", "Сохранить ключ", new Vector2(0f, -192f), new Vector2(430f, 36f));
        _saveButton.onClick.AddListener(OnSaveClicked);

        _status = CreateText(parent, "ApiKeyStatus", "", new Vector2(0f, -238f), new Vector2(540f, 52f), 16f, TextAlignmentOptions.Center);
    }

    private void Refresh()
    {
        bool hasKey = ApiKeyProvider.HasKey;

        var placeholder = _input.placeholder as TMP_Text;
        if (placeholder != null)
            placeholder.text = hasKey ? "Ключ уже задан (можно заменить)" : "Введите API-ключ...";

        if (hasKey)
        {
            _status.text = "";
        }
        else
        {
            _status.text = "API-ключ не найден. Введите ключ, чтобы начать игру.";
            _status.color = new Color(1f, 0.35f, 0.35f);
        }
    }

    private void OnInputEndEdit(string value)
    {
        if (!string.IsNullOrWhiteSpace(value)) ApplyKey(value);
    }

    private void OnSaveClicked()
    {
        ApplyKey(_input.text);
    }

    private void ApplyKey(string value)
    {
        value = (value ?? "").Trim();

        if (value.Length == 0)
        {
            if (!ApiKeyProvider.HasKey)
            {
                _status.text = "Введите API-ключ, чтобы начать игру.";
                _status.color = new Color(1f, 0.35f, 0.35f);
            }
            else
            {
                Refresh();
            }
            return;
        }

        if (ApiKeyProvider.Save(value))
        {
            _input.text = "";
            var placeholder = _input.placeholder as TMP_Text;
            if (placeholder != null) placeholder.text = "Ключ уже задан (можно заменить)";
            _status.text = "Ключ сохранён.";
            _status.color = new Color(0.45f, 0.9f, 0.55f);
            NotifyAvailability(ApiKeyProvider.HasKey);
        }
        else
        {
            _status.text = "Не удалось сохранить ключ. Проверьте права на запись.";
            _status.color = new Color(1f, 0.35f, 0.35f);
        }
    }

    private void NotifyAvailability(bool hasKey)
    {
        if (_lastHasKey == hasKey) return;
        _lastHasKey = hasKey;
        _onAvailabilityChanged?.Invoke(hasKey);
    }

    private TMP_Text CreateText(Transform parent, string name, string content, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var text = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private TMP_Text CreateStretchedText(Transform parent, string name, string content, float fontSize, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var text = go.AddComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private TMP_InputField CreateInput(Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject("ApiKeyInput", typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.10f, 0.11f, 0.14f, 0.95f);

        var input = go.AddComponent<TMP_InputField>();
        input.targetGraphic = bg;
        input.transition = Selectable.Transition.ColorTint;

        var areaGo = new GameObject("Text Area", typeof(RectTransform));
        var areaRt = areaGo.GetComponent<RectTransform>();
        areaRt.SetParent(go.transform, false);
        areaRt.anchorMin = Vector2.zero;
        areaRt.anchorMax = Vector2.one;
        areaRt.offsetMin = new Vector2(10f, 4f);
        areaRt.offsetMax = new Vector2(-10f, -4f);
        areaGo.AddComponent<RectMask2D>();

        var placeholder = CreateStretchedText(areaGo.transform, "Placeholder", "Введите API-ключ...", 18f, TextAlignmentOptions.MidlineLeft);
        placeholder.color = new Color(1f, 1f, 1f, 0.35f);
        placeholder.fontStyle = FontStyles.Italic;

        var text = CreateStretchedText(areaGo.transform, "Text", "", 18f, TextAlignmentOptions.MidlineLeft);
        text.color = Color.white;
        text.richText = false;

        input.textViewport = areaRt;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = TMP_InputField.ContentType.Standard;
        input.characterLimit = 256;
        input.caretWidth = 2;
        input.customCaretColor = true;
        input.caretColor = Color.white;
        return input;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.color = new Color(0.22f, 0.34f, 0.52f, 1f);

        var button = go.AddComponent<Button>();
        button.targetGraphic = img;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.9f, 1f, 1f);
        colors.pressedColor = new Color(0.7f, 0.75f, 0.85f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        button.colors = colors;

        CreateStretchedText(go.transform, "Label", label, 18f, TextAlignmentOptions.Center);
        return button;
    }
}
