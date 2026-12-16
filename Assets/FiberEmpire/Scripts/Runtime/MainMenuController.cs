using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FiberEmpire
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private Font _font;
        private Canvas _canvas;

        private void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildMenu();
        }

        private void BuildMenu()
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(eventSystem);

            var canvasObject = new GameObject("Main Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var background = Panel("Background", canvasObject.transform, new Color(0.018f, 0.035f, 0.06f), Vector2.zero, Vector2.one);
            var right = Panel("Atmosphere", background.transform, new Color(0.025f, 0.16f, 0.24f, 0.92f),
                new Vector2(0.43f, 0f), Vector2.one);
            var glow = Panel("Fiber Accent", right.transform, new Color(0.02f, 0.68f, 0.95f, 0.85f),
                new Vector2(0.08f, 0.18f), new Vector2(0.082f, 0.82f));

            var left = Panel("Menu Surface", background.transform, new Color(0.025f, 0.045f, 0.07f, 0.98f),
                new Vector2(0.055f, 0.08f), new Vector2(0.40f, 0.92f));
            Label(left.transform, "FIBERNET  /  OPERATOR SIMULATOR", 18, new Color(0.25f, 0.72f, 0.94f),
                new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.91f), FontStyle.Bold);
            Label(left.transform, "FIBER\nEMPIRE", 76, Color.white,
                new Vector2(0.08f, 0.59f), new Vector2(0.94f, 0.83f), FontStyle.Bold);
            Label(left.transform, "Zbuduj sieć. Rozwijaj firmę. Połącz całe miasto.", 22,
                new Color(0.68f, 0.78f, 0.86f), new Vector2(0.08f, 0.51f), new Vector2(0.94f, 0.59f));

            AddMenuButton(left.transform, "NOWA GRA", 0.39f, true, StartNewGame);
            AddMenuButton(left.transform, "KONTYNUUJ", 0.29f, false, ContinueGame);
            AddMenuButton(left.transform, "USTAWIENIA", 0.19f, false, OpenSettings);
            AddMenuButton(left.transform, "ZAMKNIJ", 0.09f, false, () => Application.Quit());

            Label(right.transform, "FTTH  •  INFRASTRUCTURE  •  NETWORK OPERATIONS", 16,
                new Color(0.53f, 0.77f, 0.88f), new Vector2(0.13f, 0.10f), new Vector2(0.88f, 0.16f));
            Label(right.transform, "THE NEXT\nGENERATION OF\nCONNECTIVITY", 42, Color.white,
                new Vector2(0.15f, 0.58f), new Vector2(0.88f, 0.82f), FontStyle.Bold);
            Label(right.transform, "FIBER EMPIRE  /  EARLY ACCESS", 14,
                new Color(0.40f, 0.65f, 0.76f), new Vector2(0.15f, 0.04f), new Vector2(0.85f, 0.09f));
        }

        private GameObject Panel(string name, Transform parent, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private void Label(Transform parent, string value, int size, Color color, Vector2 min, Vector2 max,
            FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text - " + value.Replace("\n", " "), typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var text = go.GetComponent<Text>();
            text.text = value; text.font = _font; text.fontSize = size;
            text.fontStyle = style; text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void AddMenuButton(Transform parent, string caption, float y, bool primary, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.08f, y); rect.anchorMax = new Vector2(0.92f, y + 0.075f);
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = primary ? new Color(0.02f, 0.34f, 0.52f) : new Color(0.07f, 0.12f, 0.17f);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(go.transform, false);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(24, 0); labelRect.offsetMax = Vector2.zero;
            label.font = _font; label.text = caption; label.fontSize = 21;
            label.fontStyle = FontStyle.Bold; label.color = Color.white;
            label.alignment = TextAnchor.MiddleLeft;
        }

        private void StartNewGame()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            var world = gameObject.AddComponent<GameWorldController>();
            world.Build();
        }

        private void ContinueGame() => StartNewGame();

        private void OpenSettings()
        {
            var panel = Panel("Settings Dialog", _canvas.transform, new Color(0.018f, 0.045f, 0.075f, 0.98f),
                new Vector2(0.31f, 0.22f), new Vector2(0.69f, 0.78f));
            Label(panel.transform, "USTAWIENIA", 34, Color.white, new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.9f), FontStyle.Bold);
            Label(panel.transform, "Grafika: URP / jakość wysoka\nSterowanie: ekran dotykowy\nOrientacja: pozioma\nDźwięk: ustawienia systemowe",
                22, new Color(0.72f, 0.82f, 0.9f), new Vector2(0.1f, 0.32f), new Vector2(0.9f, 0.68f));
            AddMenuButton(panel.transform, "ZAMKNIJ", 0.08f, true, () => Destroy(panel));
        }
    }
}
