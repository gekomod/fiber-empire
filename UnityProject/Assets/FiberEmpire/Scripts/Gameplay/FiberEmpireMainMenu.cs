using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FiberEmpire.Gameplay
{
    // Main menu. All rectangles are given in pixels of the 1672x941 design mock-up.
    public sealed partial class FiberEmpireBootstrap
    {
        private const float DesignWidth = 1672f, DesignHeight = 941f;
        private static readonly Color MenuPanelColor = new Color(.04f, .07f, .11f, .88f);
        private static readonly Color MenuAccentColor = new Color(.10f, .66f, 1f, 1f);
        private readonly Dictionary<string, Sprite> menuSprites = new Dictionary<string, Sprite>();
        private Sprite roundedSprite;
        private GameObject menuDialog;
        private bool confirmNewGame;

        private void BuildMainMenu(Transform canvas)
        {
            confirmNewGame = false;
            menuRoot = Panel("Main menu", canvas, new Color(.03f, .05f, .08f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var art = new GameObject("Menu artwork", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
            art.transform.SetParent(menuRoot.transform, false);
            art.GetComponent<RawImage>().texture = Resources.Load<Texture2D>("FiberEmpire/UI/menu_bg");
            var fitter = art.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;
            var shade = Panel("Left shade", menuRoot.transform, new Color(.02f, .04f, .07f, .55f), Vector2.zero, new Vector2(.27f, 1f), Vector2.zero, Vector2.zero);
            shade.GetComponent<Image>().raycastTarget = false;

            MenuIcon(menuRoot.transform, "swoosh", Color.white, 26, 26, 112, 100);
            MenuText(menuRoot.transform, "<i>Fiber <color=#2AA8FF>Em</color>pire</i>", 62, FontStyle.Bold, TextAnchor.MiddleLeft, 148, 24, 420, 70);
            MenuText(menuRoot.transform, "Symulator firmy internetowej", 26, FontStyle.Normal, TextAnchor.MiddleLeft, 150, 88, 420, 32);

            bool hasSave = PlayerPrefs.HasKey("fe_money");
            MenuRow("play", "Kontynuuj grę", hasSave ? "Ostatni zapis" : "Brak zapisu", 50, 173, 363, 73, true, () => { if (hasSave) StartGame(false); else Toast("Brak zapisu. Wybierz „Nowa gra”."); });
            MenuRow("plus", "Nowa gra", null, 62, 253, 340, 58, false, () =>
            {
                if (hasSave && !confirmNewGame) { confirmNewGame = true; Toast("Dotknij jeszcze raz, aby skasować zapis i zacząć od nowa."); return; }
                StartGame(true);
            });
            MenuRow("folder", "Wczytaj grę", null, 62, 317, 340, 58, false, () => { if (hasSave) StartGame(false); else Toast("Brak zapisanej gry."); });
            MenuRow("gear", "Ustawienia", null, 62, 381, 340, 58, false, ShowSettingsDialog);
            MenuRow("trophy", "Osiągnięcia", null, 63, 445, 339, 58, false, ShowAchievements);
            MenuRow("layers", "Dodatki (DLC)", null, 63, 509, 339, 58, false, () => ShowDialog("DODATKI", "Brak zainstalowanych dodatków."));
            MenuRow("info", "Autorzy", null, 64, 573, 338, 56, false, () => ShowDialog("AUTORZY", "Fiber Empire\n\nTechnik: Microsoft Rocketbox (MIT)\nModele: patrz ASSET_CREDITS.md"));
            MenuRow("power", "Wyjście", null, 64, 633, 338, 57, false, Application.Quit);

            var company = MenuBox(menuRoot.transform, MenuPanelColor, 1019, 19, 637, 84);
            MenuIcon(company.transform.parent, "building", MenuAccentColor, 1040, 36, 52, 52);
            MenuText(menuRoot.transform, "FiberNet Sp. z o.o.", 23, FontStyle.Bold, TextAnchor.MiddleLeft, 1117, 27, 300, 30);
            MenuText(menuRoot.transform, "Poziom " + Level, 17, FontStyle.Normal, TextAnchor.MiddleLeft, 1117, 57, 160, 24);
            MenuBox(menuRoot.transform, new Color(1f, 1f, 1f, .18f), 1117, 85, 301, 8);
            if (xp % 300 > 0) MenuBox(menuRoot.transform, MenuAccentColor, 1117, 85, 301f * (xp % 300) / 300f, 8);
            MenuIcon(menuRoot.transform, "layers", new Color(.45f, .9f, .35f), 1460, 38, 46, 46);
            MenuText(menuRoot.transform, money.ToString("N0") + " zł", 25, FontStyle.Bold, TextAnchor.MiddleRight, 1505, 42, 130, 36);

            MenuTile(0, "building", "Firma", ShowCompany);
            MenuTile(1, "people", "Pracownicy", ShowStaff);
            MenuTile(2, "network", "Sieć (FTTH)", ShowBuildNetwork);
            MenuTile(3, "truck", "Zlecenia", ShowJobs);
            MenuTile(4, "plus", "Sklep", ShowShop);
            MenuTile(5, "coins", "Finanse", ShowFinance);
            MenuTile(6, "chart", "Statystyki", ShowClients);
            MenuTile(7, "star", "Osiągnięcia", ShowAchievements);

            MenuText(menuRoot.transform, "v" + Application.version + " (Early Access)", 14, FontStyle.Normal, TextAnchor.MiddleLeft, 28, 902, 260, 24);
        }

        private void StartGame(bool reset)
        {
            if (reset)
            {
                money = 25000; subscribers = 128; jobs = 0; missionStage = 0;
                xp = 0; staff = 0; vanLevel = 0; oltLevel = 0; orderActive = true; orderId = 0; story = 0; orderStory = 0; serverBuilt = false; owned = 0; blocksWired = 0; blockEntered = 0; carChoice = 0; hqLevel = 1;
                bonusShare = 0f; bonusClients = 0;
                SaveProgress();
            }
            if (menuDialog) Destroy(menuDialog);
            menuDialog = null; confirmNewGame = false; running = false;
            started = true;
            ResetClimb();
            ResetVan();
            jobTime = 0f; shownStaff = -1; customerMission = null; ShowHqLevel();
            dayTimer = 0f;
            player.enabled = false;
            player.transform.position = SpawnPoint;
            player.transform.rotation = Quaternion.identity;
            yaw = 0f; pitch = 8f;
            player.enabled = true;
            menuRoot.SetActive(false);
            gameHud.SetActive(true);
            Notify("Witaj w FiberNet. Idź za żółtą strzałką.", 6);
        }

        private void Toast(string text) { ShowDialog("FIBER EMPIRE", text); }

        private void ShowSettingsDialog()
        {
            ShowDialog("USTAWIENIA", "Liczba klatek: " + Application.targetFrameRate + " FPS");
            MakeMenuButton(menuDialog.transform, soundOn ? "DŹWIĘK: WŁĄCZONY" : "DŹWIĘK: WYŁĄCZONY", new Vector2(.2f, .43f), new Vector2(.8f, .56f), () => { ToggleSound(); ShowSettingsDialog(); });
            MakeMenuButton(menuDialog.transform, "PRZEŁĄCZ 30 / 60 FPS", new Vector2(.2f, .25f), new Vector2(.8f, .4f), () =>
            {
                Application.targetFrameRate = Application.targetFrameRate == 60 ? 30 : 60;
                ShowSettingsDialog();
            });
        }

        private void ShowDialog(string title, string body)
        {
            if (menuDialog) Destroy(menuDialog);
            var host = started ? gameHud.transform : menuRoot.transform;
            menuDialog = Panel("Menu dialog", host, new Color(.03f, .07f, .11f, .97f), new Vector2(.32f, .24f), new Vector2(.68f, .76f), Vector2.zero, Vector2.zero);
            Label(menuDialog.transform, title, 34, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.05f, .8f), new Vector2(.95f, .96f));
            Label(menuDialog.transform, body, 26, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.05f, .42f), new Vector2(.95f, .78f));
            var dialog = menuDialog;
            MakeMenuButton(dialog.transform, "ZAMKNIJ", new Vector2(.3f, .06f), new Vector2(.7f, .2f), () => Destroy(dialog));
        }

        private void MenuRow(string icon, string caption, string subtitle, float x, float y, float w, float h, bool primary, UnityEngine.Events.UnityAction action)
        {
            if (primary) MenuBox(menuRoot.transform, MenuAccentColor, x - 3, y - 3, w + 6, h + 6);
            var box = MenuBox(menuRoot.transform, primary ? new Color(.03f, .25f, .43f, .97f) : MenuPanelColor, x, y, w, h);
            MakeClickable(box, action);
            MenuIcon(menuRoot.transform, icon, primary ? MenuAccentColor : new Color(.75f, .87f, 1f), x + 28, y + h / 2 - 18, 36, 36);
            if (subtitle == null)
                MenuText(menuRoot.transform, caption, 21, FontStyle.Bold, TextAnchor.MiddleLeft, x + 104, y, w - 110, h);
            else
            {
                MenuText(menuRoot.transform, caption, 23, FontStyle.Bold, TextAnchor.MiddleLeft, x + 112, y + 9, w - 120, 32);
                MenuText(menuRoot.transform, subtitle, 15, FontStyle.Normal, TextAnchor.MiddleLeft, x + 112, y + 42, w - 120, 22);
            }
        }

        private void MenuTile(int index, string icon, string caption, UnityEngine.Events.UnityAction action)
        {
            float x = 299 + index * 134.4f;
            MakeClickable(MenuBox(menuRoot.transform, MenuPanelColor, x, 793, 132, 91), action);
            MenuIcon(menuRoot.transform, icon, MenuAccentColor, x + 46, 805, 40, 40);
            MenuText(menuRoot.transform, caption, 16, FontStyle.Bold, TextAnchor.MiddleCenter, x, 848, 132, 26);
        }

        private static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(x / DesignWidth, 1f - (y + h) / DesignHeight);
            rt.anchorMax = new Vector2((x + w) / DesignWidth, 1f - y / DesignHeight);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private GameObject MenuBox(Transform parent, Color color, float x, float y, float w, float h)
        {
            var box = Panel("Menu box", parent, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Place(box.GetComponent<RectTransform>(), x, y, w, h);
            var image = box.GetComponent<Image>();
            image.sprite = RoundedSprite(); image.type = Image.Type.Sliced; image.raycastTarget = false;
            return box;
        }

        private static void MakeClickable(GameObject box, UnityEngine.Events.UnityAction action)
        {
            var image = box.GetComponent<Image>();
            image.raycastTarget = true;
            var button = box.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
        }

        private void MenuText(Transform parent, string value, int size, FontStyle style, TextAnchor alignment, float x, float y, float w, float h)
        {
            var text = Label(parent, value, Mathf.RoundToInt(size * 1.12f), style, alignment, Vector2.zero, Vector2.one);
            Place(text.rectTransform, x, y, w, h);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void MenuIcon(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            Sprite sprite;
            if (!menuSprites.TryGetValue(name, out sprite))
            {
                var texture = Resources.Load<Texture2D>("FiberEmpire/UI/" + name);
                if (texture == null) { Debug.LogError("Fiber Empire: missing menu icon " + name); return; }
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
                menuSprites[name] = sprite;
            }
            var go = new GameObject("Icon " + name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Place(go.GetComponent<RectTransform>(), x, y, w, h);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.color = color; image.preserveAspect = true; image.raycastTarget = false;
        }

        private Sprite RoundedSprite()
        {
            if (roundedSprite) return roundedSprite;
            const int size = 32; const float radius = 10f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - .5f, x + .5f - (size - radius), 0f);
                float dy = Mathf.Max(radius - y - .5f, y + .5f - (size - radius), 0f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f)));
            }
            texture.Apply(false, true);
            roundedSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
            return roundedSprite;
        }
    }
}
