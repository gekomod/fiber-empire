using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // The server room with the main internet uplink, the grown headquarters and the people in them.
    public sealed partial class FiberEmpireBootstrap
    {
        private static readonly Vector3 ServerCentre = new Vector3(-29f, 0f, 128f);
        private bool serverBuilt;
        private GameObject serverPlot, serverShell, serverRacks, trunkCable, hqLevel2, hqLevel3;
        private readonly List<GameObject> serverLights = new List<GameObject>();
        private readonly List<Person> staffPeople = new List<Person>();
        private Person customer;
        private Mission customerMission;
        private int shownStaff = -1;
        private readonly List<Transform> cabinetDoors = new List<Transform>();
        private readonly List<Vector3> cabinetSpots = new List<Vector3>();
        private readonly List<float> doorAngles = new List<float>();
        private readonly List<Quaternion> doorRests = new List<Quaternion>();

        // The model is exported with the door open (112 degrees); zero here means shut.
        private void UpdateCabinets()
        {
            var step = CurrentStep;
            bool inside = orderActive && (step.Kind == StepKind.Splice || step.Kind == StepKind.Patch || step.Kind == StepKind.Measure || step.Title == "Zamknij szafę");
            for (int i = 0; i < cabinetDoors.Count; i++)
            {
                float wanted = inside && FlatDistance(step.At, cabinetSpots[i] + new Vector3(-1.2f, 0, 0)) < .5f ? 112f : 0f;
                doorAngles[i] = Mathf.MoveTowards(doorAngles[i], wanted, 140f * Time.deltaTime);
                cabinetDoors[i].localRotation = doorRests[i] * Quaternion.Euler(0, doorAngles[i] - 112f, 0);
            }
        }

        private void Parented(GameObject part, GameObject group) { part.transform.SetParent(group.transform, true); }

        private void GroupBox(GameObject group, string name, Vector3 at, Vector3 size, Material material, bool solid = false)
        {
            Parented(Deco(PrimitiveType.Cube, name, at, size, material), group);
            if (!solid) return;
            var holder = new GameObject(name + " footing");
            holder.transform.position = at;
            Block(holder.transform, Vector3.zero, size);
            Parented(holder, group);
        }

        private void BuildServerRoom()
        {
            var c = ServerCentre;
            var orange = Mat(new Color(.98f, .45f, .05f));
            var green = Mat(new Color(.15f, .95f, .35f));
            var cable = Mat(new Color(.05f, .35f, .9f));

            serverPlot = new GameObject("Server room plot");
            foreach (float x in new[] { -4f, 4f })
                foreach (float z in new[] { -4f, 4f })
                    GroupBox(serverPlot, "Plot post", c + new Vector3(x, .5f, z), new Vector3(.1f, 1f, .1f), orange);
            foreach (float z in new[] { -4f, 4f }) GroupBox(serverPlot, "Plot tape", c + new Vector3(0, .85f, z), new Vector3(8f, .08f, .02f), orange);
            GroupBox(serverPlot, "Plot tape", c + new Vector3(-4f, .85f, 0), new Vector3(.02f, .08f, 8f), orange);

            var building = serverModel != null ? PlaceModel(serverModel, "FiberNet server room", c, 0f) : null;
            var shell = Part(building, "shell"); var racks = Part(building, "racks");
            serverShell = shell ? shell.gameObject : new GameObject("Server room");
            serverRacks = racks ? racks.gameObject : new GameObject("Server racks");
            Solid("Server back wall", c + new Vector3(-4f, 1.8f, 0), new Vector3(.3f, 3.6f, 8.3f), serverShell.transform);
            foreach (float z in new[] { -4f, 4f }) Solid("Server side wall", c + new Vector3(0, 1.8f, z), new Vector3(8f, 3.6f, .3f), serverShell.transform);
            foreach (float z in new[] { -3f, 3f }) Solid("Server glazing", c + new Vector3(3.95f, 1.6f, z), new Vector3(.2f, 3.2f, 1.7f), serverShell.transform);
            for (int r = 0; r < 4; r++)
            {
                var at = c + new Vector3(-3.3f, 1.15f, -2.7f + r * 1.8f);
                Solid("Rack", at, new Vector3(.8f, 2.2f, 1.1f), serverRacks.transform);
                for (int i = 0; i < 9; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        var light = Deco(PrimitiveType.Cube, "Rack light", at + new Vector3(.41f, -.9f + i * .22f, .22f + k * .06f), new Vector3(.012f, .018f, .025f), green);
                        Parented(light, serverRacks); serverLights.Add(light);
                    }
            }

            // The blue main line: from the trunk by the road into the building.
            trunkCable = Cable("Main uplink", cable, .14f, new Vector3(RoadBend(c.z) - 4.3f, .08f, c.z + 1f), new Vector3(-4f, .09f, c.z + 1f),
                new Vector3(c.x + 3.8f, .09f, c.z + 1f), c + new Vector3(-2.6f, .1f, 1f), c + new Vector3(-2.6f, 2.9f, 0));
            ShowServerState();
        }

        // What exists depends on how far the construction job has come.
        private void ShowServerState()
        {
            int stage = serverBuilt ? 99 : orderActive && orderStory == 1 ? missionStage : 0;
            // Steps of the job: 0 drive, 1 stake out, 2-4 dig, 5 lay cable, 6 walls, 7 racks.
            if (serverPlot) serverPlot.SetActive(!serverBuilt && stage >= 2 && stage < 7);
            if (trunkCable) trunkCable.SetActive(stage >= 6);
            if (serverShell) serverShell.SetActive(stage >= 7);
            if (serverRacks) serverRacks.SetActive(stage >= 8);
        }

        private void BuildHqLevels()
        {
            var c = HqCentre;
            // The model carries both extensions; each gets its solid walls.
            var warehouse = Part(hqBuilding, "level2"); var upper = Part(hqBuilding, "level3");
            hqLevel2 = warehouse ? warehouse.gameObject : new GameObject("Headquarters warehouse");
            hqLevel3 = upper ? upper.gameObject : new GameObject("Headquarters upper floor");
            var w = c + new Vector3(-1f, 0, 10f);
            Solid("Warehouse back", w + new Vector3(-4f, 1.7f, 0), new Vector3(.25f, 3.4f, 7f), hqLevel2.transform);
            Solid("Warehouse side", w + new Vector3(0, 1.7f, 3.5f), new Vector3(8f, 3.4f, .25f), hqLevel2.transform);
            Solid("Warehouse shelves", w + new Vector3(-3.4f, 1.2f, 0), new Vector3(.9f, 2.4f, 6f), hqLevel2.transform);
            ShowHqLevel();
        }

        private void ShowHqLevel()
        {
            if (hqLevel2) hqLevel2.SetActive(hqLevel >= 2);
            if (hqLevel3) hqLevel3.SetActive(hqLevel >= 3);
        }

        // Hired technicians work around the headquarters, one character each.
        private void UpdateStaff()
        {
            if (shownStaff == staff || workerModel == null) return;
            shownStaff = staff;
            foreach (var person in staffPeople) RemovePerson(person);
            staffPeople.Clear();
            var c = HqCentre;
            var from = new[] { new Vector3(2f, .1f, -3f), new Vector3(8f, .05f, 4f), new Vector3(-3.2f, .1f, 2.6f), new Vector3(10f, .05f, -5f),
                new Vector3(1f, .1f, 9f), new Vector3(-1f, .1f, -4.6f), new Vector3(6f, .05f, -1.5f), new Vector3(-2f, .1f, 11f) };
            var to = new[] { new Vector3(2f, .1f, 3f), new Vector3(8f, .05f, -4f), new Vector3(-3.2f, .1f, 2.6f), new Vector3(14f, .05f, -5f),
                new Vector3(1f, .1f, 12f), new Vector3(-1f, .1f, -4.6f), new Vector3(12f, .05f, -1.5f), new Vector3(-2f, .1f, 8f) };
            for (int i = 0; i < staff && i < from.Length; i++)
            {
                var person = SpawnPerson(workerModel, c + from[i], c + to[i], 90f, i);
                if (person != null) staffPeople.Add(person);
            }
        }

        // The customer waits at the door while a house job is active.
        private void UpdateCustomer()
        {
            if (customer != null && customer.Talking && !DialogOpen) customer.Talking = false;
            var mission = Current;
            if (customerMission == mission) return;
            customerMission = mission;
            RemovePerson(customer); customer = null;
            var talk = StepOfKind(mission, StepKind.Talk);
            if (talk != null) customer = SpawnPerson(mission.Look, Grounded(talk.At), Grounded(talk.At), mission.LookYaw);
        }

        private void UpdateWorld()
        {
            DeliverMachines();
            AnimateMachines();
            ShowServerState();
            UpdateStaff();
            UpdateCustomer();
            UpdateCabinets();
            if (serverRacks && serverRacks.activeSelf)
                for (int i = 0; i < serverLights.Count; i++)
                    serverLights[i].SetActive(Mathf.Repeat(Time.time * (1f + i % 7 * .37f) + i * .13f, 1f) < .72f);
        }
    }
}
