using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // FiberNet headquarters and the orders handed out on its computer.
    public sealed partial class FiberEmpireBootstrap
    {
        private static readonly Vector3 HqCentre = new Vector3(-21f, 0f, 146f);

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
                        NewStep(StepKind.Drive, "Jedź do siedziby FiberNet", "Jesteś pod siedzibą.", HqCentre.x + 13f, HqCentre.z, 4),
                        NewStep(StepKind.Computer, "Odbierz zlecenie na komputerze", "", HqCentre.x - .4f, HqCentre.z, 4)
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

        // New jobs after the first five: the order number picks the kind of work and the village.
        private static Mission CreateOrder(int id)
        {
            int kind = id % 4, place = id / 4 + id;
            var village = Villages[place % Villages.Length];
            if (kind == 0) return HouseJob(village, village.Houses[(id / 4) % village.Houses.Length], 950);
            if (kind == 1) return CabinetJob(village, 1300);
            if (kind == 2)
            {
                var brzozowoPoles = new[] { 31f, 56f, 6f, 81f };
                var pole = village == Brzozowo ? new Vector3(7, 0, brzozowoPoles[(id / 4) % 4]) : village.Pole;
                return PoleJob(village, pole, 1600);
            }
            return TowerJob(place % 2 == 0 ? Brzozowo : Dabrowa, 2600);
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
        private void Sign(string text, Vector3 position, float size, Color color, float yaw = -90f)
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
            label.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }
    }
}
