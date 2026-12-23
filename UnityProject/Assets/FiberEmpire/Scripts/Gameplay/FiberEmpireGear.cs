using UnityEngine;
using UnityEngine.UI;

namespace FiberEmpire.Gameplay
{
    // Pictures of the equipment, the close-up view of each item and fitting the ONT by hand.
    public sealed partial class FiberEmpireBootstrap
    {
        private static readonly string[] GearTitles = { "KABEL ŚWIATŁOWODOWY", "MUFA ŚWIATŁOWODOWA", "SPLITTER PLC 1:8", "ONT – MODEM ŚWIATŁOWODOWY", "SKRZYNKA Z NARZĘDZIAMI" };
        private static readonly string[] GearNotes =
        {
            "Kabel na bębnie. Wieszasz go na słupach i układasz w wykopach.",
            "Szczelna obudowa, która chroni spawy włókien na słupie i w ziemi.",
            "Dzieli jedno włókno z centrali na ośmiu klientów.",
            "Urządzenie u klienta: zamienia światło z włókna na internet w domu.",
            "Obcinak, stripper, pigtaile i reszta sprzętu montera."
        };

        // Places a picture by design coordinates, keeping its proportions.
        private RawImage Picture(Transform parent, string name, float x, float y, float w, float h)
        {
            var image = PictureOn(parent, name, Vector2.zero, Vector2.one);
            Place(image.rectTransform, x, y, w, h);
            return image;
        }

        private RawImage PictureOn(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject("Picture " + name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var image = go.GetComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("FiberEmpire/Tools/" + name);
            image.raycastTarget = false;
            return image;
        }

        // A nearly full-screen dialog with a box of the given proportions in the middle for the picture.
        private RectTransform CloseUp(string title, string picture, float aspect)
        {
            var dialog = NewDialog(title);
            var rt = dialog.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(.12f, .03f); rt.anchorMax = new Vector2(.88f, .97f);
            var frame = Panel("Frame", dialog.transform, new Color(.1f, .17f, .25f, 1f), new Vector2(.04f, .27f), new Vector2(.96f, .86f), Vector2.zero, Vector2.zero);
            var image = PictureOn(frame.transform, picture, Vector2.zero, Vector2.one);
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = aspect;
            return image.rectTransform;
        }

        private void ShowItem(int slot)
        {
            if (slot == 3) { ShowOnt(false); return; }
            string[] pictures = { "spool", "closure", "splitter", "ont", "toolbox" };
            CloseUp(GearTitles[slot], pictures[slot], 1f);
            var host = menuDialog.transform;
            Label(host, GearNotes[slot], 24, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.05f, .15f), new Vector2(.95f, .26f));
            var dialog = menuDialog;
            MakeMenuButton(host, "ZAMKNIJ", new Vector2(.34f, .03f), new Vector2(.66f, .13f), () => Destroy(dialog));
        }

        // ---- patching in the FTTH cabinet ----
        // Sockets in the close-up picture: eight per row; these eight have a patchcord drawn for them.
        private static readonly int[] CordPorts = { 1, 4, 6, 9, 12, 15, 18, 21 };
        private static float PortX(int port) { return .2013f + port % 8 * .08534f; }
        private static float PortY(int port) { return .76f - port / 8 * .12f; }

        private void ShowPatch()
        {
            var dialog = NewDialog("");
            var rt = dialog.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(.02f, .01f); rt.anchorMax = new Vector2(.98f, .99f);
            var frame = Panel("Frame", dialog.transform, new Color(.1f, .17f, .25f, 1f), new Vector2(.015f, .02f), new Vector2(.64f, .98f), Vector2.zero, Vector2.zero);
            var cabinet = PictureOn(frame.transform, "cabinet_open", Vector2.zero, Vector2.one);
            var fit = cabinet.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1200f / 1280f;

            int count = Mathf.Clamp(3 + Tier, 3, 6);
            var order = new int[CordPorts.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1), keep = order[i];
                order[i] = order[j]; order[j] = keep;
            }
            var cords = new GameObject[CordPorts.Length];
            for (int i = 0; i < cords.Length; i++)
            {
                cords[i] = PictureOn(cabinet.transform, "cord" + i, Vector2.zero, Vector2.one).gameObject;
                cords[i].SetActive(false);
            }

            Label(dialog.transform, Interior == 2 ? "SERWEROWNIA BLOKU\nKROSOWANIE" : "SZAFA FTTH\nKROSOWANIE", 32, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.66f, .8f), new Vector2(.98f, .96f));
            string list = "";
            for (int i = 0; i < count; i++) list += (i > 0 ? "  →  " : "") + (CordPorts[order[i]] + 1);
            Label(dialog.transform, "Dotknij portów w kolejności:\n\n" + list, 26, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.66f, .5f), new Vector2(.98f, .78f));
            var status = Label(dialog.transform, "Patchcordy: 0 / " + count, 22, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.66f, .34f), new Vector2(.98f, .48f));
            var done = MakeMenuButton(dialog.transform, "GOTOWE", new Vector2(.69f, .18f), new Vector2(.95f, .3f), () =>
            {
                Destroy(dialog); menuDialog = null; CompleteStep();
            }).gameObject;
            done.SetActive(false);
            MakeMenuButton(dialog.transform, "PRZERWIJ", new Vector2(.72f, .04f), new Vector2(.92f, .13f), () => Destroy(dialog));

            int progress = 0;
            for (int i = 0; i < 24; i++)
            {
                int port = i;
                var spot = Panel("Port", cabinet.transform, new Color(0, 0, 0, 0), new Vector2(PortX(port) - .042f, PortY(port) - .058f), new Vector2(PortX(port) + .042f, PortY(port) + .058f), Vector2.zero, Vector2.zero);
                MakeClickable(spot, () =>
                {
                    if (progress >= count) return;
                    if (port != CordPorts[order[progress]]) { status.text = "To port " + (port + 1) + " – potrzebny " + (CordPorts[order[progress]] + 1) + "."; PlaySound(clickClip); return; }
                    cords[order[progress]].SetActive(true);
                    progress++;
                    PlaySound(sparkClip);
                    status.text = "Patchcordy: " + progress + " / " + count;
                    if (progress < count) return;
                    status.text = "Wszyscy klienci wpięci!";
                    done.SetActive(true);
                });
            }
        }

        // ---- ONT ----
        private RectTransform ontRoot;
        private Text ontStatus;
        private bool ontFibre, ontPlug, ontOn, ontJob;
        private float ontTime;
        private Image[] ontLamps;
        private GameObject ontFibreCable, ontPowerCable, ontDone;

        private static readonly float[] LampX = { .1855f, .3428f, .5f, .6572f, .8145f };
        private const float LampY = .4816f, SocketY = .2227f, FibreX = .1541f, PowerX = .6824f, SwitchX = .8522f;

        private void ShowOnt(bool job)
        {
            ontRoot = CloseUp(GearTitles[3], "ont", 4f / 3f);
            ontJob = job; ontFibre = ontPlug = ontOn = false; ontTime = 0f;
            var host = menuDialog.transform;
            var dialog = menuDialog;
            ontStatus = Label(host, "Podłącz światłowód i zasilanie, potem włącz urządzenie.", 23, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.04f, .18f), new Vector2(.96f, .26f));

            ontFibreCable = Lead("Fibre lead", FibreX, new Color(.95f, .78f, .1f), new Color(.1f, .6f, .32f));
            ontPowerCable = Lead("Power lead", PowerX, new Color(.08f, .08f, .09f), new Color(.2f, .21f, .24f));
            ontLamps = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var lamp = Panel("Lamp", ontRoot, new Color(0, 0, 0, 0), new Vector2(LampX[i] - .016f, LampY - .022f), new Vector2(LampX[i] + .016f, LampY + .022f), Vector2.zero, Vector2.zero);
                ontLamps[i] = lamp.GetComponent<Image>();
                ontLamps[i].sprite = circleSprite; ontLamps[i].raycastTarget = false;
            }

            // The sockets themselves can be tapped, as can the buttons below.
            Hotspot(FibreX, PlugFibre); Hotspot(PowerX, PlugPower); Hotspot(SwitchX, SwitchOnt);
            MakeMenuButton(host, "ŚWIATŁOWÓD", new Vector2(.04f, .095f), new Vector2(.34f, .175f), PlugFibre);
            MakeMenuButton(host, "ZASILANIE", new Vector2(.35f, .095f), new Vector2(.65f, .175f), PlugPower);
            MakeMenuButton(host, "WŁĄCZ", new Vector2(.66f, .095f), new Vector2(.96f, .175f), SwitchOnt);
            MakeMenuButton(host, "ZAMKNIJ", new Vector2(.34f, .015f), new Vector2(.66f, .085f), () => { ontRoot = null; Destroy(dialog); });
            if (job)
            {
                ontDone = MakeMenuButton(host, "GOTOWE – ODDAJ KLIENTOWI", new Vector2(.2f, .095f), new Vector2(.8f, .175f), () =>
                {
                    ontRoot = null; Destroy(dialog); menuDialog = null; CompleteStep();
                }).gameObject;
                ontDone.SetActive(false);
            }
            else ontDone = null;
        }

        private void Hotspot(float x, UnityEngine.Events.UnityAction action)
        {
            var spot = Panel("Socket", ontRoot, new Color(0, 0, 0, 0), new Vector2(x - .07f, SocketY - .1f), new Vector2(x + .07f, SocketY + .1f), Vector2.zero, Vector2.zero);
            MakeClickable(spot, action);
        }

        private GameObject Lead(string name, float x, Color sheath, Color plug)
        {
            var lead = new GameObject(name, typeof(RectTransform));
            lead.transform.SetParent(ontRoot, false);
            var rt = lead.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Panel("Plug", lead.transform, plug, new Vector2(x - .032f, SocketY - .12f), new Vector2(x + .032f, SocketY + .025f), Vector2.zero, Vector2.zero);
            Panel("Wire", lead.transform, sheath, new Vector2(x - .011f, 0f), new Vector2(x + .011f, SocketY - .12f), Vector2.zero, Vector2.zero);
            lead.SetActive(false);
            return lead;
        }

        private void PlugFibre()
        {
            if (ontFibre) return;
            ontFibre = true; ontTime = 0f; ontFibreCable.SetActive(true); PlaySound(clickClip);
            ontStatus.text = ontPlug ? "Światłowód wpięty. Naciśnij WŁĄCZ." : "Światłowód wpięty. Teraz zasilanie.";
        }

        private void PlugPower()
        {
            if (ontPlug) return;
            ontPlug = true; ontPowerCable.SetActive(true); PlaySound(clickClip);
            ontStatus.text = ontFibre ? "Zasilanie podłączone. Naciśnij WŁĄCZ." : "Zasilanie podłączone. Jeszcze światłowód.";
        }

        private void SwitchOnt()
        {
            if (!ontPlug) { ontStatus.text = "Brak zasilania – najpierw wepnij zasilacz."; return; }
            if (ontOn) return;
            ontOn = true; ontTime = 0f; PlaySound(clickClip);
        }

        // Lamps come on the way they do on a real terminal: power, PON registration, then the home network.
        private void UpdateOnt()
        {
            if (!ontRoot) return;
            if (!DialogOpen) { ontRoot = null; return; }
            if (!ontOn) return;
            ontTime += Time.deltaTime;
            var green = new Color(.15f, 1f, .35f);
            var off = new Color(0, 0, 0, 0);
            bool blink = Mathf.Repeat(ontTime, .4f) < .2f;
            ontLamps[0].color = green;
            ontLamps[1].color = !ontFibre ? off : ontTime > 2.5f || blink ? green : off;
            ontLamps[2].color = !ontFibre && blink ? new Color(1f, .15f, .1f) : off;
            ontLamps[3].color = ontFibre && ontTime > 3f ? green : off;
            ontLamps[4].color = ontFibre && ontTime > 3.5f ? green : off;
            if (!ontFibre) ontStatus.text = "Czerwone LOS: brak sygnału. Wepnij światłowód.";
            else if (ontTime < 3.5f) ontStatus.text = "ONT rejestruje się w sieci…";
            else
            {
                ontStatus.text = "Internet działa!";
                if (ontJob && ontDone && !ontDone.activeSelf)
                {
                    // The plug buttons make room for the finish button.
                    foreach (Transform child in menuDialog.transform)
                        if (child.GetComponent<Button>() && child.gameObject != ontDone && child.GetComponent<RectTransform>().anchorMin.y > .05f) child.gameObject.SetActive(false);
                    ontDone.SetActive(true); PlaySound(successClip);
                }
            }
        }
    }
}
