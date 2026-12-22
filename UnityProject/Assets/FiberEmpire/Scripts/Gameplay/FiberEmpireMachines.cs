using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Excavator and drilling rig: delivered to the site, operated by the player.
    public sealed partial class FiberEmpireBootstrap
    {
        private Transform excavator, drill, pickup, companyVan;
        private bool operating;
        private float machineYaw, armTime = -1f;
        private Vector3 excavatorParked, drillParked;
        private Mission machineMission;
        private readonly List<Transform> arm = new List<Transform>();
        private readonly List<Quaternion> armRest = new List<Quaternion>();
        private Transform drillRod;
        private Material soilMaterial, trenchMaterial;
        private readonly List<GameObject> trenches = new List<GameObject>();

        private Vector3 ExcavatorYard { get { return new Vector3(HqCentre.x + 9f, 0, HqCentre.z - 13f); } }
        private Vector3 DrillYard { get { return new Vector3(HqCentre.x + 4f, 0, HqCentre.z - 13f); } }
        private Vector3 SpareCarYard { get { return new Vector3(HqCentre.x + 8f, 0, HqCentre.z + 11f); } }

        private Transform PlaceMachine(GameObject model, string name, Vector3 at, float yawDegrees, Vector3 centre, Vector3 size)
        {
            var machine = PlaceModel(model, name, at, yawDegrees);
            if (!machine) return null;
            Block(machine.transform, centre, size);
            return machine.transform;
        }

        private void BuildMachines()
        {
            companyVan = driveVan;
            excavator = PlaceMachine(excavatorModel, "FiberNet excavator", ExcavatorYard, 180f, new Vector3(0, 1.2f, -.2f), new Vector3(2.2f, 2.2f, 3.2f));
            drill = PlaceMachine(drillModel, "FiberNet drilling rig", DrillYard, 180f, new Vector3(0, .8f, -.2f), new Vector3(2f, 1.4f, 3.6f));
            pickup = PlaceMachine(pickupModel, "FiberNet pickup", SpareCarYard, -90f, new Vector3(0, 1.2f, 0), new Vector3(2.2f, 2f, 5.2f));
            if (excavator)
                foreach (var part in new[] { "arm_boom", "arm_stick", "arm_bucket" })
                    foreach (var child in excavator.GetComponentsInChildren<Transform>(true))
                        if (child.name == part) { arm.Add(child); armRest.Add(Quaternion.Inverse(excavator.rotation) * child.rotation); break; }
            if (drill)
                foreach (var child in drill.GetComponentsInChildren<Transform>(true))
                    if (child.name == "rod") drillRod = child;
            soilMaterial = TexMat("soil", Color.white, new Vector2(1, 2));
            trenchMaterial = Mat(new Color(.12f, .08f, .05f));
            excavatorParked = ExcavatorYard; drillParked = DrillYard;
            UseVehicle(carChoice);
        }

        // The player drives whichever car is selected; the other one waits in the yard.
        private void UseVehicle(int choice)
        {
            carChoice = choice == 1 && Owns(Item.Pickup) ? 1 : 0;
            var wanted = carChoice == 1 ? pickup : companyVan;
            var other = carChoice == 1 ? companyVan : pickup;
            if (other) other.gameObject.SetActive(other == companyVan || Owns(Item.Pickup));
            if (!wanted) return;
            wanted.gameObject.SetActive(true);
            if (driveVan && driveVan != wanted)
            {
                var position = driveVan.position; var rotation = driveVan.rotation;
                driveVan.position = SpareCarYard; driveVan.rotation = Quaternion.Euler(0, -90f, 0);
                wanted.position = position; wanted.rotation = rotation;
                driveVan = wanted; vanYaw = wanted.eulerAngles.y;
            }
        }

        private MissionStep StepOfKind(Mission mission, StepKind kind)
        {
            foreach (var step in mission.Steps) if (step.Kind == kind) return step;
            return null;
        }

        // Send the machines a job needs to its site; everything else goes back to the yard.
        private void DeliverMachines()
        {
            var mission = Current;
            if (excavator) excavator.gameObject.SetActive(Owns(Item.Excavator) || StepOfKind(mission, StepKind.Dig) != null);
            if (drill) drill.gameObject.SetActive(Owns(Item.Drill) || StepOfKind(mission, StepKind.Drill) != null);
            if (machineMission == mission) return;
            machineMission = mission;
            foreach (var old in trenches) if (old) Destroy(old);
            trenches.Clear();

            var dig = StepOfKind(mission, StepKind.Dig);
            if (excavator)
            {
                // Parked short of the first mark, facing along the trench.
                var along = dig != null ? mission.Along : new Vector3(0, 0, -1);
                excavatorParked = dig != null ? dig.At - along * 4.3f : ExcavatorYard;
                excavator.position = Grounded(excavatorParked);
                excavator.rotation = Quaternion.LookRotation(along);
                // A job resumed after a restart keeps the trench already dug.
                for (int i = 0; i < StepIndex; i++)
                    if (mission.Steps[i].Kind == StepKind.Dig) AddTrench(mission.Steps[i].At, mission.Along);
            }
            var bore = StepOfKind(mission, StepKind.Drill);
            if (drill)
            {
                var across = bore != null ? mission.Across : new Vector3(0, 0, -1);
                drillParked = bore != null ? bore.At : DrillYard;
                drill.position = Grounded(drillParked);
                drill.rotation = Quaternion.LookRotation(across);
            }
        }

        private static Vector3 Grounded(Vector3 p) { p.y = GroundHeight(p.x, p.z); return p; }

        private bool NearMachine()
        {
            if (driving || operating || onLadder || !excavator || !excavator.gameObject.activeSelf) return false;
            return FlatDistance(player.transform.position, excavator.position) < 3.6f;
        }

        private Vector3 BucketPoint { get { return excavator.position + excavator.forward * 4.3f; } }

        private void EnterExcavator()
        {
            operating = true; running = false;
            machineYaw = chaseYaw = excavator.eulerAngles.y;
            player.gameObject.SetActive(false);
            Notify("Joystick: jazda i obrót. Podjedź łyżką do znacznika i naciśnij dłoń.", 6);
        }

        private void ExitExcavator()
        {
            operating = false;
            var spot = excavator.position - excavator.right * 2.4f;
            if (Blocked(spot + Vector3.up, new Vector3(.3f, .6f, .3f), Quaternion.identity)) spot = excavator.position + excavator.right * 2.4f;
            spot.y = GroundHeight(spot.x, spot.z) + .12f;
            player.transform.position = spot;
            player.gameObject.SetActive(true);
            yaw = excavator.eulerAngles.y; pitch = 10f;
            if (workerAnimation != null) workerAnimation.Play("Idle");
        }

        private void UpdateExcavator(float steer, float throttle)
        {
            // Tracks: it can turn on the spot.
            float heading = machineYaw + steer * 55f * Time.deltaTime;
            var position = excavator.position + Quaternion.Euler(0, heading, 0) * Vector3.forward * (throttle * 3.2f * Time.deltaTime);
            position.y = GroundHeight(position.x, position.z);
            var half = new Vector3(1.05f, .8f, 1.55f);
            bool hits = Blocked(position + Vector3.up * 1.3f, half, Quaternion.Euler(0, heading, 0), excavator);
            if (!hits || Blocked(excavator.position + Vector3.up * 1.3f, half, Quaternion.Euler(0, machineYaw, 0), excavator))
            {
                machineYaw = heading;
                excavator.position = position;
                excavator.rotation = Quaternion.Euler(0, machineYaw, 0);
            }
            vanSpeed = throttle * 3.2f;   // drives the engine sound
            player.transform.position = excavator.position;
            player.transform.rotation = excavator.rotation;
        }

        private void FollowExcavator()
        {
            chaseYaw = Mathf.LerpAngle(chaseYaw, machineYaw + 28f, Time.deltaTime * 3f);
            var rotation = Quaternion.Euler(20f, chaseYaw, 0);
            cam.position = excavator.position + Vector3.up * 2.2f + rotation * new Vector3(0f, .5f, farCamera ? -15f : -10f);
            cam.rotation = rotation;
        }

        // Boom down, curl the bucket, lift: one bite of the trench.
        private void AnimateMachines()
        {
            float dip = 0f, curl = 0f;
            if (armTime >= 0f && Working)
            {
                armTime += Time.deltaTime;
                float u = Mathf.Clamp01(armTime / workTotal);
                dip = Mathf.Sin(u * Mathf.PI);
                curl = Mathf.Sin(Mathf.Clamp01((u - .35f) / .65f) * Mathf.PI);
            }
            if (arm.Count == 3)
            {
                float a = dip * 24f, b = a - dip * 8f + curl * 22f, c = b + curl * 55f;
                float[] angles = { a, b, c };
                for (int i = 0; i < 3; i++) arm[i].rotation = excavator.rotation * Quaternion.Euler(angles[i], 0, 0) * armRest[i];
            }
            if (drillRod && boring > 0f)
                drillRod.localRotation = drillRod.localRotation * Quaternion.Euler(0, 0, 540f * Time.deltaTime);
        }

        private void AddTrench(Vector3 at, Vector3 along)
        {
            var turn = new Vector3(0, Mathf.Abs(along.x) > .5f ? 90f : 0f, 0);
            var side = new Vector3(along.z, 0, -along.x);
            var ground = Grounded(at);
            trenches.Add(Deco(PrimitiveType.Cube, "Dug trench", ground + Vector3.up * .05f, new Vector3(.8f, .06f, 4.2f), trenchMaterial, turn));
            for (int i = -1; i <= 1; i++)
                trenches.Add(Deco(PrimitiveType.Sphere, "Spoil", ground + side * .95f + along * (i * 1.3f) + Vector3.up * .05f, new Vector3(1.1f, .6f, 1.3f), soilMaterial, turn));
        }

        private void ResetMachines()
        {
            operating = false; armTime = -1f; machineMission = null;
            if (player) player.gameObject.SetActive(true);
        }
    }
}
