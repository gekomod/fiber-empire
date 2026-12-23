using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // FiberNet headquarters and the orders handed out on its computer.
    public sealed partial class FiberEmpireBootstrap
    {
        private static readonly Vector3 HqCentre = new Vector3(-21f, 0f, 146f);

        private bool orderActive = true;
        private int orderId, story, orderStory;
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
                if (orderStory >= 0 && orderStory < Missions.Length) return Missions[orderStory];
                if (orderMission == null || orderMissionId != orderId)
                {
                    orderMission = CreateOrder(orderId);
                    orderMissionId = orderId;
                }
                return orderMission;
            }
        }

        // The hand-made mission whose props are in play, or -1.
        private int MissionIndex { get { return orderActive ? orderStory : -1; } }

        private int Tier { get { return Mathf.Min(3, jobs / 4); } }

        // New jobs after the first five: the order number picks the kind of work and the village.
        private static Mission CreateOrder(int id)
        {
            if (id >= BlockOrder) return BlockJob(Mathf.Min(id - BlockOrder, Blocks.Length - 1));
            int kind = id % 6, place = id / 6 + id;
            var village = Villages[place % Villages.Length];
            var outer = Villages[1 + place % 3];
            if (kind == 0) return HouseJob(village, village.Houses[(id / 4) % village.Houses.Length], 950);
            if (kind == 1) return CabinetJob(village, 1300);
            if (kind == 2)
            {
                var brzozowoPoles = new[] { 31f, 56f, 6f, 81f };
                var pole = village == Brzozowo ? new Vector3(7, 0, brzozowoPoles[(id / 4) % 4]) : village.Pole;
                return PoleJob(village, pole, 1600);
            }
            if (kind == 3) return TowerJob(place % 2 == 0 ? Brzozowo : Dabrowa, 2600);
            if (kind == 4) return DigJob(outer, 4200);
            return DrillJob(outer, 5600);
        }

        private GameObject hqModel, serverModel, hqBuilding;

        private static Transform Part(GameObject root, string name)
        {
            if (!root) return null;
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        // An invisible solid box; it follows its parent, so hidden parts of a building do not collide.
        private void Solid(string name, Vector3 position, Vector3 size, Transform parent = null)
        {
            var holder = new GameObject(name + " footing").transform;
            holder.position = position;
            Block(holder, Vector3.zero, size);
            if (parent) holder.SetParent(parent, true);
        }

        private void BuildHeadquarters()
        {
            var c = HqCentre;
            if (hqModel != null) hqBuilding = PlaceModel(hqModel, "FiberNet headquarters", c, 0f);
            Solid("HQ back wall", c + new Vector3(-4.5f, 2.3f, 0), new Vector3(.3f, 4.6f, 12.3f));
            Solid("HQ side wall", c + new Vector3(0, 2.3f, -6f), new Vector3(9f, 4.6f, .3f));
            Solid("HQ side wall", c + new Vector3(0, 2.3f, 6f), new Vector3(9f, 4.6f, .3f));
            foreach (float z in new[] { -4.65f, 4.65f })
                Solid("HQ front glazing", c + new Vector3(4.45f, 2f, z), new Vector3(.2f, 4f, 2.5f));
            Solid("Desk", c + new Vector3(-2.3f, .8f, 0), new Vector3(.9f, .2f, 2.6f));
            Solid("Office rack", c + new Vector3(-3.7f, 1.1f, 4.4f), new Vector3(.9f, 2.2f, 1.1f));
            Solid("Office shelves", c + new Vector3(-3.9f, 1.1f, -4.6f), new Vector3(.75f, 2.2f, 2.3f));
        }

        // Lettering that reads correctly from the street side.
        private GameObject Sign(string text, Vector3 position, float size, Color color, float yaw = -90f)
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
            return label.gameObject;
        }
    }
}
