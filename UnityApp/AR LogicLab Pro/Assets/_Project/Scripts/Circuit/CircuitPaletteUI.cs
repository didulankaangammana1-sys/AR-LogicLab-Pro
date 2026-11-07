using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ARLogicLab.Circuit
{
    public sealed class CircuitPaletteUI : MonoBehaviour
    {
        public event Action<CircuitPlaceableDefinition> PlaceRequested;
        public event Action WireRequested;
        public event Action ResetRequested;

        private Text statusText;
        private EventSystem eventSystem;

        public void Build(List<CircuitPlaceableDefinition> items)
        {
            EnsureInputSystemEventSystem();
            GameObject canvasObject = new GameObject("Circuit Palette Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080.0f, 1920.0f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject panel = new GameObject("Circuit Palette Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = new Vector2(1.0f, 0.0f);
            panelRect.pivot = new Vector2(0.5f, 0.0f);
            panelRect.sizeDelta = new Vector2(0.0f, 270.0f);
            panelRect.anchoredPosition = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.015f, 0.035f, 0.075f, 0.94f);
            AddSoftShadow(panel);
            CreateTopAccent(panel.transform);

            statusText = CreateText("Circuit Status", panel.transform, 22, TextAnchor.MiddleLeft);
            RectTransform statusRect = statusText.rectTransform;
            statusRect.anchorMin = new Vector2(0.0f, 1.0f);
            statusRect.anchorMax = new Vector2(0.70f, 1.0f);
            statusRect.pivot = new Vector2(0.0f, 1.0f);
            statusRect.sizeDelta = new Vector2(-10.0f, 36.0f);
            statusRect.anchoredPosition = new Vector2(18.0f, -3.0f);

            CreateActionButton("Wire", panel.transform, new Vector2(755.0f, -50.0f), WirePressed);
            CreateActionButton("Reset", panel.transform, new Vector2(930.0f, -50.0f), ResetPressed);
            if (items == null) return;

            const float buttonWidth = 150.0f;
            const float buttonHeight = 72.0f;
            const float gap = 12.0f;
            for (int i = 0; i < items.Count; i++)
            {
                CircuitPlaceableDefinition item = items[i];
                if (item == null || item.prefab == null) continue;
                int rowStart = (i / 6) * 6;
                int rowCount = Mathf.Min(6, items.Count - rowStart);
                int column = i - rowStart;
                float x = -((rowCount - 1) * (buttonWidth + gap)) * 0.5f + column * (buttonWidth + gap);
                float y = i < 6 ? 158.0f : 72.0f;
                CreatePlaceButton(item, panel.transform, new Vector2(x, y), buttonWidth, buttonHeight);
            }
        }

        public void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }

        private void EnsureInputSystemEventSystem()
        {
            eventSystem = EventSystem.current;
            if (eventSystem == null) eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
                eventSystem = new GameObject("Circuit UI EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

            StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacyModule != null) Destroy(legacyModule);
            InputSystemUIInputModule module = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (module == null) module = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        private void CreatePlaceButton(CircuitPlaceableDefinition item, Transform parent, Vector2 position, float width, float height)
        {
            GameObject buttonObject = new GameObject(item.displayName + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.0f);
            rect.anchorMax = new Vector2(0.5f, 0.0f);
            rect.pivot = new Vector2(0.5f, 0.0f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = position;
            Image image = buttonObject.GetComponent<Image>();
            image.color = GetButtonColor(item.kind);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonPolish(button, image.color);
            button.onClick.AddListener(delegate
            {
                Action<CircuitPlaceableDefinition> handler = PlaceRequested;
                if (handler != null) handler(item);
            });

            Text label = CreateText("Label", buttonObject.transform, 20, TextAnchor.MiddleCenter);
            label.text = item.displayName;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(5.0f, 4.0f);
            label.rectTransform.offsetMax = new Vector2(-5.0f, -4.0f);
        }

        private void CreateActionButton(string label, Transform parent, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1.0f);
            rect.anchorMax = new Vector2(0.5f, 1.0f);
            rect.pivot = new Vector2(0.5f, 1.0f);
            rect.sizeDelta = new Vector2(150.0f, 44.0f);
            rect.anchoredPosition = position;
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.08f, 0.55f, 0.72f, 1.0f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonPolish(button, image.color);
            button.onClick.AddListener(action);
            Text text = CreateText("Label", buttonObject.transform, 20, TextAnchor.MiddleCenter);
            text.text = label;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
        }

        private Text CreateText(string name, Transform parent, int fontSize, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            Text text = textObject.GetComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private void ApplyButtonPolish(Button button, Color baseColor)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = baseColor;
            colors.highlightedColor = Color.Lerp(baseColor, Color.white, 0.16f);
            colors.pressedColor = Color.Lerp(baseColor, Color.black, 0.16f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            AddSoftShadow(button.gameObject);
        }

        private void AddSoftShadow(GameObject target)
        {
            Shadow shadow = target.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.0f, 0.0f, 0.0f, 0.28f);
            shadow.effectDistance = new Vector2(0.0f, -4.0f);
            shadow.useGraphicAlpha = true;
        }

        private void CreateTopAccent(Transform parent)
        {
            GameObject accent = new GameObject("Cyan Panel Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(parent, false);
            RectTransform rect = accent.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.0f, 1.0f);
            rect.anchorMax = new Vector2(1.0f, 1.0f);
            rect.pivot = new Vector2(0.5f, 1.0f);
            rect.sizeDelta = new Vector2(0.0f, 4.0f);
            rect.anchoredPosition = Vector2.zero;
            Image image = accent.GetComponent<Image>();
            image.color = new Color(0.05f, 0.66f, 0.82f, 0.95f);
            image.raycastTarget = false;
        }

        private Color GetButtonColor(CircuitPlaceableKind kind)
        {
            switch (kind)
            {
                case CircuitPlaceableKind.InputSwitch: return new Color(0.10f, 0.42f, 0.60f, 1.0f);
                case CircuitPlaceableKind.OutputLed: return new Color(0.04f, 0.48f, 0.62f, 1.0f);
                case CircuitPlaceableKind.HalfAdder: return new Color(0.28f, 0.30f, 0.68f, 1.0f);
                case CircuitPlaceableKind.ConnectionSocket: return new Color(0.20f, 0.36f, 0.48f, 1.0f);
                default: return new Color(0.06f, 0.23f, 0.38f, 1.0f);
            }
        }

        private void WirePressed()
        {
            Action handler = WireRequested;
            if (handler != null) handler();
        }

        private void ResetPressed()
        {
            Action handler = ResetRequested;
            if (handler != null) handler();
        }
    }
}
