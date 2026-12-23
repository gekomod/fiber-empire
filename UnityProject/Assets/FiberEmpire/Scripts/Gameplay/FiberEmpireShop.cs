using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FiberEmpire.Gameplay
{
    // The equipment shop, headquarters upgrades, the computer and customer conversations.
    public sealed partial class FiberEmpireBootstrap
    {
        private enum Item { Harness, Otdr, Splicer, Pickup, Excavator, Drill }

        private static readonly string[] ItemNames = { "Uprząż i kask", "Reflektometr OTDR", "Spawarka automatyczna", "Pickup 4x4", "Koparka gąsienicowa", "Wiertnica sterowana" };
        private static readonly string[] ItemNotes = { "szybsze wchodzenie na słup", "szerszy margines pomiaru", "o jeden spaw mniej", "szybsze auto", "wymagana do wykopów", "wymagana do przecisków pod drogą" };
        private static readonly int[] ItemPrices = { 2500, 7000, 11000, 32000, 26000, 38000 };

        private int owned, carChoice;

        private bool Owns(Item item) { return (owned & (1 << (int)item)) != 0; }

        private void ShowShop()
        {
            ShowPanel("SKLEP FIBERNET", "Saldo: " + money.ToString("N0") + " zł",
                new Choice("NARZĘDZIA I SPRZĘT", () => ShowShopPage(Item.Harness)),
                new Choice("SAMOCHODY I MASZYNY", () => ShowShopPage(Item.Pickup)));
        }

        private void ShowShopPage(Item first)
        {
            var choices = new List<Choice>();
            string text = "Saldo: " + money.ToString("N0") + " zł\n";
            for (int i = 0; i < 3; i++)
            {
                var item = (Item)((int)first + i);
                int price = ItemPrices[(int)item];
                text += "\n" + ItemNames[(int)item] + " – " + ItemNotes[(int)item];
                if (!Owns(item))
                    choices.Add(new Choice("KUP: " + ItemNames[(int)item] + " – " + price + " zł", () =>
                    {
                        if (!Pay(price)) return;
                        owned |= 1 << (int)item;
                        SaveProgress(); PlaySound(successClip); DeliverMachines();
                        if (item == Item.Pickup) UseVehicle(carChoice);
                        ShowShopPage(first);
                    }));
                else if (item == Item.Pickup && !driving)
                    choices.Add(new Choice(carChoice == 1 ? "JEDŹ FURGONETKĄ" : "JEDŹ PICKUPEM", () =>
                    {
                        UseVehicle(carChoice == 1 ? 0 : 1); SaveProgress(); ShowShopPage(first);
                    }));
                else text += "  (kupione)";
            }
            ShowPanel(first == Item.Harness ? "SKLEP: SPRZĘT" : "SKLEP: POJAZDY", text, choices.ToArray());
        }

        private static readonly int[] HqPrices = { 0, 15000, 35000 };
        private int hqLevel = 1;
        private int MaxStaff { get { return hqLevel == 1 ? 2 : hqLevel == 2 ? 5 : 8; } }

        private void ShowHeadquarters()
        {
            var body = "Siedziba – poziom " + hqLevel + " / 3\nMiejsca dla pracowników: " + MaxStaff;
            if (hqLevel >= 3) { ShowPanel("SIEDZIBA FIRMY", body + "\nSiedziba w pełni rozbudowana."); return; }
            int price = HqPrices[hqLevel];
            body += hqLevel == 1 ? "\n\nNastępny etap: magazyn i wiata." : "\n\nNastępny etap: piętro biurowe i maszt.";
            ShowPanel("SIEDZIBA FIRMY", body, new Choice("ROZBUDUJ – " + price + " zł", () =>
            {
                if (!Pay(price)) return;
                hqLevel++; xp += 150; SaveProgress(); PlaySound(successClip); ShowHqLevel(); ShowHeadquarters();
            }));
        }

        // Job offers on the office computer.
        private void ShowComputer()
        {
            var choices = new List<Choice>();
            string body;
            bool needServer = !serverBuilt && story >= 1;
            if (needServer)
            {
                body = "Bez serwerowni i głównego łącza nie rozbudujemy sieci.\nMateriały: 8000 zł.";
                choices.Add(new Choice("BUDUJ SERWEROWNIĘ", () => { if (Pay(8000)) AcceptOrder(1, 0); }));
            }
            else
            {
                body = "Wybierz zlecenie (poziom trudności " + (Tier + 1) + "):";
                if (story < Missions.Length)
                {
                    var next = Missions[story];
                    var need = Missing(next);
                    if (need == null) { int index = story; choices.Add(new Choice(next.Title + " – " + Reward(next) + " zł", () => AcceptOrder(index, 0))); }
                    else choices.Add(new Choice(next.Title + " (wymaga: " + need + ")", ShowShop));
                }
            }
            // Ordinary jobs also stay on offer while the company is saving up for the server room.
            if (!needServer || money < 8000)
                for (int i = 0, found = 0; i < 12 && found < 2; i++)
                {
                    int id = jobs * 7 + i;
                    var offer = CreateOrder(id);
                    if (Missing(offer) != null) continue;
                    found++;
                    choices.Add(new Choice(offer.Title + " – " + Reward(offer) + " zł", () => AcceptOrder(-1, id)));
                }
            int block = NextBlock();
            if (block >= 0)
            {
                var job = BlockJob(block);
                choices.Add(new Choice(job.Title + " – " + Reward(job) + " zł", () => AcceptOrder(-1, BlockOrder + block)));
            }
            choices.Add(new Choice("SKLEP", ShowShop));
            ShowPanel("KOMPUTER – PANEL ZLECEŃ", body, choices.ToArray());
        }

        // Equipment a job needs that the company does not have yet; the first trench uses a hired machine.
        private string Missing(Mission mission)
        {
            if (mission != Missions[1] && StepOfKind(mission, StepKind.Dig) != null && !Owns(Item.Excavator)) return "koparka";
            if (StepOfKind(mission, StepKind.Drill) != null && !Owns(Item.Drill)) return "wiertnica";
            return null;
        }

        private void AcceptOrder(int storyIndex, int id)
        {
            if (orderActive) return;
            if (menuDialog) Destroy(menuDialog);
            menuDialog = null;
            orderActive = true; orderStory = storyIndex; orderId = id; missionStage = 0;
            jobTime = 0f;
            SaveProgress();
            DeliverMachines();
            Notify("Zlecenie przyjęte: " + Current.Title + ". Wsiądź do auta.", 6);
        }

        private sealed class Script
        {
            public string Opening, Good, Fair, Poor, GoodReply, FairReply, PoorReply;
        }

        private static readonly Script[] Scripts =
        {
            new Script
            {
                Opening = "Dzień dobry! Słyszałam, że ciągniecie światłowód. Ile to będzie kosztować?",
                Good = "600 Mb/s za 69 zł miesięcznie, a montaż gratis.", GoodReply = "Świetnie! To proszę od razu podłączać.",
                Fair = "Zależy od pakietu, wszystko jest w umowie.", FairReply = "No dobrze, przeczytam. Proszę zaczynać.",
                Poor = "Nie wiem, proszę dzwonić do biura.", PoorReply = "Hm… Trochę to dziwne. Ale skoro już jesteście…"
            },
            new Script
            {
                Opening = "Panie, a czy wy mi nie rozkopiecie całego ogródka?",
                Good = "Pójdziemy po elewacji, a po sobie posprzątamy.", GoodReply = "To rozumiem. Kawy potem zrobię!",
                Fair = "Trochę trzeba będzie, ale niedużo.", FairReply = "No trudno. Tylko na róże proszę uważać.",
                Poor = "Jak trzeba kopać, to będziemy kopać.", PoorReply = "No ładnie… Będę patrzył na ręce."
            },
            new Script
            {
                Opening = "Pracuję z domu i internet ciągle mi zrywa. Czy to coś zmieni?",
                Good = "Tak: światłowód daje stabilne łącze i niski ping. Sprawdzimy też Wi-Fi.", GoodReply = "Rewelacja, tego mi było trzeba!",
                Fair = "Powinno być lepiej niż teraz.", FairReply = "Oby. Zobaczymy po montażu.",
                Poor = "To pewnie wina pana komputera.", PoorReply = "Słucham?! Proszę po prostu zrobić swoje."
            }
        };

        private float bonusShare;
        private int bonusClients;

        private void ShowTalk()
        {
            var script = Scripts[(orderId + story + jobs) % Scripts.Length];
            if (customer != null) customer.Talking = true;
            System.Action<string, float, int> answer = (reply, share, clients) =>
            {
                bonusShare = share; bonusClients = clients;
                ShowPanel("KLIENT", "„" + reply + "”" + (share > 0f ? "\n\nPremia za obsługę: +" + Mathf.RoundToInt(share * 100) + "%" : ""));
                if (customer != null) customer.Talking = false;
                CompleteStep();
            };
            var choices = new[]
            {
                new Choice(script.Good, () => answer(script.GoodReply, .25f, 1)),
                new Choice(script.Fair, () => answer(script.FairReply, .1f, 0)),
                new Choice(script.Poor, () => answer(script.PoorReply, 0f, 0))
            };
            int turn = (jobs + story) % 3;
            var shown = new[] { choices[turn], choices[(turn + 1) % 3], choices[(turn + 2) % 3] };
            ShowPanel("ROZMOWA Z KLIENTEM", "„" + script.Opening + "”", shown);
        }
    }
}
