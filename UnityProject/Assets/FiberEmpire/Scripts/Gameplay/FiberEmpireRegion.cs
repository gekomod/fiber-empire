using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // The big map: two country roads, four villages, and the kinds of work each one offers.
    public sealed partial class FiberEmpireBootstrap
    {
        private sealed class HouseSpot
        {
            public Vector3 At;
            public float Yaw;
            public string Address;
        }

        private sealed class Village
        {
            public string Name;
            public Vector3 Centre, Cabinet, Pole;
            public HouseSpot[] Houses;
        }

        private const float MainRoadStart = -45f, MainRoadEnd = 405f, CrossRoadHalf = 265f, RoadHalfWidth = 4.1f;
        private static float CrossRoadZ(float x) { return 170f + Mathf.Sin(x * .02f) * 2f; }

        private static readonly Village Brzozowo = new Village
        {
            Name = "Brzozowo", Centre = new Vector3(0, 0, 45), Cabinet = new Vector3(6.2f, 0, 57), Pole = new Vector3(7, 0, 31),
            Houses = new[]
            {
                Spot(-17, 58, 90, "ul. Lipowa 8"), Spot(11.8f, 13, -90, "ul. Polna 4"), Spot(-16, 15, 90, "ul. Ogrodowa 2"),
                Spot(17, 82, -90, "ul. Leśna 15"), Spot(-10.5f, 3, 90, "ul. Krótka 1")
            }
        };
        private static readonly Village Lipiny = MainRoadVillage("Lipiny", 325f);
        private static readonly Village Dabrowa = CrossRoadVillage("Dąbrowa", 205f);
        private static readonly Village Olszyna = CrossRoadVillage("Olszyna", -205f);
        private static readonly Village[] Villages = { Brzozowo, Lipiny, Dabrowa, Olszyna };

        private static Vector3 DabrowaTower { get { return new Vector3(238f, 0f, CrossRoadZ(238f) + 24f); } }
        private static readonly Vector3 BrzozowoTower = new Vector3(53, 0, 78);

        private static HouseSpot Spot(float x, float z, float yaw, string address)
        {
            return new HouseSpot { At = new Vector3(x, 0, z), Yaw = yaw, Address = address };
        }

        private static Village MainRoadVillage(string name, float z)
        {
            var streets = new[] { "Szkolna", "Kwiatowa", "Słoneczna" };
            var houses = new List<HouseSpot>();
            for (int i = 0; i < 8; i++)
            {
                float at = z - 36f + i / 2 * 24f, side = i % 2 == 0 ? -1f : 1f;
                houses.Add(Spot(RoadBend(at) + side * 14f, at + side * 3f, side < 0 ? 90f : -90f, "ul. " + streets[i % 3] + " " + (i + 1)));
            }
            return new Village
            {
                Name = name, Centre = new Vector3(0, 0, z), Houses = houses.ToArray(),
                Cabinet = new Vector3(RoadBend(z + 24f) + 6.6f, 0, z + 24f), Pole = new Vector3(RoadBend(z) + 7.2f, 0, z)
            };
        }

        private static Village CrossRoadVillage(string name, float x)
        {
            var streets = new[] { "Łąkowa", "Młyńska", "Brzozowa" };
            var houses = new List<HouseSpot>();
            for (int i = 0; i < 8; i++)
            {
                float at = x - 36f + i / 2 * 24f, side = i % 2 == 0 ? -1f : 1f;
                houses.Add(Spot(at + side * 3f, CrossRoadZ(at) + side * 15f, side < 0 ? 0f : 180f, "ul. " + streets[i % 3] + " " + (i + 2)));
            }
            return new Village
            {
                Name = name, Centre = new Vector3(x, 0, CrossRoadZ(x)), Houses = houses.ToArray(),
                Cabinet = new Vector3(x - 12f, 0, CrossRoadZ(x - 12f) - 6.6f), Pole = new Vector3(x + 2f, 0, CrossRoadZ(x + 2f) + 7f)
            };
        }

        // Where to park: the lane of the road next to the given spot.
        private static Vector3 RoadStop(Village village, Vector3 near)
        {
            if (village == Dabrowa || village == Olszyna)
                return new Vector3(near.x - 2f, 0, CrossRoadZ(near.x - 2f) + Mathf.Sign(near.z - CrossRoadZ(near.x)) * 1.8f);
            return new Vector3(RoadBend(near.z - 2f) + (near.x < RoadBend(near.z) ? -1.8f : 1.8f), 0, near.z - 2f);
        }

        private static MissionStep At(StepKind kind, string title, string done, Vector3 at, int tool, bool aloft = false)
        {
            return NewStep(kind, title, done, at.x, at.z, tool, aloft);
        }

        private static MissionStep DriveTo(Village village, Vector3 near)
        {
            return At(StepKind.Drive, "Jedź: " + village.Name, "Jesteś na miejscu.", RoadStop(village, near), 4);
        }

        private static void HousePoints(HouseSpot house, out Vector3 cable, out Vector3 box, out Vector3 ont)
        {
            var front = Quaternion.Euler(0, house.Yaw, 0) * Vector3.forward;
            var right = new Vector3(front.z, 0, -front.x);
            cable = house.At + front * 7f;
            box = house.At + front * 4.7f + right * 1.4f;
            ont = house.At + front * 4.9f - right * .8f;
        }

        private static Mission HouseJob(Village village, HouseSpot house, int reward)
        {
            Vector3 cable, box, ont;
            HousePoints(house, out cable, out box, out ont);
            var front = Quaternion.Euler(0, house.Yaw, 0) * Vector3.forward;
            var door = house.At + front * 5f - new Vector3(front.z, 0, -front.x) * 1.6f;
            return new Mission { Title = village.Name + ": przyłącze, " + house.Address, Reward = reward, Xp = 150, Clients = 1, Look = house.Address.Length, LookYaw = house.Yaw, Steps = new[]
            {
                DriveTo(village, house.At),
                At(StepKind.Talk, "Porozmawiaj z klientem", "Umowa podpisana.", door, 4),
                At(StepKind.Work, "Rozwiń kabel", "Kabel doprowadzony do domu.", cable, 0),
                At(StepKind.Work, "Zamontuj puszkę na elewacji", "Puszka zamontowana.", box, 1),
                At(StepKind.Work, "Zainstaluj ONT", "ONT zainstalowany.", ont, 3),
                At(StepKind.Measure, "Zmierz sygnał", "Sygnał w normie. Abonent online!", ont, 4)
            } };
        }

        private static Mission CabinetJob(Village village, int reward)
        {
            var at = village.Cabinet + new Vector3(-1.2f, 0, 0);
            return new Mission { Title = village.Name + ": spawanie w szafie FTTH", Reward = reward, Xp = 200, Clients = 12, Steps = new[]
            {
                DriveTo(village, village.Cabinet),
                At(StepKind.Work, "Otwórz szafę", "Szafa otwarta.", at, 4),
                At(StepKind.Splice, "Zespawaj włókna", "Spawy wykonane.", at, 2),
                At(StepKind.Patch, "Wepnij klientów w splitter", "Klienci podłączeni.", at, 2),
                At(StepKind.Measure, "Zmierz tłumienie", "Tłumienie w normie.", at, 4),
                At(StepKind.Work, "Zamknij szafę", "Szafa zamknięta.", at, 4)
            } };
        }

        private static Mission PoleJob(Village village, Vector3 pole, int reward)
        {
            var foot = LadderApproach(pole);
            var side = foot + new Vector3(-.55f, 0, -2.5f);
            return new Mission { Title = village.Name + ": awaria na słupie", Reward = reward, Xp = 250, Clients = 6, Pole = pole, Steps = new[]
            {
                DriveTo(village, pole),
                At(StepKind.Work, "Ustaw pachołki", "Teren zabezpieczony.", side, 4),
                At(StepKind.Climb, "Wejdź na drabinę", "Jesteś na górze.", foot, 4),
                At(StepKind.Splice, "Zespawaj zerwany kabel", "Kabel naprawiony.", foot, 2, true),
                At(StepKind.Descend, "Zejdź z drabiny", "Zszedłeś z drabiny.", foot, 4),
                At(StepKind.Measure, "Sprawdź łącze", "Usługa przywrócona.", side, 4)
            } };
        }

        // The first big build: a trench for the main line, then the server room itself.
        private static Mission ServerJob()
        {
            var c = ServerCentre;
            var dig = new Vector3(-9.6f, 0, c.z + 1f);
            return new Mission { Title = "Budowa serwerowni i głównego łącza", Reward = 14000, Xp = 500, Clients = 10, Along = new Vector3(-1, 0, 0), Steps = new[]
            {
                At(StepKind.Drive, "Jedź na plac budowy", "Plac budowy przed Tobą.", new Vector3(-1.5f, 0, c.z + 9f), 4),
                At(StepKind.Work, "Wytycz plac pod serwerownię", "Plac wytyczony. Koparka czeka.", c + new Vector3(2f, 0, 0), 4),
                At(StepKind.Dig, "Kop: odcinek 1", "Pierwszy odcinek gotowy.", dig, 4),
                At(StepKind.Dig, "Kop: odcinek 2", "Drugi odcinek gotowy.", dig + new Vector3(-4.2f, 0, 0), 4),
                At(StepKind.Dig, "Kop: odcinek 3", "Wykop gotowy. Wysiądź z koparki.", dig + new Vector3(-8.4f, 0, 0), 4),
                At(StepKind.Work, "Ułóż główny kabel", "Główny kabel ułożony.", new Vector3(-14f, 0, c.z + 3f), 0),
                At(StepKind.Work, "Postaw budynek serwerowni", "Budynek stoi.", c + new Vector3(3f, 0, -1f), 4),
                At(StepKind.Work, "Zamontuj szafy i centralę OLT", "Szafy zamontowane.", c + new Vector3(-1.5f, 0, 0), 4),
                At(StepKind.Splice, "Zespawaj główne łącze", "Łącze zespawane.", c + new Vector3(-1.5f, 0, 1.5f), 2),
                At(StepKind.Measure, "Uruchom i zmierz sygnał", "Internet płynie!", c + new Vector3(-1.5f, 0, 1.5f), 4)
            } };
        }

        // A trench beside a village road for a new cable duct.
        private static Mission DigJob(Village village, int reward)
        {
            bool cross = village == Dabrowa || village == Olszyna;
            var along = cross ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
            var marks = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                if (cross) { float x = village.Centre.x + 4f + i * 4.2f; marks[i] = new Vector3(x, 0, CrossRoadZ(x) - 7.4f); }
                else { float z = village.Centre.z - 16f + i * 4.2f; marks[i] = new Vector3(RoadBend(z) - 7.2f, 0, z); }
            }
            return new Mission { Title = village.Name + ": wykop pod kanalizację", Reward = reward, Xp = 320, Clients = 10, Along = along, Steps = new[]
            {
                DriveTo(village, marks[0]),
                At(StepKind.Dig, "Kop: odcinek 1", "Pierwszy odcinek gotowy.", marks[0], 4),
                At(StepKind.Dig, "Kop: odcinek 2", "Drugi odcinek gotowy.", marks[1], 4),
                At(StepKind.Dig, "Kop: odcinek 3", "Wykop gotowy. Wysiądź z koparki.", marks[2], 4),
                At(StepKind.Work, "Ułóż rurę i kabel", "Kabel w ziemi.", marks[1] + (cross ? new Vector3(0, 0, 1.6f) : new Vector3(1.6f, 0, 0)), 0),
                At(StepKind.Splice, "Zespawaj włókna", "Spawy wykonane.", marks[2] + (cross ? new Vector3(0, 0, 1.6f) : new Vector3(1.6f, 0, 0)), 2)
            } };
        }

        // A cable under the road without breaking the asphalt.
        private static Mission DrillJob(Village village, int reward)
        {
            bool cross = village == Dabrowa || village == Olszyna;
            var across = cross ? new Vector3(0, 0, 1) : new Vector3(1, 0, 0);
            var middle = cross ? new Vector3(village.Centre.x - 22f, 0, CrossRoadZ(village.Centre.x - 22f))
                               : new Vector3(RoadBend(village.Centre.z - 10f), 0, village.Centre.z - 10f);
            var launch = middle - across * 8.5f;
            var beside = cross ? new Vector3(2.2f, 0, 0) : new Vector3(0, 0, 2.2f);
            return new Mission { Title = village.Name + ": przecisk pod drogą", Reward = reward, Xp = 420, Clients = 15, Across = across, Steps = new[]
            {
                DriveTo(village, launch),
                At(StepKind.Work, "Ustaw i zakotw wiertnicę", "Wiertnica zakotwiona.", launch + beside, 4),
                new MissionStep { Kind = StepKind.Drill, Title = "Przewierć się pod drogą", Done = "Przewiert udany!", At = launch, Tool = 4 },
                At(StepKind.Work, "Wciągnij rurę z kablem", "Kabel po drugiej stronie.", middle + across * 6.5f, 0),
                At(StepKind.Measure, "Zmierz ciągłość włókien", "Włókna całe.", middle + across * 6.5f, 4)
            } };
        }

        private static Mission TowerJob(Village village, int reward)
        {
            bool east = village == Dabrowa;
            var tower = east ? DabrowaTower : BrzozowoTower;
            var stop = east ? RoadStop(village, tower) : new Vector3(44, 0, 74);
            return new Mission { Title = village.Name + ": serwis masztu", Reward = reward, Xp = 300, Clients = 25, Steps = new[]
            {
                At(StepKind.Drive, "Jedź: " + village.Name + " (maszt)", "Maszt przed Tobą.", stop, 4),
                At(StepKind.Work, "Sprawdź uziemienie", "Uziemienie sprawne.", tower + new Vector3(-3.5f, 0, -2f), 4),
                At(StepKind.Work, "Wyreguluj antenę sektorową", "Antena ustawiona.", tower + new Vector3(-3.5f, 0, 2f), 1),
                At(StepKind.Measure, "Test łącza radiowego", "Łącze działa z pełną mocą.", tower + new Vector3(-3.5f, 0, 2f), 4)
            } };
        }

        // Roads, the three outer villages, utility poles between them and road signs.
        private void BuildRegion()
        {
            foreach (var village in new[] { Lipiny, Dabrowa, Olszyna })
            {
                foreach (var house in village.Houses) House(house.At, house.Yaw);
                Cabinet(village.Cabinet);
            }
            TelecomTower(DabrowaTower);

            var poleWood = TexMat("wood", new Color(.55f, .45f, .36f), new Vector2(1, 4));
            var dark = Mat(new Color(.05f, .05f, .06f));
            foreach (var village in new[] { Lipiny, Dabrowa, Olszyna }) UtilityPole(village.Pole, poleWood, dark);
            var line = new List<Vector3>();
            for (float z = 111f; z <= 390f; z += 36f)
            {
                var p = new Vector3(RoadBend(z) + 7.2f, 0, z);
                if (Mathf.Abs(z - CrossRoadZ(7f)) > 10f && Mathf.Abs(z - Lipiny.Pole.z) > 14f) UtilityPole(p, poleWood, dark);
                line.Add(p + Vector3.up * 7.9f);
            }
            Cable("Trunk fiber north", dark, .05f, line.ToArray());
            line.Clear();
            for (float x = -250f; x <= 251f; x += 33.3f)
            {
                var p = new Vector3(x, 0, CrossRoadZ(x) + 7f);
                bool nearVillagePole = Mathf.Abs(x - Dabrowa.Pole.x) < 14f || Mathf.Abs(x - Olszyna.Pole.x) < 14f;
                if (Mathf.Abs(x) > 12f && !nearVillagePole) UtilityPole(p, poleWood, dark);
                line.Add(p + Vector3.up * 7.9f);
            }
            Cable("Trunk fiber east-west", dark, .05f, line.ToArray());

            var board = Mat(new Color(.04f, .35f, .18f));
            TownSign("BRZOZOWO", new Vector3(RoadBend(112f) + 6.2f, 0, 112f), 0f, board);
            TownSign("LIPINY", new Vector3(RoadBend(272f) + 6.2f, 0, 272f), 0f, board);
            TownSign("DĄBROWA", new Vector3(155f, 0, CrossRoadZ(155f) - 6.2f), 90f, board);
            TownSign("OLSZYNA", new Vector3(-155f, 0, CrossRoadZ(-155f) + 6.2f), -90f, board);
            TownSign("↑ LIPINY\n← OLSZYNA\nDĄBROWA →", new Vector3(RoadBend(158f) + 7f, 0, 158f), 0f, board);
        }

        private void UtilityPole(Vector3 p, Material wood, Material dark)
        {
            Block(new GameObject("Pole footing").transform, p + Vector3.up * 2f, new Vector3(.4f, 4f, .4f));
            Deco(PrimitiveType.Cylinder, "Wooden utility pole", p + Vector3.up * 4.2f, new Vector3(.3f, 4.2f, .3f), wood);
            Deco(PrimitiveType.Cube, "Crossarm", p + Vector3.up * 7.9f, new Vector3(1.4f, .1f, .1f), dark);
        }

        // yaw is the direction of travel of a driver who should be able to read the sign.
        private void TownSign(string text, Vector3 p, float yaw, Material board)
        {
            var facing = Quaternion.Euler(0, yaw, 0);
            int lines = text.Split('\n').Length;
            float height = .5f + lines * .5f;
            var holder = new GameObject("Road sign footing").transform;
            holder.position = p;
            Block(holder, Vector3.up, new Vector3(.3f, 2f, .3f));
            Deco(PrimitiveType.Cylinder, "Sign post", p + Vector3.up * 1f, new Vector3(.12f, 1f, .12f), board);
            Deco(PrimitiveType.Cube, "Sign plate", p + Vector3.up * (1.9f + height * .5f), new Vector3(2.8f, height, .08f), board, new Vector3(0, yaw, 0));
            Sign(text, p + Vector3.up * (1.9f + height * .5f) - facing * Vector3.forward * .07f, .06f, Color.white, yaw);
        }

        private Village VillageNear(Vector3 p)
        {
            foreach (var village in Villages) if (FlatDistance(p, village.Centre) < 62f) return village;
            return null;
        }

        private Village lastVillage = Brzozowo;

        private void UpdateLocation()
        {
            if (Interior != 0) return;
            var village = VillageNear(player.transform.position);
            if (village == null || village == lastVillage) return;
            lastVillage = village;
            if (Time.time >= noticeUntil) Notify("Wjeżdżasz do: " + village.Name, 3);
        }
    }
}
