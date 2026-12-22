using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FiberEmpire.Gameplay
{
    // In-game HUD, laid out on the same 1672x941 grid as the menu.
    public sealed partial class FiberEmpireBootstrap
    {
        private const float JoystickX = 353f, JoystickY = 795f;
        private static readonly string[] StageNames = { "Potwierdź lokalizację szafy", "Ułóż kabel przyłączeniowy", "Zespawaj włókno", "Przetestuj tor optyczny", "Aktywuj ONT" };
        private static readonly int[] StageTool = { 4, 0, 1, 2, 3 };
        private readonly List<RectTransform> hudBlockers = new List<RectTransform>();
        private readonly Image[] stageBoxes = new Image[5];
        private readonly Image[] stageChecks = new Image[5];
        private readonly Text[] stageTexts = new Text[5];
        private readonly Image[] toolFrames = new Image[5];
        private Text clockText, levelText, jobsText, badgeText, profileLevelText;
        private Image levelFill, runButtonImage;
        private Camera mapCamera;
        private RenderTexture mapTexture;
        private RectTransform mapArrow, mapTarget;
        private float mapRange = 26f, nextMapRender;
        private bool running, farCamera;
        private Sprite circleSprite;

        private void BuildHud(Transform canvas)
        {
            gameHud = Panel("Gameplay HUD", canvas, new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            gameHud.GetComponent<Image>().raycastTarget = false;
            var hud = gameHud.transform;
            circleSprite = CreateCircleSprite(128);

            HudPanel(hud, 15, 8, 322, 74);
            MenuIcon(hud, "swoosh", Color.white, 24, 18, 54, 52);
            MenuText(hud, "Fiber <color=#2AA8FF>Empire</color>", 28, FontStyle.Bold, TextAnchor.MiddleLeft, 88, 14, 240, 36);
            MenuText(hud, "Symulator firmy internetowej", 13, FontStyle.Normal, TextAnchor.MiddleLeft, 90, 50, 240, 22);

            balanceText = Stat(hud, "coins", new Color(.45f, .9f, .35f), 398, 210);
            subscriberText = Stat(hud, "people", Color.white, 625, 248);
            jobsText = Stat(hud, "chart", MenuAccentColor, 890, 266);
            levelText = Stat(hud, "star", new Color(1f, .8f, .1f), 1173, 155);
            HudPanel(hud, 1344, 12, 248, 60);
            clockText = HudLabel(hud, 18, TextAnchor.MiddleCenter, 1346, 14, 244, 56);
            MakeClickable(HudPanel(hud, 1610, 12, 52, 60), ShowHudSettings);
            MenuIcon(hud, "gear", Color.white, 1618, 24, 36, 36);

            HudPanel(hud, 15, 90, 268, 106);
            MenuIcon(hud, "building", MenuAccentColor, 30, 108, 60, 60);
            MenuText(hud, "Moja firma", 14, FontStyle.Normal, TextAnchor.MiddleLeft, 106, 98, 160, 20);
            MenuText(hud, "FiberNet", 22, FontStyle.Bold, TextAnchor.MiddleLeft, 106, 119, 160, 28);
            profileLevelText = HudLabel(hud, 14, TextAnchor.MiddleLeft, 106, 148, 160, 20);
            MenuBox(hud, new Color(1f, 1f, 1f, .18f), 106, 173, 164, 10);
            levelFill = MenuBox(hud, MenuAccentColor, 106, 173, 164, 10).GetComponent<Image>();

            SideRow(hud, 0, "toolbox", "Zlecenia", () => ShowDialog("ZLECENIA", "Wykonane: " + jobs + " z 12\nNastępny etap: " + MissionLabel()));
            SideRow(hud, 1, "network", "Budowa sieci", ComingSoon);
            SideRow(hud, 2, "people", "Klienci", () => ShowDialog("KLIENCI", "Aktywni abonenci: " + subscribers));
            SideRow(hud, 3, "layers", "Infrastruktura", ComingSoon);
            SideRow(hud, 4, "people", "Pracownicy", ComingSoon);
            SideRow(hud, 5, "truck", "Flota", ComingSoon);
            SideRow(hud, 6, "coins", "Finanse", () => ShowDialog("FINANSE", "Saldo: " + money.ToString("N0") + " zł"));
            SideRow(hud, 7, "chart", "Rozwój firmy", ComingSoon);
            MenuBox(hud, new Color(.9f, .16f, .14f), 224, 212, 28, 28);
            badgeText = HudLabel(hud, 15, TextAnchor.MiddleCenter, 224, 212, 28, 28);

            HudPanel(hud, 1349, 86, 309, 262);
            MenuIcon(hud, "toolbox", Color.white, 1366, 98, 26, 26);
            MenuText(hud, "Aktualne zadanie", 19, FontStyle.Bold, TextAnchor.MiddleLeft, 1402, 96, 240, 28);
            MenuText(hud, "Przyłącze FTTH u abonenta", 15, FontStyle.Bold, TextAnchor.MiddleLeft, 1366, 132, 280, 22);
            for (int i = 0; i < 5; i++)
            {
                float y = 164 + i * 29;
                stageBoxes[i] = MenuBox(hud, new Color(1f, 1f, 1f, .2f), 1366, y, 20, 20).GetComponent<Image>();
                MenuIcon(hud, "check", Color.white, 1368, y + 2, 16, 16);
                stageChecks[i] = hud.GetChild(hud.childCount - 1).GetComponent<Image>();
                stageTexts[i] = HudLabel(hud, 14, TextAnchor.MiddleLeft, 1396, y - 3, 258, 26);
                stageTexts[i].text = StageNames[i];
            }
            MenuText(hud, "Nagroda:  <color=#FFC928>450 zł</color>", 16, FontStyle.Bold, TextAnchor.MiddleLeft, 1366, 312, 280, 28);

            BuildMinimap(hud);
            BuildJoystick(hud);

            string[] toolIcons = { "spool", "closure", "splitter", "ont", "toolbox" };
            string[] toolNames = { "Kabel światłow.", "Mufa", "Splitter", "ONT", "Narzędzia" };
            for (int i = 0; i < 5; i++)
            {
                float x = 493 + i * 143;
                toolFrames[i] = MenuBox(hud, MenuAccentColor, x - 3, 795, 141, 124).GetComponent<Image>();
                HudPanel(hud, x, 798, 135, 118);
                MenuIcon(hud, toolIcons[i], Color.white, x + 38, 814, 60, 60);
                MenuText(hud, (i + 1).ToString(), 14, FontStyle.Normal, TextAnchor.MiddleLeft, x + 8, 802, 20, 20);
                MenuText(hud, toolNames[i], 14, FontStyle.Bold, TextAnchor.MiddleCenter, x, 882, 135, 26);
            }

            RoundButton(hud, "phone", 1610, 490, 40, () => ShowDialog("ZLECENIA", "Następny etap: " + MissionLabel()));
            RoundButton(hud, "camera", 1610, 580, 40, () => farCamera = !farCamera);
            runButtonImage = RoundButton(hud, "run", 1467, 694, 44, () => running = !running);
            RoundButton(hud, "hand", 1583, 800, 70, Contract);

            noticeText = HudLabel(hud, 20, TextAnchor.MiddleCenter, 430, 90, 800, 60);
            noticeText.fontStyle = FontStyle.Bold;
            var outline = noticeText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, .9f); outline.effectDistance = new Vector2(2, -2);
            gameHud.SetActive(false);
        }

        private GameObject HudPanel(Transform parent, float x, float y, float w, float h)
        {
            var box = MenuBox(parent, MenuPanelColor, x, y, w, h);
            box.GetComponent<Image>().raycastTarget = true;
            hudBlockers.Add(box.GetComponent<RectTransform>());
            return box;
        }

        private Text HudLabel(Transform parent, int size, TextAnchor alignment, float x, float y, float w, float h)
        {
            var text = Label(parent, "", Mathf.RoundToInt(size * 1.12f), FontStyle.Normal, alignment, Vector2.zero, Vector2.one);
            Place(text.rectTransform, x, y, w, h);
            text.raycastTarget = false;
            return text;
        }

        private Text Stat(Transform hud, string icon, Color tint, float x, float w)
        {
            HudPanel(hud, x, 16, w, 50);
            MenuIcon(hud, icon, tint, x + 12, 24, 34, 34);
            var text = HudLabel(hud, 18, TextAnchor.MiddleLeft, x + 54, 18, w - 58, 46);
            text.fontStyle = FontStyle.Bold;
            return text;
        }

        private void SideRow(Transform hud, int index, string icon, string caption, UnityEngine.Events.UnityAction action)
        {
            float y = 202 + index * 48;
            MakeClickable(HudPanel(hud, 15, y, 252, 46), action);
            MenuIcon(hud, icon, Color.white, 32, y + 9, 28, 28);
            MenuText(hud, caption, 17, FontStyle.Bold, TextAnchor.MiddleLeft, 78, y, 180, 46);
        }

        private Image RoundButton(Transform hud, string icon, float cx, float cy, float r, UnityEngine.Events.UnityAction action)
        {
            var ring = Circle(hud, new Color(1f, 1f, 1f, .75f), cx, cy, r + 3);
            var face = Circle(hud, new Color(.05f, .08f, .12f, .82f), cx, cy, r);
            MakeClickable(face.gameObject, action);
            hudBlockers.Add(ring.rectTransform);
            MenuIcon(hud, icon, Color.white, cx - r * .55f, cy - r * .55f, r * 1.1f, r * 1.1f);
            return face;
        }

        private Image Circle(Transform parent, Color color, float cx, float cy, float r)
        {
            var go = Panel("Circle", parent, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Place(go.GetComponent<RectTransform>(), cx - r, cy - r, r * 2, r * 2);
            var image = go.GetComponent<Image>();
            image.sprite = circleSprite; image.raycastTarget = false; image.preserveAspect = true;
            return image;
        }

        private void BuildJoystick(Transform hud)
        {
            var baseImage = Circle(hud, new Color(.03f, .06f, .09f, .55f), JoystickX, JoystickY, 82);
            baseImage.raycastTarget = true;
            var knob = Panel("Joystick thumb", baseImage.transform, new Color(.92f, .94f, .97f, .92f), new Vector2(.31f, .31f), new Vector2(.69f, .69f), Vector2.zero, Vector2.zero);
            var knobImage = knob.GetComponent<Image>();
            knobImage.sprite = circleSprite; knobImage.raycastTarget = false; knobImage.preserveAspect = true;
            movementJoystick = baseImage.gameObject.AddComponent<VirtualJoystick>();
            movementJoystick.Initialize(baseImage.rectTransform, knob.GetComponent<RectTransform>());
        }

        private void BuildMinimap(Transform hud)
        {
            mapTexture = new RenderTexture(256, 256, 16);
            mapCamera = new GameObject("Minimap camera").AddComponent<Camera>();
            mapCamera.orthographic = true;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(.16f, .24f, .16f);
            mapCamera.targetTexture = mapTexture;
            mapCamera.enabled = false;
            hudBlockers.Add(Circle(hud, new Color(1f, 1f, 1f, .85f), 134, 760, 124).rectTransform);
            var mask = Circle(hud, Color.white, 134, 760, 119);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var view = new GameObject("Map view", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            view.transform.SetParent(mask.transform, false);
            var rt = view.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            view.GetComponent<RawImage>().texture = mapTexture;
            view.GetComponent<RawImage>().raycastTarget = false;
            mapTarget = Circle(hud, new Color(1f, .55f, .05f), 134, 760, 13).rectTransform;
            MenuIcon(hud, "arrow", MenuAccentColor, 120, 746, 28, 28);
            mapArrow = hud.GetChild(hud.childCount - 1).GetComponent<RectTransform>();
            MenuText(hud, "N", 18, FontStyle.Bold, TextAnchor.MiddleCenter, 120, 624, 28, 24);
            MapZoomButton(hud, "+", 832, .7f);
            MapZoomButton(hud, "−", 878, 1.4f);
        }

        private void MapZoomButton(Transform hud, string caption, float y, float factor)
        {
            var box = HudPanel(hud, 246, y, 40, 40);
            MakeClickable(box, () => { mapRange = Mathf.Clamp(mapRange * factor, 14f, 60f); nextMapRender = 0f; });
            MenuText(hud, caption, 24, FontStyle.Bold, TextAnchor.MiddleCenter, 246, y, 40, 40);
        }

        private void ShowHudSettings()
        {
            ShowDialog("PAUZA", "Liczba klatek: " + Application.targetFrameRate + " FPS");
            MakeMenuButton(menuDialog.transform, "MENU GŁÓWNE", new Vector2(.2f, .25f), new Vector2(.8f, .4f), () =>
            {
                SaveProgress();
                Destroy(menuDialog);
                started = false; running = false;
                gameHud.SetActive(false);
                Destroy(menuRoot);
                BuildMainMenu(uiCanvas.transform);
                FollowCamera();
            });
        }

        private void RefreshHud()
        {
            if (balanceText) balanceText.text = money.ToString("N0") + " zł";
            if (subscriberText) subscriberText.text = subscribers.ToString("N0") + " klientów";
            if (jobsText) jobsText.text = "Zlecenia: " + jobs + "/12";
            int level = 1 + jobs / 3;
            levelText.text = "Poziom " + level;
            profileLevelText.text = "Poziom " + level;
            var fill = levelFill.rectTransform;
            levelFill.enabled = jobs % 3 > 0;
            fill.anchorMax = new Vector2((106f + 164f * (jobs % 3) / 3f) / DesignWidth, fill.anchorMax.y);
            badgeText.text = Mathf.Max(0, 12 - jobs).ToString();
            clockText.text = DateTime.Now.ToString("dd.MM.yyyy") + "\n<b>" + DateTime.Now.ToString("HH:mm") + "</b>";
            bool finished = jobs >= 12;
            for (int i = 0; i < 5; i++)
            {
                bool done = finished || i < missionStage;
                stageChecks[i].enabled = done;
                stageBoxes[i].color = done ? new Color(.25f, .75f, .2f) : new Color(1f, 1f, 1f, .2f);
                stageTexts[i].color = !done && i == missionStage ? new Color(1f, .82f, .25f) : Color.white;
                toolFrames[i].enabled = !finished && StageTool[Mathf.Clamp(missionStage, 0, 4)] == i;
            }
            runButtonImage.color = running ? new Color(.05f, .45f, .75f, .95f) : new Color(.05f, .08f, .12f, .82f);
            noticeText.text = Time.time < noticeUntil ? notice : "";
            RefreshMinimap();
        }

        private void RefreshMinimap()
        {
            if (objectiveMarker)
            {
                objectiveMarker.position = CabinetPoint + Vector3.up * (2.6f + Mathf.Sin(Time.time * 3f) * .15f);
                objectiveMarker.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
            }
            var at = player.transform.position;
            if (Time.time >= nextMapRender)
            {
                nextMapRender = Time.time + .25f;
                mapCamera.orthographicSize = mapRange;
                mapCamera.transform.position = at + Vector3.up * 90f;
                mapCamera.transform.rotation = Quaternion.Euler(90, 0, 0);
                bool fog = RenderSettings.fog;
                RenderSettings.fog = false;
                mapCamera.Render();
                RenderSettings.fog = fog;
            }
            mapArrow.localRotation = Quaternion.Euler(0, 0, -player.transform.eulerAngles.y);
            var delta = CabinetPoint - at;
            var offset = Vector2.ClampMagnitude(new Vector2(delta.x, delta.z) / mapRange * 119f, 108f);
            Place(mapTarget, 134 + offset.x - 13, 760 - offset.y - 13, 26, 26);
        }

        private bool OverHud(Vector2 screenPoint)
        {
            foreach (var rect in hudBlockers)
                if (rect && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPoint, null)) return true;
            return false;
        }
    }
}
