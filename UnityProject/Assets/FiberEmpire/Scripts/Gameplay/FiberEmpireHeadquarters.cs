using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // FiberNet headquarters and the orders handed out on its computer.
    public sealed partial class FiberEmpireBootstrap
    {
        private static readonly Vector3 HqCentre = new Vector3(-20f, 0f, 108f);

        private bool orderActive = true;
        private int orderId;
        private Mission returnMission, orderMission;
        private int orderMissionId = -1;

        // After every job the player reports back to the office for the next one.
        private Mission ReturnMission
        {
            get
            {
                if (returnMission == null)
                    returnMission = new Mission { Title = "Powrót do siedziby", Steps = new[]
                    {
                        NewStep(StepKind.Drive, "Jedź do siedziby FiberNet", "Jesteś pod siedzibą.", -10f, 108f, 4),
                        NewStep(StepKind.Computer, "Odbierz zlecenie na komputerze", "", -20.4f, 108f, 4)
                    } };
                return returnMission;
            }
        }

        private Mission Current
        {
            get
            {
                if (!orderActive) return ReturnMission;
                if (jobs < Missions.Length) return Missions[jobs];
                if (orderMission == null || orderMissionId != orderId)
                {
                    orderMission = CreateOrder(orderId);
                    orderMissionId = orderId;
                }
                return orderMission;
            }
        }

        // The hand-made mission whose props are in play, or -1.
        private int MissionIndex { get { return orderActive && jobs < Missions.Length ? jobs : -1; } }

        // New jobs after the first five: the kind of work and the address both come from the order number.
        private static Mission CreateOrder(int id)
        {
            int kind = id % 4, place = id / 4 + id;
            if (kind == 0)
            {
                var houses = new[] { new Vector3(-17, 0, 58), new Vector3(11.8f, 0, 13), new Vector3(-16, 0, 15), new Vector3(17, 0, 82), new Vector3(-10.5f, 0, 3) };
                var streets = new[] { "ul. Lipowa 8", "ul. Polna 4", "ul. Ogrodowa 2", "ul. Leśna 15", "ul. Krótka 1" };
                var p = houses[place % houses.Length];
                float side = Mathf.Sign(p.x), wall = p.x - side * 3.5f;
                return new Mission { Title = "Przyłącze: " + streets[place % streets.Length], Reward = 950, Xp = 150, Clients = 1, Steps = new[]
                {
                    NewStep(StepKind.Drive, "Jedź do abonenta", "Jesteś u abonenta.", wall - side * 6f, p.z - 1f, 4),
                    NewStep(StepKind.Work, "Rozwiń kabel", "Kabel doprowadzony.", wall - side * 3.5f, p.z, 0),
                    NewStep(StepKind.Work, "Zamontuj puszkę na elewacji", "Puszka zamontowana.", wall - side * 1.3f, p.z - 1.4f, 1),
                    NewStep(StepKind.Work, "Zainstaluj ONT", "ONT zainstalowany.", wall - side * 1.5f, p.z + .8f, 3),
                    NewStep(StepKind.Measure, "Zmierz sygnał", "Abonent online!", wall - side * 1.5f, p.z + .8f, 4)
                } };
            }
            if (kind == 1)
            {
                float z = place % 2 == 0 ? 17f : 57f;
                return new Mission { Title = "Przegląd szafy nr " + (place % 2 + 1), Reward = 1300, Xp = 200, Clients = 8, Steps = new[]
                {
                    NewStep(StepKind.Drive, "Jedź do szafy FTTH", "Szafa przed Tobą.", 1.6f, z - 2f, 4),
                    NewStep(StepKind.Work, "Otwórz szafę", "Szafa otwarta.", 5f, z, 4),
                    NewStep(StepKind.Splice, "Zespawaj nowe włókna", "Spawy wykonane.", 5f, z, 2),
                    NewStep(StepKind.Measure, "Zmierz tłumienie", "Tłumienie w normie.", 5f, z, 4),
                    NewStep(StepKind.Work, "Zamknij szafę", "Szafa zamknięta.", 5f, z, 4)
                } };
            }
            if (kind == 2)
            {
                var poles = new[] { 31f, 56f, 6f, 81f };
                float z = poles[place % poles.Length];
                return new Mission { Title = "Awaria na słupie nr " + (place % poles.Length + 1), Reward = 1600, Xp = 250, Clients = 5, LadderZ = z, Steps = new[]
                {
                    NewStep(StepKind.Drive, "Jedź na miejsce awarii", "Jesteś przy słupie.", 2f, z - 2f, 4),
                    NewStep(StepKind.Climb, "Wejdź na drabinę", "Jesteś na górze.", 4.85f, z, 4),
                    NewStep(StepKind.Splice, "Napraw włókna", "Kabel naprawiony.", 4.85f, z, 2, true),
                    NewStep(StepKind.Descend, "Zejdź z drabiny", "Zszedłeś z drabiny.", 4.85f, z, 4),
                    NewStep(StepKind.Measure, "Sprawdź łącze", "Usługa przywrócona.", 4.3f, z - 2.5f, 4)
                } };
            }
            return new Mission { Title = "Maszt: nowy sektor " + (place % 3 + 1), Reward = 2600, Xp = 300, Clients = 20, Steps = new[]
            {
                NewStep(StepKind.Drive, "Jedź pod maszt", "Maszt przed Tobą.", 44f, 74f, 4),
                NewStep(StepKind.Work, "Sprawdź zasilanie", "Zasilanie sprawne.", 49.5f, 76f, 4),
                NewStep(StepKind.Work, "Podłącz nową antenę", "Antena podłączona.", 49.5f, 80f, 1),
                NewStep(StepKind.Measure, "Test łącza radiowego", "Sektor działa.", 49.5f, 80f, 4)
            } };
        }

        private void ShowComputer()
        {
            if (jobs < Missions.Length)
            {
                var next = Missions[jobs];
                ShowPanel("KOMPUTER – PANEL ZLECEŃ", "Nowe zlecenie:\n" + next.Title + "\n" + next.Clients + " klientów   +" + next.Xp + " XP",
                    new Choice("PRZYJMIJ – " + Reward(next) + " zł", () => AcceptOrder(0)));
                return;
            }
            var choices = new Choice[3];
            for (int i = 0; i < 3; i++)
            {
                int id = jobs * 3 + i;
                var offer = CreateOrder(id);
                choices[i] = new Choice(offer.Title + " – " + Reward(offer) + " zł", () => AcceptOrder(id));
            }
            ShowPanel("KOMPUTER – PANEL ZLECEŃ", "Wybierz zlecenie:", choices);
        }

        private void AcceptOrder(int id)
        {
            if (orderActive) return;
            if (menuDialog) Destroy(menuDialog);
            menuDialog = null;
            orderActive = true; orderId = id; missionStage = 0;
            SaveProgress();
            Notify("Zlecenie przyjęte: " + Current.Title + ". Wsiądź do auta.", 6);
        }

        private void BuildHeadquarters()
        {
            var c = HqCentre;
            var wall = TexMat("concrete", new Color(.9f, .92f, .95f), new Vector2(3, 1), .15f);
            var floor = TexMat("paving", new Color(.8f, .8f, .82f), new Vector2(6, 6));
            var yard = TexMat("paving", Color.white, new Vector2(8, 6));
            var navy = Mat(new Color(.03f, .13f, .26f), .2f);
            var blue2 = Mat(new Color(.02f, .5f, .85f), .2f);
            var wood = TexMat("wood", Color.white, Vector2.one);
            var dark = Mat(new Color(.07f, .08f, .1f), .4f);
            var screen = Mat(new Color(.25f, .75f, 1f));
            var green = Mat(new Color(.15f, .9f, .3f));

            Deco(PrimitiveType.Cube, "HQ floor", c + new Vector3(0, .02f, 0), new Vector3(9f, .08f, 12f), floor);
            // Driveway from the street to the open front.
            Deco(PrimitiveType.Cube, "HQ yard", new Vector3(-10f, .0f, c.z), new Vector3(11f, .06f, 13f), yard);

            HqWall("HQ back wall", c + new Vector3(-4.5f, 2.3f, 0), new Vector3(.3f, 4.6f, 12.3f), wall);
            HqWall("HQ side wall", c + new Vector3(0, 2.3f, -6f), new Vector3(9f, 4.6f, .3f), wall);
            HqWall("HQ side wall", c + new Vector3(0, 2.3f, 6f), new Vector3(9f, 4.6f, .3f), wall);
            Deco(PrimitiveType.Cube, "HQ roof", c + new Vector3(-2.5f, 4.7f, 0), new Vector3(4.6f, .2f, 12.8f), navy);
            foreach (float z in new[] { -6f, 6f })
                Deco(PrimitiveType.Cube, "HQ front post", c + new Vector3(4.5f, 2.3f, z), new Vector3(.3f, 4.6f, .3f), navy);
            Deco(PrimitiveType.Cube, "HQ sign board", c + new Vector3(4.5f, 4.55f, 0), new Vector3(.3f, 1.1f, 12.8f), navy);
            Deco(PrimitiveType.Cube, "HQ sign stripe", c + new Vector3(4.67f, 4.05f, 0), new Vector3(.04f, .12f, 12.8f), blue2);
            Sign("FiberNet", c + new Vector3(4.69f, 4.6f, 0), .13f, Color.white);
            Deco(PrimitiveType.Cube, "HQ wall stripe", c + new Vector3(-4.32f, 3.3f, 0), new Vector3(.04f, .18f, 11.7f), blue2);
            Sign("CENTRUM ZLECEŃ", c + new Vector3(-4.3f, 2.8f, 0), .055f, new Color(.03f, .13f, .26f));

            // Dispatch desk with the computer.
            var desk = c + new Vector3(-2.3f, 0, 0);
            HqWall("Desk top", desk + new Vector3(0, .8f, 0), new Vector3(.9f, .08f, 2.4f), wood);
            foreach (float z in new[] { -1.1f, 1.1f })
                Deco(PrimitiveType.Cube, "Desk leg", desk + new Vector3(0, .4f, z), new Vector3(.8f, .76f, .08f), dark);
            Deco(PrimitiveType.Cube, "Monitor stand", desk + new Vector3(-.15f, .95f, 0), new Vector3(.08f, .24f, .12f), dark);
            Deco(PrimitiveType.Cube, "Monitor", desk + new Vector3(-.17f, 1.35f, 0), new Vector3(.08f, .62f, 1.05f), dark);
            Deco(PrimitiveType.Cube, "Screen", desk + new Vector3(-.12f, 1.35f, 0), new Vector3(.02f, .53f, .96f), screen);
            Deco(PrimitiveType.Cube, "Keyboard", desk + new Vector3(.2f, .87f, 0), new Vector3(.22f, .04f, .6f), dark);

            // Server rack and spare cable drums.
            var rack = c + new Vector3(-3.7f, 0, 4.4f);
            HqWall("Server rack", rack + new Vector3(0, 1.1f, 0), new Vector3(.9f, 2.2f, 1.1f), dark);
            for (int i = 0; i < 8; i++)
                Deco(PrimitiveType.Cube, "Rack light", rack + new Vector3(.47f, .4f + i * .22f, -.3f), new Vector3(.02f, .04f, .1f), green);
            PlaceModel(drumModel, "Spare cable drum", c + new Vector3(-3f, .05f, -4.3f), 30f);
        }

        private void HqWall(string name, Vector3 position, Vector3 size, Material material)
        {
            Deco(PrimitiveType.Cube, name, position, size, material);
            var holder = new GameObject(name + " footing").transform;
            holder.position = position;
            Block(holder, Vector3.zero, size);
        }

        // Lettering that reads correctly from the street side.
        private void Sign(string text, Vector3 position, float size, Color color)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var label = new GameObject("Sign " + text).AddComponent<TextMesh>();
            label.font = font;
            label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            label.text = text;
            label.fontSize = 72; label.fontStyle = FontStyle.Bold;
            label.characterSize = size;
            label.anchor = TextAnchor.MiddleCenter;
            label.color = color;
            label.transform.position = position;
            label.transform.rotation = Quaternion.Euler(0, -90f, 0);
        }
    }
}
