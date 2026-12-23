using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Missions: a list of steps at places in the world, plus ladder climbing.
    public sealed partial class FiberEmpireBootstrap
    {
        private enum StepKind { Drive, Work, Climb, Descend, Splice, Measure, Computer, Talk, Dig, Drill, Patch }

        private sealed class MissionStep
        {
            public StepKind Kind;
            public string Title, Done;
            public Vector3 At;
            public int Tool;
            public bool Aloft;
        }

        private sealed class Mission
        {
            public string Title;
            public int Reward, Xp, Clients;
            public Vector3 Pole;
            public Vector3 Along = new Vector3(0, 0, 1), Across = new Vector3(1, 0, 0);
            public int Look;
            public float LookYaw;
            public MissionStep[] Steps;
        }

        private sealed class MissionProp
        {
            public GameObject Object;
            public int MissionIndex, FromStep;
            public bool OnlyWhilePending, Temporary;
        }

        private const float LadderStandHeight = .8f;
        private Mission[] missions;
        private readonly List<MissionProp> missionProps = new List<MissionProp>();

        private bool onLadder;
        private int climbDirection;
        private float climb;
        private Vector3 ladderPole;
        private float workLeft, workTotal;
        private Animation climbAnimation;
        private readonly Dictionary<string, Transform> climbBones = new Dictionary<string, Transform>();
        private readonly Dictionary<Transform, Quaternion> climbRest = new Dictionary<Transform, Quaternion>();

        // Ladders lean against a pole from its -x side.
        private static Vector3 LadderFoot(Vector3 pole) { return pole + new Vector3(-1.75f, 0f, 0f); }
        private static Vector3 LadderTop(Vector3 pole) { return pole + new Vector3(-.2f, 6.2f, 0f); }
        private static Vector3 LadderApproach(Vector3 pole) { return pole + new Vector3(-2.15f, .08f, 0f); }
        private static Vector3 LadderStand(Vector3 pole) { return Vector3.Lerp(LadderFoot(pole), LadderTop(pole), LadderStandHeight) + new Vector3(-.3f, 0, 0); }

        private static MissionStep NewStep(StepKind kind, string title, string done, float x, float z, int tool, bool aloft = false)
        {
            return new MissionStep { Kind = kind, Title = title, Done = done, At = new Vector3(x, 0f, z), Tool = tool, Aloft = aloft };
        }

        private Mission[] Missions
        {
            get
            {
                if (missions != null) return missions;
                missions = new[]
                {
                    new Mission { Title = "Brzozowo: wieszenie kabla", Reward = 450, Xp = 100, Clients = 4, Pole = new Vector3(7, 0, 6), Steps = new[]
                    {
                        NewStep(StepKind.Drive, "Dojedź autem na miejsce", "Jesteś na miejscu.", .4f, 8f, 4),
                        NewStep(StepKind.Work, "Zabezpiecz słup", "Słup zabezpieczony.", 4.85f, 6f, 4),
                        NewStep(StepKind.Climb, "Wejdź na drabinę", "Jesteś na górze.", 4.85f, 6f, 4),
                        NewStep(StepKind.Work, "Zawieś kabel", "Kabel zawieszony.", 4.85f, 6f, 0, true),
                        NewStep(StepKind.Work, "Zamontuj mufę", "Mufa zamontowana.", 4.85f, 6f, 1, true),
                        NewStep(StepKind.Descend, "Zejdź z drabiny", "Zszedłeś z drabiny.", 4.85f, 6f, 4)
                    } },
                    ServerJob(),
                    HouseJob(Lipiny, Lipiny.Houses[3], 900),
                    CabinetJob(Dabrowa, 1200),
                    PoleJob(Olszyna, Olszyna.Pole, 1500),
                    TowerJob(Brzozowo, 2500),
                    DrillJob(Dabrowa, 5200)
                };
                return missions;
            }
        }

        private int StepIndex { get { return Mathf.Clamp(missionStage, 0, Current.Steps.Length - 1); } }
        private MissionStep CurrentStep { get { return Current.Steps[StepIndex]; } }
        private int Reward(Mission mission) { return mission.Reward + jobs / Missions.Length * mission.Reward / 4; }
        private bool Working { get { return workLeft > 0f; } }

        private string MissionLabel() { return Current.Title + " – " + CurrentStep.Title; }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private bool InRange(MissionStep step)
        {
            if (step.Kind == StepKind.Drill) return !driving && !onLadder && FlatDistance(player.transform.position, step.At) < 3.4f;
            if (step.Kind == StepKind.Drive)
                return !driving && FlatDistance(driveVan ? driveVan.position : player.transform.position, step.At) < 9f;
            if (step.Kind == StepKind.Descend) return onLadder;
            if (step.Kind == StepKind.Dig) return operating && FlatDistance(BucketPoint, step.At) < 3.2f;
            if (operating) return false;
            if (step.Aloft) return onLadder;
            if (onLadder || driving) return false;
            return FlatDistance(player.transform.position, step.At) < (step.Kind == StepKind.Climb ? 2.8f : 2.4f);
        }

        // What the hand button would do right now; empty when there is nothing in reach.
        private string ActionPrompt()
        {
            if (climbDirection != 0 || Working) return "";
            if (driving)
            {
                if (Mathf.Abs(vanSpeed) >= 1.5f) return "";
                bool arrived = CurrentStep.Kind == StepKind.Drive && FlatDistance(driveVan.position, CurrentStep.At) < 9f;
                return arrived ? "Jesteś na miejscu – wysiądź" : "Wysiądź z auta";
            }
            var door = DoorPrompt();
            if (door != null) return door;
            var step = CurrentStep;
            if (operating) return OnDigStep && !InRange(step) ? "" : (OnDigStep ? step.Title : "Kop tutaj");
            if (step.Kind == StepKind.Dig) return NearMachine() ? "Wsiądź do koparki" : (NearVan() ? "Wsiądź do auta" : "");
            if (step.Aloft && !onLadder)
                return FlatDistance(player.transform.position, step.At) < 2.8f ? "Wejdź na drabinę" : (NearVan() ? "Wsiądź do auta" : "");
            if (step.Kind != StepKind.Drive && InRange(step)) return step.Title;
            if (onLadder) return "Zejdź z drabiny";
            if (NearMachine()) return "Wsiądź do koparki";
            return NearVan() ? "Wsiądź do auta" : "";
        }

        private void Contract()
        {
            if (climbDirection != 0 || Working) return;
            if (driving)
            {
                if (Mathf.Abs(vanSpeed) < 1.5f) ExitVan();
                else Notify("Zatrzymaj auto, aby wysiąść.");
                return;
            }
            if (DoorPrompt() != null) { UseDoor(); return; }
            var step = CurrentStep;
            if (operating) { Dig(); return; }
            if (step.Kind == StepKind.Dig)
            {
                if (NearMachine()) EnterExcavator();
                else if (NearVan()) EnterVan();
                else Notify("Podejdź do koparki i naciśnij dłoń.");
                return;
            }
            if (step.Aloft && !onLadder)
            {
                if (FlatDistance(player.transform.position, step.At) < 2.8f) StartClimb(1, Current.Pole);
                else if (NearVan()) EnterVan();
                else Notify("Idź do znacznika przy drabinie.");
                return;
            }
            if (step.Kind != StepKind.Drive && InRange(step))
            {
                switch (step.Kind)
                {
                    case StepKind.Climb: StartClimb(1, Current.Pole); break;
                    case StepKind.Descend: StartClimb(-1, ladderPole); break;
                    case StepKind.Splice: ShowSpliceGame(); break;
                    case StepKind.Measure: ShowMeasureGame(); break;
                    case StepKind.Computer: ShowComputer(); break;
                    case StepKind.Talk: ShowTalk(); break;
                    case StepKind.Drill: ShowDrillGame(); break;
                    case StepKind.Patch: ShowPatch(); break;
                    default:
                        if (step.Tool == 3) ShowOnt(true);
                        else workLeft = workTotal = 2.2f;
                        break;
                }
                return;
            }
            if (onLadder) { StartClimb(-1, ladderPole); return; }
            if (NearMachine()) { EnterExcavator(); return; }
            if (NearVan()) { EnterVan(); return; }
            Notify(step.Kind == StepKind.Drive ? "Podejdź do furgonetki i naciśnij dłoń." : "Idź do żółtego znacznika.");
        }

        private void CompleteStep()
        {
            var step = CurrentStep;
            if (step.Kind == StepKind.Dig) { AddTrench(step.At, Current.Along); armTime = -1f; }
            PlaySound(step.Kind == StepKind.Splice ? sparkClip : clickClip);
            missionStage++;
            if (missionStage >= Current.Steps.Length) { FinishJob(); return; }
            SaveProgress();
            Notify(step.Done + "  Dalej: " + CurrentStep.Title, 5);
        }

        private void FinishJob()
        {
            var finished = Current;
            // Quick work and a happy customer are paid extra.
            bool quick = jobTime < ParTime(finished);
            float share = bonusShare + (quick ? .15f : 0f);
            int reward = Mathf.RoundToInt(Reward(finished) * (1f + share)), before = Level;
            int clients = finished.Clients + bonusClients;
            money += reward; xp += finished.Xp;
            PlaySound(successClip);
            subscribers = Mathf.Min(Capacity, subscribers + clients);
            bool server = orderStory == 1;
            if (server) serverBuilt = true;
            if (orderStory < 0 && orderId >= BlockOrder) blocksWired |= 1 << (orderId - BlockOrder);
            if (orderStory >= 0) story = Mathf.Max(story, orderStory + 1);
            jobs++; missionStage = 0; orderActive = false;
            bonusShare = 0f; bonusClients = 0;
            SaveProgress();
            string body = finished.Title + "\n\n+" + reward + " zł    +" + finished.Xp + " XP    +" + clients + " klientów"
                + (quick ? "\nPremia za szybką robotę: +15%" : "")
                + (server ? "\nSerwerownia działa! Możesz rozbudowywać sieć." : "")
                + (Level > before ? "\nAWANS! Poziom " + Level : "") + "\n\nPo następne zlecenie jedź do siedziby FiberNet.";
            ShowPanel("ZLECENIE WYKONANE", body);
        }

        private float jobTime;
        private float ParTime(Mission mission) { return 40f + mission.Steps.Length * 28f; }

        private void UpdateMission()
        {
            if (orderActive && !DialogOpen) jobTime += Time.deltaTime;
            if (workLeft > 0f)
            {
                workLeft -= Time.deltaTime;
                if (workLeft <= 0f) { workLeft = 0f; if (digging) FinishDig(); else CompleteStep(); }
            }
            // The very first job starts at the pole with the van already parked beside it.
            else if (orderActive && orderStory == 0 && missionStage == 0) missionStage = 1;
            // Leaving to the menu or restarting puts the player back on the ground.
            else if (CurrentStep.Kind == StepKind.Descend && !onLadder) CompleteStep();
            // Driving steps finish on their own once the van is parked at the site.
            else if (CurrentStep.Kind == StepKind.Drive && InRange(CurrentStep) && !DialogOpen) CompleteStep();
            SyncMissionProps();
        }

        private void StartClimb(int direction, Vector3 pole)
        {
            climbDirection = direction;
            running = false;
            if (!onLadder)
            {
                ladderPole = pole;
                onLadder = true;
                climb = 0f;
                player.enabled = false;
                BeginClimbPose();
            }
        }

        private void BeginClimbPose()
        {
            climbBones.Clear(); climbRest.Clear();
            climbAnimation = player.GetComponentInChildren<Animation>(true);
            if (climbAnimation != null && climbAnimation["Idle"] != null)
            {
                climbAnimation.Play("Idle");
                climbAnimation.Sample();
                climbAnimation.enabled = false;
            }
            foreach (var bone in player.GetComponentsInChildren<Transform>(true))
                if (bone.name.StartsWith("Bip01")) { climbBones[bone.name] = bone; climbRest[bone] = bone.localRotation; }
        }

        private void RestoreClimbPose()
        {
            foreach (var pair in climbRest) if (pair.Key) pair.Key.localRotation = pair.Value;
        }

        private void EndClimb()
        {
            RestoreClimbPose();
            onLadder = false; climbDirection = 0; climb = 0f;
            if (climbAnimation != null)
            {
                climbAnimation.enabled = true;
                climbAnimation.Play("Idle");
            }
        }

        private void UpdateClimb()
        {
            if (climbDirection != 0)
            {
                climb = Mathf.Clamp01(climb + climbDirection * Time.deltaTime / (Owns(Item.Harness) ? 1.9f : 3.2f));
                if (climbDirection > 0 && climb >= 1f)
                {
                    climbDirection = 0;
                    if (CurrentStep.Kind == StepKind.Climb) CompleteStep();
                }
                else if (climbDirection < 0 && climb <= 0f)
                {
                    EndClimb();
                    player.transform.position = LadderApproach(ladderPole);
                    player.enabled = true;
                    if (CurrentStep.Kind == StepKind.Descend) CompleteStep();
                    return;
                }
            }
            player.transform.position = Vector3.Lerp(LadderApproach(ladderPole), LadderStand(ladderPole), climb);
            player.transform.rotation = Quaternion.Euler(0, 90, 0);
        }

        // Runs after animation, so the hand-made climbing pose is what gets rendered.
        private void LateUpdate()
        {
            if (!onLadder || !player) return;
            RestoreClimbPose();
            bool moving = climbDirection != 0;
            float step = moving ? Mathf.Sin(climb * Mathf.PI * 11f) : 0f;
            float work = Working ? Mathf.Sin(Time.time * 9f) * 12f : 0f;
            // Positive angles swing a hanging limb towards the pole (+x).
            Swing("Bip01 L UpperArm", 70f + step * 22f + work);
            Swing("Bip01 R UpperArm", 70f - step * 22f - work);
            Swing("Bip01 L Forearm", 35f);
            Swing("Bip01 R Forearm", 35f);
            Swing("Bip01 L Thigh", 30f - step * 24f);
            Swing("Bip01 R Thigh", 30f + step * 24f);
            Swing("Bip01 L Calf", -42f + step * 24f);
            Swing("Bip01 R Calf", -42f - step * 24f);
        }

        private void Swing(string bone, float angle)
        {
            Transform target;
            if (climbBones.TryGetValue(bone, out target)) target.Rotate(Vector3.forward, angle * Mathf.Clamp01(climb * 3f), Space.World);
        }

        private void ResetClimb()
        {
            workLeft = 0f;
            if (!onLadder) return;
            EndClimb();
            player.transform.position = LadderApproach(ladderPole);
            player.enabled = true;
        }

        private void AddProp(GameObject prop, int mission, int fromStep, bool onlyWhilePending = false, bool temporary = false)
        {
            missionProps.Add(new MissionProp { Object = prop, MissionIndex = mission, FromStep = fromStep, OnlyWhilePending = onlyWhilePending, Temporary = temporary });
        }

        private GameObject Cable(string name, Material material, float width, params Vector3[] points)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.startWidth = line.endWidth = width;
            line.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++) line.SetPosition(i, points[i]);
            return line.gameObject;
        }

        // Things that appear in the world as the player does the work.
        private void BuildMissionProps(Material cableMaterial, Material boxMaterial)
        {
            var green = Mat(new Color(.15f, .9f, .3f));
            var white2 = Mat(new Color(.92f, .93f, .95f));
            var orange = Mat(new Color(.98f, .45f, .05f));

            AddProp(Cable("Hung fiber cable", cableMaterial, .08f, new Vector3(8.4f, 1f, -2.4f), new Vector3(7.2f, .25f, 3f), new Vector3(6.8f, .4f, 6f),
                new Vector3(6.78f, 5.4f, 6f), new Vector3(6.8f, 6.8f, 6.4f), new Vector3(6.9f, 7.1f, 19f), new Vector3(7f, 7.4f, 31f)), 0, 4);
            AddProp(Deco(PrimitiveType.Cylinder, "Fiber closure", new Vector3(6.68f, 4.75f, 6f), new Vector3(.3f, .34f, .3f), boxMaterial), 0, 5);

            // Lipiny: the drop cable and the equipment on the customer's wall.
            var home = Lipiny.Houses[3];
            var front = Quaternion.Euler(0, home.Yaw, 0) * Vector3.forward;
            var right = new Vector3(front.z, 0, -front.x);
            var facade = home.At + front * 3.55f;
            var boxAt = facade + right * 1.4f;
            var ontAt = facade - right * .8f;
            var size = new Vector3(.14f, .42f, .34f);
            AddProp(Cable("Drop cable", cableMaterial, .06f, Lipiny.Pole + Vector3.up * 7.9f, boxAt + front * 2f + Vector3.up * 4f,
                boxAt + Vector3.up * 3.4f, boxAt + Vector3.up * 1.7f), 2, 3);
            AddProp(Deco(PrimitiveType.Cube, "Wall box", boxAt + Vector3.up * 1.55f, size, white2), 2, 4);
            AddProp(Deco(PrimitiveType.Cube, "ONT", ontAt + Vector3.up * 1.3f, new Vector3(.12f, .26f, .4f), white2), 2, 5);
            AddProp(Deco(PrimitiveType.Cube, "ONT light", ontAt + front * .08f + Vector3.up * 1.3f, new Vector3(.06f, .05f, .08f), green), 2, 6);

            var pole = Olszyna.Pole;
            foreach (var offset in new[] { new Vector3(-3.4f, .35f, -1.2f), new Vector3(-3.4f, .35f, .2f), new Vector3(-3.4f, .35f, 1.6f) })
                AddProp(Deco(PrimitiveType.Cylinder, "Placed cone", pole + offset, new Vector3(.26f, .36f, .26f), orange), 4, 2, false, true);
            // The broken span hangs down until it is spliced.
            AddProp(Cable("Broken cable", cableMaterial, .08f, pole + new Vector3(-.2f, 6.8f, 0), pole + new Vector3(-.7f, 3.4f, -.8f), pole + new Vector3(-1.4f, .1f, -2.4f)), 4, 4, true);
            AddProp(Deco(PrimitiveType.Cylinder, "Repair closure", pole + new Vector3(-.32f, 5.2f, 0), new Vector3(.3f, .34f, .3f), orange), 4, 4);
        }

        private void SyncMissionProps()
        {
            foreach (var prop in missionProps)
            {
                bool active = prop.MissionIndex == MissionIndex;
                bool reached = active && missionStage >= prop.FromStep;
                // A job in progress shows what has been done so far; finished work stays in the world.
                bool show = prop.OnlyWhilePending ? active && !reached : active ? reached : !prop.Temporary && story > prop.MissionIndex;
                if (prop.Object && prop.Object.activeSelf != show) prop.Object.SetActive(show);
            }
        }
    }
}
