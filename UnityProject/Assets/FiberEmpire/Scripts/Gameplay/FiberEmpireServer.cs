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
            var wall = TexMat("concrete", new Color(.82f, .85f, .9f), new Vector2(3, 1), .2f);
            var floor = TexMat("paving", new Color(.75f, .75f, .78f), new Vector2(5, 5));
            var navy = Mat(new Color(.03f, .13f, .26f), .2f);
            var dark = Mat(new Color(.06f, .07f, .09f), .4f);
            var orange = Mat(new Color(.98f, .45f, .05f));
            var green = Mat(new Color(.15f, .95f, .35f));
            var cable = Mat(new Color(.05f, .35f, .9f));

            serverPlot = new GameObject("Server room plot");
            foreach (float x in new[] { -4f, 4f })
                foreach (float z in new[] { -4f, 4f })
                    GroupBox(serverPlot, "Plot post", c + new Vector3(x, .5f, z), new Vector3(.1f, 1f, .1f), orange);
            foreach (float z in new[] { -4f, 4f }) GroupBox(serverPlot, "Plot tape", c + new Vector3(0, .85f, z), new Vector3(8f, .08f, .02f), orange);
            GroupBox(serverPlot, "Plot tape", c + new Vector3(-4f, .85f, 0), new Vector3(.02f, .08f, 8f), orange);

            serverShell = new GameObject("Server room");
            GroupBox(serverShell, "Server floor", c + new Vector3(0, .03f, 0), new Vector3(8f, .1f, 8f), floor);
            GroupBox(serverShell, "Server back wall", c + new Vector3(-4f, 1.8f, 0), new Vector3(.3f, 3.6f, 8.3f), wall, true);
            GroupBox(serverShell, "Server side wall", c + new Vector3(0, 1.8f, -4f), new Vector3(8f, 3.6f, .3f), wall, true);
            GroupBox(serverShell, "Server side wall", c + new Vector3(0, 1.8f, 4f), new Vector3(8f, 3.6f, .3f), wall, true);
            GroupBox(serverShell, "Server roof", c + new Vector3(-1.5f, 3.7f, 0), new Vector3(5.2f, .2f, 8.6f), navy);
            GroupBox(serverShell, "Server sign board", c + new Vector3(4f, 3.5f, 0), new Vector3(.2f, .7f, 8.4f), navy);
            var label = Sign("SERWEROWNIA", c + new Vector3(4.12f, 3.5f, 0), .07f, Color.white);
            Parented(label, serverShell);
            foreach (float z in new[] { -4f, 4f }) GroupBox(serverShell, "Server post", c + new Vector3(4f, 1.6f, z), new Vector3(.25f, 3.2f, .25f), navy);

            serverRacks = new GameObject("Server racks");
            for (int r = 0; r < 4; r++)
            {
                var at = c + new Vector3(-3.3f, 1.15f, -2.7f + r * 1.8f);
                GroupBox(serverRacks, "Rack", at, new Vector3(.8f, 2.2f, 1.1f), dark, true);
                for (int i = 0; i < 9; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        var light = Deco(PrimitiveType.Cube, "Rack light", at + new Vector3(.41f, -.9f + i * .22f, -.3f + k * .25f), new Vector3(.02f, .04f, .09f), green);
                        Parented(light, serverRacks); serverLights.Add(light);
                    }
                Parented(Cable("Patch cable", cable, .04f, at + new Vector3(.3f, 1.12f, 0), c + new Vector3(-2.6f, 2.9f, -2.7f + r * 1.8f), c + new Vector3(-2.6f, 2.9f, 0)), serverRacks);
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
            var wall = TexMat("concrete", new Color(.9f, .92f, .95f), new Vector2(3, 1), .15f);
            var navy = Mat(new Color(.03f, .13f, .26f), .2f);
            var glassy = Mat(new Color(.16f, .34f, .5f), .6f);
            var steel = Mat(new Color(.6f, .63f, .66f), .6f);
            var wood = TexMat("wood", Color.white, Vector2.one);

            // Level 2: warehouse bay with shelving beside the office.
            hqLevel2 = new GameObject("Headquarters warehouse");
            var w = c + new Vector3(-1f, 0, 10f);
            GroupBox(hqLevel2, "Warehouse back", w + new Vector3(-4f, 1.7f, 0), new Vector3(.25f, 3.4f, 7f), wall, true);
            GroupBox(hqLevel2, "Warehouse side", w + new Vector3(0, 1.7f, 3.5f), new Vector3(8f, 3.4f, .25f), wall, true);
            GroupBox(hqLevel2, "Warehouse roof", w + new Vector3(0, 3.5f, 0), new Vector3(8.6f, .16f, 7.4f), navy);
            foreach (float z in new[] { -3.4f, 3.4f }) GroupBox(hqLevel2, "Warehouse post", w + new Vector3(4f, 1.7f, z), new Vector3(.2f, 3.4f, .2f), steel);
            for (int level = 0; level < 3; level++)
            {
                GroupBox(hqLevel2, "Shelf", w + new Vector3(-3.4f, .5f + level * .8f, 0), new Vector3(.9f, .07f, 6f), steel);
                for (int i = 0; i < 5; i++)
                    GroupBox(hqLevel2, "Crate", w + new Vector3(-3.4f, .75f + level * .8f, -2.4f + i * 1.2f), new Vector3(.7f, .42f, .8f), wood);
            }

            // Level 3: an upper office floor with a rooftop mast.
            hqLevel3 = new GameObject("Headquarters upper floor");
            GroupBox(hqLevel3, "Upper floor", c + new Vector3(-2.3f, 6.4f, 0), new Vector3(4.4f, 3.2f, 12f), wall);
            for (int i = -2; i <= 2; i++) GroupBox(hqLevel3, "Upper window", c + new Vector3(-.08f, 6.45f, i * 2.3f), new Vector3(.06f, 1.7f, 1.7f), glassy);
            GroupBox(hqLevel3, "Upper roof", c + new Vector3(-2.3f, 8.1f, 0), new Vector3(4.9f, .2f, 12.6f), navy);
            GroupBox(hqLevel3, "Mast", c + new Vector3(-3f, 11f, 4f), new Vector3(.14f, 6f, .14f), steel);
            for (int i = 0; i < 3; i++) GroupBox(hqLevel3, "Antenna", c + new Vector3(-3f + Mathf.Cos(i * 2.1f) * .35f, 13f, 4f + Mathf.Sin(i * 2.1f) * .35f), new Vector3(.14f, 1.1f, .26f), Mat(new Color(.92f, .93f, .95f)));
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
            if (serverRacks && serverRacks.activeSelf)
                for (int i = 0; i < serverLights.Count; i++)
                    serverLights[i].SetActive(Mathf.Repeat(Time.time * (1f + i % 7 * .37f) + i * .13f, 1f) < .72f);
        }
    }
}
