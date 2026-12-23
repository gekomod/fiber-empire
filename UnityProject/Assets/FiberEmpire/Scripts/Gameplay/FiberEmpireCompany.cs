using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FiberEmpire.Gameplay
{
    // Company screens, daily income and the two skill minigames.
    public sealed partial class FiberEmpireBootstrap
    {
        private const float DayLength = 60f;
        private int xp, staff, vanLevel, oltLevel;
        private float dayTimer;
        private RectTransform measureNeedle;
        private float measureTime;

        private int Level { get { return 1 + xp / 300; } }
        private int Capacity { get { return 200 + oltLevel * 200; } }
        private int DailyIncome { get { return subscribers * 3 + staff * 250; } }
        private bool DialogOpen { get { return menuDialog && menuDialog.activeInHierarchy; } }

        private void UpdateEconomy()
        {
            if (DialogOpen) return;
            dayTimer += Time.deltaTime;
            if (dayTimer < DayLength) return;
            dayTimer = 0f;
            money += DailyIncome;
            PlaySound(coinClip);
            SaveProgress();
            Notify("Koniec dnia: przychód +" + DailyIncome + " zł", 4);
        }

        private sealed class Choice
        {
            public string Label;
            public UnityEngine.Events.UnityAction Action;
            public Choice(string label, UnityEngine.Events.UnityAction action) { Label = label; Action = action; }
        }

        private GameObject NewDialog(string title)
        {
            if (menuDialog) Destroy(menuDialog);
            measureNeedle = null; drillHead = null; boring = 0f; ontRoot = null;
            if (customer != null) customer.Talking = false;
            var host = started ? gameHud.transform : menuRoot.transform;
            menuDialog = Panel("Company dialog", host, new Color(.03f, .07f, .11f, .97f), new Vector2(.22f, .12f), new Vector2(.78f, .88f), Vector2.zero, Vector2.zero);
            Label(menuDialog.transform, title, 34, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.04f, .86f), new Vector2(.96f, .98f));
            return menuDialog;
        }

        private void ShowPanel(string title, string body, params Choice[] choices)
        {
            var dialog = NewDialog(title);
            Label(dialog.transform, body, 24, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.05f, .2f + choices.Length * .11f), new Vector2(.95f, .84f));
            for (int i = 0; i < choices.Length; i++)
            {
                float y = .18f + (choices.Length - 1 - i) * .11f;
                MakeMenuButton(dialog.transform, choices[i].Label, new Vector2(.12f, y), new Vector2(.88f, y + .095f), choices[i].Action);
            }
            MakeMenuButton(dialog.transform, "ZAMKNIJ", new Vector2(.34f, .04f), new Vector2(.66f, .14f), () => Destroy(dialog));
        }

        private bool Pay(int cost)
        {
            if (money < cost) { ShowPanel("BRAK ŚRODKÓW", "Potrzebujesz " + cost + " zł.\nWykonuj zlecenia, aby zarobić."); return false; }
            money -= cost;
            PlaySound(coinClip);
            return true;
        }

        private void ShowJobs()
        {
            var text = Current.Title + (orderActive ? "  (nagroda " + Reward(Current) + " zł)" : "") + "\n\n";
            for (int i = 0; i < Current.Steps.Length; i++)
                text += (i < missionStage ? "[x] " : i == missionStage ? "> " : "- ") + Current.Steps[i].Title + "\n";
            if (!orderActive) text += "\nZlecenia przyjmujesz na komputerze w siedzibie.";
            ShowPanel("ZLECENIA", text);
        }

        private void ShowBuildNetwork()
        {
            if (!serverBuilt) { ShowPanel("BUDOWA SIECI", "Najpierw zbuduj serwerownię z głównym łączem.\nZlecenie weźmiesz na komputerze w siedzibie."); return; }
            ShowPanel("BUDOWA SIECI", "Klienci: " + subscribers + " / " + Capacity + "\nNowy odcinek sieci przyłącza 25 abonentów.",
                new Choice("ZBUDUJ ODCINEK – 4000 zł", () =>
                {
                    if (subscribers >= Capacity) { ShowPanel("BRAK POJEMNOŚCI", "Rozbuduj centralę w zakładce Infrastruktura."); return; }
                    if (!Pay(4000)) return;
                    subscribers = Mathf.Min(Capacity, subscribers + 25); xp += 40; SaveProgress(); ShowBuildNetwork();
                }),
                new Choice("CENTRALA OLT (pojemność)", ShowInfrastructure));
        }

        private void ShowClients()
        {
            ShowPanel("KLIENCI", "Aktywni abonenci: " + subscribers + "\nPojemność sieci: " + Capacity + "\nAbonament dziennie: " + (subscribers * 3) + " zł");
        }

        private void ShowInfrastructure()
        {
            int cost = 8000 * (oltLevel + 1);
            var body = "Centrala OLT – poziom " + (oltLevel + 1) + "\nPojemność: " + Capacity + " abonentów";
            if (oltLevel >= 4) { ShowPanel("INFRASTRUKTURA", body + "\nMaksymalny poziom."); return; }
            ShowPanel("INFRASTRUKTURA", body, new Choice("ROZBUDUJ (+200) – " + cost + " zł", () =>
            {
                if (!Pay(cost)) return;
                oltLevel++; xp += 80; SaveProgress(); ShowInfrastructure();
            }));
        }

        private void ShowStaff()
        {
            int cost = 6000 * (staff + 1);
            var body = "Technicy w firmie: " + staff + " / " + MaxStaff + "\nKażdy zarabia dla firmy 250 zł dziennie.";
            if (staff >= MaxStaff) { ShowPanel("PRACOWNICY", body + "\nRozbuduj siedzibę, aby zatrudnić więcej."); return; }
            ShowPanel("PRACOWNICY", body, new Choice("ZATRUDNIJ TECHNIKA – " + cost + " zł", () =>
            {
                if (!Pay(cost)) return;
                staff++; SaveProgress(); ShowStaff();
            }));
        }

        private void ShowFleet()
        {
            int cost = 5000 * (vanLevel + 1);
            var body = "Furgonetka FiberNet – silnik poziom " + (vanLevel + 1) + "\nPrędkość maks.: " + Mathf.RoundToInt(TopSpeed * 3.6f) + " km/h";
            if (vanLevel >= 3) { ShowPanel("FLOTA", body + "\nMaksymalny poziom."); return; }
            ShowPanel("FLOTA", body, new Choice("ULEPSZ SILNIK – " + cost + " zł", () =>
            {
                if (!Pay(cost)) return;
                vanLevel++; SaveProgress(); ShowFleet();
            }));
        }

        private void ShowFinance()
        {
            ShowPanel("FINANSE", "Saldo: " + money.ToString("N0") + " zł\n\nAbonamenty: " + (subscribers * 3) + " zł / dzień\nTechnicy: " + (staff * 250) + " zł / dzień\nRazem: " + DailyIncome + " zł / dzień");
        }

        private void ShowCompany()
        {
            ShowPanel("ROZWÓJ FIRMY", "FiberNet Sp. z o.o.\nPoziom " + Level + "\nDoświadczenie: " + (xp % 300) + " / 300 XP\n\nWykonane zlecenia: " + jobs);
        }

        private void ShowAchievements()
        {
            var list = new List<KeyValuePair<string, bool>>
            {
                new KeyValuePair<string, bool>("Pierwsze zlecenie", jobs >= 1),
                new KeyValuePair<string, bool>("5 wykonanych zleceń", jobs >= 5),
                new KeyValuePair<string, bool>("Własna serwerownia", serverBuilt),
                new KeyValuePair<string, bool>("Ciężki sprzęt", Owns(Item.Excavator) && Owns(Item.Drill)),
                new KeyValuePair<string, bool>("250 abonentów", subscribers >= 250),
                new KeyValuePair<string, bool>("Pierwszy pracownik", staff >= 1),
                new KeyValuePair<string, bool>("Szybsza furgonetka", vanLevel >= 1),
                new KeyValuePair<string, bool>("Poziom 5", Level >= 5)
            };
            var text = "";
            foreach (var item in list) text += (item.Value ? "[x] " : "[  ] ") + item.Key + "\n";
            ShowPanel("OSIĄGNIĘCIA", text);
        }

        // Splicing: join the fibres in the order given on the splice card.
        private void ShowSpliceGame()
        {
            var names = new[] { "NIEBIESKI", "POMARAŃCZOWY", "ZIELONY", "BRĄZOWY", "SZARY", "BIAŁY" };
            // More splices as the company grows; an automatic splicer saves one.
            int need = Mathf.Clamp(4 + Tier - (Owns(Item.Splicer) ? 1 : 0), 3, 6);
            bool fromMemory = Tier >= 2;
            var colors = new[] { new Color(.1f, .4f, .95f), new Color(.98f, .5f, .05f), new Color(.1f, .65f, .25f), new Color(.5f, .3f, .15f), new Color(.5f, .52f, .55f), new Color(.92f, .92f, .92f) };
            var order = new List<int> { 0, 1, 2, 3, 4, 5 };
            var shown = new List<int> { 0, 1, 2, 3, 4, 5 };
            Shuffle(order); Shuffle(shown);
            int progress = 0;
            var dialog = NewDialog("SPAWANIE WŁÓKIEN");
            var card = "Spawaj w kolejności:  ";
            for (int i = 0; i < need; i++) card += (i > 0 ? " → " : "") + names[order[i]];
            var shownCard = Label(dialog.transform, card, need > 4 ? 19 : 24, FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(.04f, .72f), new Vector2(.96f, .84f));
            var status = Label(dialog.transform, (fromMemory ? "Zapamiętaj – lista zniknie po pierwszym spawie. " : "") + "Spawy: 0 / " + need, 22, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.05f, .62f), new Vector2(.95f, .71f));
            for (int i = 0; i < 6; i++)
            {
                int fibre = shown[i];
                float x = .07f + (i % 3) * .3f, y = i < 3 ? .4f : .22f;
                var button = MakeMenuButton(dialog.transform, names[fibre], new Vector2(x, y), new Vector2(x + .26f, y + .15f), () =>
                {
                    PlaySound(fibre == order[progress] ? sparkClip : clickClip);
                    if (fromMemory) shownCard.text = "Spawaj z pamięci!";
                    if (fibre != order[progress]) { progress = 0; shownCard.text = card; status.text = "Zła kolejność – zacznij od nowa."; return; }
                    progress++;
                    status.text = "Spawy: " + progress + " / " + need;
                    if (progress == need) { Destroy(dialog); menuDialog = null; CompleteStep(); }
                });
                button.GetComponent<Image>().color = Color.white;
                var tint = button.colors;
                tint.normalColor = tint.selectedColor = colors[fibre];
                tint.highlightedColor = colors[fibre];
                button.colors = tint;
                if (fibre == 5) foreach (var label in button.GetComponentsInChildren<Text>()) label.color = Color.black;
            }
            MakeMenuButton(dialog.transform, "PRZERWIJ", new Vector2(.34f, .04f), new Vector2(.66f, .14f), () => Destroy(dialog));
        }

        private static void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                int swap = list[i]; list[i] = list[j]; list[j] = swap;
            }
        }

        // Power meter: stop the needle inside the green window.
        private void ShowMeasureGame()
        {
            var dialog = NewDialog("POMIAR MOCY OPTYCZNEJ");
            var status = Label(dialog.transform, "Zatrzymaj wskaźnik na zielonym polu.", 24, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.05f, .64f), new Vector2(.95f, .82f));
            Panel("Scale", dialog.transform, new Color(.35f, .12f, .12f, 1f), new Vector2(.08f, .44f), new Vector2(.92f, .58f), Vector2.zero, Vector2.zero);
            float half = .11f - Tier * .022f + (Owns(Item.Otdr) ? .035f : 0f);
            Panel("Window", dialog.transform, new Color(.12f, .65f, .25f, 1f), new Vector2(.5f - half, .44f), new Vector2(.5f + half, .58f), Vector2.zero, Vector2.zero);
            var needle = Panel("Needle", dialog.transform, Color.white, new Vector2(.08f, .41f), new Vector2(.095f, .61f), Vector2.zero, Vector2.zero);
            measureNeedle = needle.GetComponent<RectTransform>();
            measureTime = 0f;
            MakeMenuButton(dialog.transform, "ZATRZYMAJ", new Vector2(.25f, .2f), new Vector2(.75f, .34f), () =>
            {
                float at = measureNeedle.anchorMin.x + .0075f;
                if (at < .5f - half || at > .5f + half) { status.text = "Poza normą – spróbuj jeszcze raz."; return; }
                Destroy(dialog); menuDialog = null; measureNeedle = null; CompleteStep();
            });
            MakeMenuButton(dialog.transform, "PRZERWIJ", new Vector2(.34f, .04f), new Vector2(.66f, .14f), () => Destroy(dialog));
        }

        private RectTransform drillHead;
        private float boring, drillOffset, drillPush, drillDrift;
        private Text drillStatus;

        // Keep the drill head inside the safe corridor until it surfaces.
        private void ShowDrillGame()
        {
            var dialog = NewDialog("PRZEWIERT POD DROGĄ");
            drillStatus = Label(dialog.transform, "Koryguj głowicę, aby nie wyszła z korytarza.", 22, FontStyle.Normal, TextAnchor.MiddleCenter, new Vector2(.05f, .74f), new Vector2(.95f, .84f));
            Panel("Soil", dialog.transform, new Color(.3f, .2f, .12f, 1f), new Vector2(.06f, .32f), new Vector2(.94f, .72f), Vector2.zero, Vector2.zero);
            Panel("Corridor", dialog.transform, new Color(.45f, .34f, .2f, 1f), new Vector2(.06f, .45f), new Vector2(.94f, .59f), Vector2.zero, Vector2.zero);
            drillHead = Panel("Head", dialog.transform, new Color(1f, .6f, .1f, 1f), new Vector2(.06f, .5f), new Vector2(.1f, .54f), Vector2.zero, Vector2.zero).GetComponent<RectTransform>();
            MakeMenuButton(dialog.transform, "▲ W GÓRĘ", new Vector2(.08f, .17f), new Vector2(.46f, .29f), () => drillPush = .11f);
            MakeMenuButton(dialog.transform, "▼ W DÓŁ", new Vector2(.54f, .17f), new Vector2(.92f, .29f), () => drillPush = -.11f);
            MakeMenuButton(dialog.transform, "PRZERWIJ", new Vector2(.34f, .03f), new Vector2(.66f, .13f), () => { boring = 0f; drillHead = null; Destroy(dialog); });
            boring = .001f; drillOffset = 0f; drillPush = 0f; drillDrift = .06f;
        }

        private void UpdateDrillGame()
        {
            if (boring <= 0f) return;
            if (!drillHead || !DialogOpen) { boring = 0f; return; }
            boring += Time.deltaTime / 14f;
            // Stones and layers push the head off line.
            if (UnityEngine.Random.Range(0, 1000) < 18) drillDrift = (UnityEngine.Random.Range(0, 2) * 2 - 1) * (.05f + Tier * .015f);
            drillPush = Mathf.MoveTowards(drillPush, 0f, .1f * Time.deltaTime);
            drillOffset += (drillDrift + drillPush) * Time.deltaTime;
            if (Mathf.Abs(drillOffset) > .09f)
            {
                boring = .001f; drillOffset = 0f; drillPush = 0f;
                drillStatus.text = "Głowica zeszła z trasy – od początku!";
                PlaySound(clickClip);
            }
            float x = .06f + .84f * Mathf.Clamp01(boring), y = .5f + drillOffset;
            drillHead.anchorMin = new Vector2(x, y); drillHead.anchorMax = new Vector2(x + .04f, y + .04f);
            if (boring < 1f) return;
            boring = 0f; drillHead = null;
            Destroy(menuDialog); menuDialog = null;
            CompleteStep();
        }

        private void UpdateMinigame()
        {
            UpdateDrillGame();
            UpdateOnt();
            if (!measureNeedle) return;
            measureTime += Time.deltaTime;
            float x = .08f + Mathf.PingPong(measureTime * (.45f + Tier * .12f), .825f);
            measureNeedle.anchorMin = new Vector2(x, .41f);
            measureNeedle.anchorMax = new Vector2(x + .015f, .61f);
        }
    }
}
