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
        private const int StageRows = 6;   // longer jobs scroll
        private readonly List<RectTransform> hudBlockers = new List<RectTransform>();
        private readonly Image[] stageBoxes = new Image[StageRows];
        private readonly Image[] stageChecks = new Image[StageRows];
        private readonly Text[] stageTexts = new Text[StageRows];
        private readonly Image[] toolFrames = new Image[5];
        private Text clockText, levelText, jobsText, badgeText, profileLevelText;
        private Image levelFill, runButtonImage;
        private Camera mapCamera;
        private RenderTexture mapTexture;
        private RectTransform mapArrow, mapTarget;
        private float mapRange = 26f, nextMapRender;
        private bool running, farCamera;
        private Sprite circleSprite;
        private Text missionTitle, rewardText, promptText, pinText;
        private Image handImage, workBack, workFill, pin;
        private readonly List<Image> vanButton = new List<Image>();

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

            HudPanel(hud, 15, 90, 214, 106);
            MenuIcon(hud, "building", MenuAccentColor, 26, 112, 50, 50);
            MenuText(hud, "Moja firma", 14, FontStyle.Normal, TextAnchor.MiddleLeft, 86, 98, 130, 20);
            MenuText(hud, "FiberNet", 22, FontStyle.Bold, TextAnchor.MiddleLeft, 86, 119, 130, 28);
            profileLevelText = HudLabel(hud, 14, TextAnchor.MiddleLeft, 86, 148, 130, 20);
            MenuBox(hud, new Color(1f, 1f, 1f, .18f), 86, 173, 130, 10);
            levelFill = MenuBox(hud, MenuAccentColor, 86, 173, 130, 10).GetComponent<Image>();

            SideRow(hud, 0, "toolbox", "Zlecenia", ShowJobs);
            SideRow(hud, 1, "plus", "Sklep", ShowShop);
            SideRow(hud, 2, "building", "Siedziba", ShowHeadquarters);
            SideRow(hud, 3, "network", "Budowa sieci", ShowBuildNetwork);
            SideRow(hud, 4, "people", "Pracownicy", ShowStaff);
            SideRow(hud, 5, "truck", "Flota", ShowFleet);
            SideRow(hud, 6, "coins", "Finanse", ShowFinance);
            SideRow(hud, 7, "chart", "Rozwój firmy", ShowCompany);
            MenuBox(hud, new Color(.9f, .16f, .14f), 180, 212, 28, 28);
            badgeText = HudLabel(hud, 15, TextAnchor.MiddleCenter, 180, 212, 28, 28);

            HudPanel(hud, 1349, 86, 309, 296);
            MenuIcon(hud, "toolbox", Color.white, 1366, 98, 26, 26);
            MenuText(hud, "Aktualne zadanie", 19, FontStyle.Bold, TextAnchor.MiddleLeft, 1402, 96, 240, 28);
            missionTitle = HudLabel(hud, 14, TextAnchor.MiddleLeft, 1366, 130, 290, 26);
            missionTitle.fontStyle = FontStyle.Bold;
            for (int i = 0; i < StageRows; i++)
            {
                float y = 164 + i * 29;
                stageBoxes[i] = MenuBox(hud, new Color(1f, 1f, 1f, .2f), 1366, y, 20, 20).GetComponent<Image>();
                MenuIcon(hud, "check", Color.white, 1368, y + 2, 16, 16);
                stageChecks[i] = hud.GetChild(hud.childCount - 1).GetComponent<Image>();
                stageTexts[i] = HudLabel(hud, 13, TextAnchor.MiddleLeft, 1396, y - 3, 260, 26);
            }
            rewardText = HudLabel(hud, 16, TextAnchor.MiddleLeft, 1366, 344, 280, 28);
            rewardText.fontStyle = FontStyle.Bold;

            BuildMinimap(hud);
            BuildJoystick(hud);

            string[] toolIcons = { "spool", "closure", "splitter", "ont", "toolbox" };
            string[] toolNames = { "Kabel światłow.", "Mufa", "Splitter", "ONT", "Narzędzia" };
            for (int i = 0; i < 5; i++)
            {
                float x = 493 + i * 143;
                toolFrames[i] = MenuBox(hud, MenuAccentColor, x - 3, 795, 141, 124).GetComponent<Image>();
                int slot = i;
                MakeClickable(HudPanel(hud, x, 798, 135, 118), () => ShowItem(slot));
                Picture(hud, toolIcons[i], x + 30, 806, 76, 76);
                MenuText(hud, (i + 1).ToString(), 14, FontStyle.Normal, TextAnchor.MiddleLeft, x + 8, 802, 20, 20);
                MenuText(hud, toolNames[i], 14, FontStyle.Bold, TextAnchor.MiddleCenter, x, 882, 135, 26);
            }

            RoundButton(hud, "phone", 1610, 490, 40, ShowJobs);
            RoundButton(hud, "camera", 1610, 580, 40, () => farCamera = !farCamera);
            runButtonImage = RoundButton(hud, "run", 1467, 694, 44, () => running = !running);
            handImage = RoundButton(hud, "hand", 1583, 800, 70, Contract);
            int first = hud.childCount;
            RoundButton(hud, "truck", 1467, 580, 44, ToggleVan);
            for (int i = first; i < hud.childCount; i++) vanButton.Add(hud.GetChild(i).GetComponent<Image>());

            promptText = HudLabel(hud, 20, TextAnchor.MiddleCenter, 430, 745, 800, 40);
            promptText.fontStyle = FontStyle.Bold;
            var promptOutline = promptText.gameObject.AddComponent<Outline>();
            promptOutline.effectColor = new Color(0, 0, 0, .9f); promptOutline.effectDistance = new Vector2(2, -2);
            workBack = MenuBox(hud, new Color(0, 0, 0, .7f), 636, 700, 400, 22).GetComponent<Image>();
            workFill = MenuBox(hud, new Color(.2f, .8f, .3f), 640, 704, 392, 14).GetComponent<Image>();
            pin = Circle(hud, new Color(1f, .75f, .05f, .95f), 836, 470, 14);
            pinText = HudLabel(hud, 16, TextAnchor.MiddleCenter, 776, 486, 120, 26);
            pinText.fontStyle = FontStyle.Bold;
            var pinOutline = pinText.gameObject.AddComponent<Outline>();
            pinOutline.effectColor = new Color(0, 0, 0, .9f); pinOutline.effectDistance = new Vector2(2, -2);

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
            MakeClickable(HudPanel(hud, 15, y, 198, 46), action);
            MenuIcon(hud, icon, Color.white, 24, y + 10, 26, 26);
            MenuText(hud, caption, 17, FontStyle.Bold, TextAnchor.MiddleLeft, 58, y, 140, 46);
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
            MakeClickable(box, () => { mapRange = Mathf.Clamp(mapRange * factor, 14f, 320f); nextMapRender = 0f; });
            MenuText(hud, caption, 24, FontStyle.Bold, TextAnchor.MiddleCenter, 246, y, 40, 40);
        }

        private void ShowHudSettings()
        {
            ShowDialog("PAUZA", "Liczba klatek: " + Application.targetFrameRate + " FPS");
            MakeMenuButton(menuDialog.transform, soundOn ? "DŹWIĘK: WŁĄCZONY" : "DŹWIĘK: WYŁĄCZONY", new Vector2(.2f, .43f), new Vector2(.8f, .56f), () => { ToggleSound(); ShowHudSettings(); });
            MakeMenuButton(menuDialog.transform, "MENU GŁÓWNE", new Vector2(.2f, .25f), new Vector2(.8f, .4f), () =>
            {
                SaveProgress();
                Destroy(menuDialog);
                started = false; running = false;
                SetLoop(engineAudio, false); SetLoop(workAudio, false);
                ResetClimb(); ResetVan();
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
            if (jobsText) jobsText.text = "Zlecenia: " + jobs;
            levelText.text = "Poziom " + Level;
            profileLevelText.text = "Poziom " + Level;
            var fill = levelFill.rectTransform;
            levelFill.enabled = xp % 300 > 0;
            fill.anchorMax = new Vector2((86f + 130f * (xp % 300) / 300f) / DesignWidth, fill.anchorMax.y);
            badgeText.text = orderActive ? "1" : "!";
            clockText.text = DateTime.Now.ToString("dd.MM.yyyy") + "\n<b>" + DateTime.Now.ToString("HH:mm") + "</b>";

            missionTitle.text = Current.Title;
            rewardText.text = orderActive ? "Nagroda:  <color=#FFC928>" + Reward(Current) + " zł</color>" : "<color=#FFC928>Nowe zlecenie czeka w biurze</color>";
            for (int i = 0; i < StageRows; i++)
            {
                int from = Mathf.Clamp(missionStage - 2, 0, Mathf.Max(0, Current.Steps.Length - StageRows)), k = from + i;
                bool used = k < Current.Steps.Length, done = used && k < missionStage;
                stageBoxes[i].enabled = used;
                stageChecks[i].enabled = done;
                stageTexts[i].text = used ? Current.Steps[k].Title : "";
                stageBoxes[i].color = done ? new Color(.25f, .75f, .2f) : new Color(1f, 1f, 1f, .2f);
                stageTexts[i].color = !done && k == missionStage ? new Color(1f, .82f, .25f) : Color.white;
            }
            for (int i = 0; i < 5; i++) toolFrames[i].enabled = CurrentStep.Tool == i;

            var prompt = ActionPrompt();
            promptText.text = prompt.Length > 0 ? "Naciśnij DŁOŃ: " + prompt : "";
            handImage.color = prompt.Length > 0 && Mathf.Repeat(Time.time, .9f) < .45f ? new Color(.05f, .5f, .85f, .95f) : new Color(.05f, .08f, .12f, .82f);
            bool showVan = driving || operating || NearVan();
            foreach (var part in vanButton) if (part) part.enabled = showVan;
            workBack.enabled = workFill.enabled = Working;
            if (Working) workFill.rectTransform.anchorMax = new Vector2((640f + 392f * (1f - workLeft / workTotal)) / DesignWidth, workFill.rectTransform.anchorMax.y);

            runButtonImage.color = running ? new Color(.05f, .45f, .75f, .95f) : new Color(.05f, .08f, .12f, .82f);
            noticeText.text = Time.time < noticeUntil ? notice : "";
            RefreshMarker();
            RefreshMinimap();
        }

        // Where the player has to go next: the van first when the step is a drive.
        private Vector3 TargetPoint()
        {
            var step = CurrentStep;
            var at = step.At;
            if (step.Kind == StepKind.Dig && !operating && excavator) at = excavator.position;
            if (step.Kind == StepKind.Drive && !driving && driveVan) at = driveVan.position;
            Vector3 door;
            if (!driving && !operating && DoorTowards(at, out door)) at = door;
            at.y = at.x < InteriorEdge ? GroundHeight(at.x, at.z) : LobbyOrigin.y;
            return at;
        }

        private void RefreshMarker()
        {
            var step = CurrentStep;
            var target = TargetPoint();
            bool aloft = onLadder && (step.Aloft || step.Kind == StepKind.Descend);
            float height = step.Kind == StepKind.Drive && !driving ? 4.2f : 2.7f;
            if (step.Aloft || step.Kind == StepKind.Climb) height = 8.6f;
            if (step.Kind == StepKind.Dig && !operating) height = 4.8f;
            if (target.x > InteriorEdge) height = 2.3f;
            if (objectiveMarker)
            {
                var over = step.Aloft || step.Kind == StepKind.Climb ? new Vector3(1.6f, 0, 0) : Vector3.zero;
                objectiveMarker.position = target + over + Vector3.up * (height + Mathf.Sin(Time.time * 4f) * .2f);
                objectiveMarker.localScale = Vector3.one * (target.x > InteriorEdge ? .28f : 1f);
                objectiveMarker.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
            }
            if (markerRing)
            {
                markerRing.enabled = !aloft;
                float radius = step.Kind == StepKind.Drive && driving ? 3.5f : step.Kind == StepKind.Dig && operating ? 1.8f : .8f;
                for (int i = 0; i <= 32; i++)
                {
                    float a = i * Mathf.PI * 2f / 32f;
                    markerRing.SetPosition(i, target + new Vector3(Mathf.Cos(a) * radius, .12f, Mathf.Sin(a) * radius));
                }
            }

            // Screen pin with the distance, held at the edge when the target is out of view.
            var view = cam.GetComponent<Camera>().WorldToViewportPoint(target + Vector3.up * 1.6f);
            if (view.z < 0f) { view.x = view.x < .5f ? .95f : .05f; view.y = .5f; }
            float x = Mathf.Clamp(view.x, .2f, .76f) * DesignWidth;
            float y = Mathf.Clamp(1f - view.y, .16f, .7f) * DesignHeight;
            float distance = FlatDistance(operating ? BucketPoint : player.transform.position, target);
            bool show = !aloft && distance > 3f;
            pin.enabled = show;
            pinText.enabled = show;
            Place(pin.rectTransform, x - 14, y - 14, 28, 28);
            Place(pinText.rectTransform, x - 60, y + 16, 120, 26);
            pinText.text = Mathf.RoundToInt(distance) + " m";
        }

        // A wider view at the wheel, unless the player has already zoomed further out.
        private float MapView { get { return driving ? Mathf.Max(mapRange, 60f) : mapRange; } }

        private void RefreshMinimap()
        {
            var at = player.transform.position;
            if (Time.time >= nextMapRender)
            {
                nextMapRender = Time.time + .25f;
                mapCamera.orthographicSize = MapView;
                mapCamera.transform.position = at + Vector3.up * 90f;
                mapCamera.transform.rotation = Quaternion.Euler(90, 0, 0);
                bool fog = RenderSettings.fog;
                RenderSettings.fog = false;
                mapCamera.Render();
                RenderSettings.fog = fog;
            }
            mapArrow.localRotation = Quaternion.Euler(0, 0, -player.transform.eulerAngles.y);
            var delta = TargetPoint() - at;
            var offset = Vector2.ClampMagnitude(new Vector2(delta.x, delta.z) / MapView * 119f, 108f);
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
