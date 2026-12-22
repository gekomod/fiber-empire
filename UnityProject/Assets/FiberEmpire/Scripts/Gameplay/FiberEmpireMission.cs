using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Missions: a list of steps at places in the world, plus ladder climbing.
    public sealed partial class FiberEmpireBootstrap
    {
        private enum StepKind { Drive, Work, Climb, Descend, Splice, Measure }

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
            public float LadderZ = -1f;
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
        private float ladderZ = 6f;
        private float workLeft, workTotal;
        private Animation climbAnimation;
        private readonly Dictionary<string, Transform> climbBones = new Dictionary<string, Transform>();
        private readonly Dictionary<Transform, Quaternion> climbRest = new Dictionary<Transform, Quaternion>();

        private static Vector3 LadderFoot(float z) { return new Vector3(5.25f, 0f, z); }
        private static Vector3 LadderTop(float z) { return new Vector3(6.8f, 6.2f, z); }
        private static Vector3 LadderApproach(float z) { return new Vector3(4.85f, .08f, z); }
        private static Vector3 LadderStand(float z) { return Vector3.Lerp(LadderFoot(z), LadderTop(z), LadderStandHeight) + new Vector3(-.3f, 0, 0); }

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
                    new Mission { Title = "Wieszenie kabla światłowodowego", Reward = 450, Xp = 100, Clients = 4, LadderZ = 6f, Steps = new[]
                    {
                        NewStep(StepKind.Drive, "Dojedź autem na miejsce", "Jesteś na miejscu.", .4f, 8f, 4),
                        NewStep(StepKind.Work, "Zabezpiecz słup", "Słup zabezpieczony.", 4.85f, 6f, 4),
                        NewStep(StepKind.Climb, "Wejdź na drabinę", "Jesteś na górze.", 4.85f, 6f, 4),
                        NewStep(StepKind.Work, "Zawieś kabel", "Kabel zawieszony.", 4.85f, 6f, 0, true),
                        NewStep(StepKind.Work, "Zamontuj mufę", "Mufa zamontowana.", 4.85f, 6f, 1, true),
                        NewStep(StepKind.Descend, "Zejdź z drabiny", "Zszedłeś z drabiny.", 4.85f, 6f, 4)
                    } },
                    new Mission { Title = "Przyłącze domu abonenta", Reward = 900, Xp = 150, Clients = 1, Steps = new[]
                    {
                        NewStep(StepKind.Drive, "Jedź do abonenta", "Jesteś u abonenta.", 1.1f, 30f, 4),
                        NewStep(StepKind.Work, "Rozwiń kabel od słupa", "Kabel doprowadzony do domu.", 8f, 31f, 0),
                        NewStep(StepKind.Work, "Zamontuj puszkę na elewacji", "Puszka zamontowana.", 11f, 29.6f, 1),
                        NewStep(StepKind.Work, "Zainstaluj ONT", "ONT zainstalowany.", 10.8f, 31.8f, 3),
                        NewStep(StepKind.Measure, "Zmierz sygnał", "Sygnał w normie. Abonent online!", 10.8f, 31.8f, 4)
                    } },
                    new Mission { Title = "Spawanie w szafie FTTH", Reward = 1200, Xp = 200, Clients = 12, Steps = new[]
                    {
                        NewStep(StepKind.Drive, "Jedź do szafy FTTH", "Szafa przed Tobą.", 1.7f, 55f, 4),
                        NewStep(StepKind.Work, "Otwórz szafę", "Szafa otwarta.", 5f, 57f, 4),
                        NewStep(StepKind.Splice, "Zespawaj włókna", "Spawy wykonane.", 5f, 57f, 2),
                        NewStep(StepKind.Measure, "Zmierz tłumienie", "Tłumienie w normie.", 5f, 57f, 4),
                        NewStep(StepKind.Work, "Zamknij szafę", "Szafa zamknięta.", 5f, 57f, 4)
                    } },
                    new Mission { Title = "Awaria: zerwany kabel", Reward = 1500, Xp = 250, Clients = 6, LadderZ = 81f, Steps = new[]
                    {
                        NewStep(StepKind.Drive, "Jedź na miejsce awarii", "Widzisz zerwany kabel.", 2f, 79f, 4),
                        NewStep(StepKind.Work, "Ustaw pachołki", "Teren zabezpieczony.", 4.3f, 78.5f, 4),
                        NewStep(StepKind.Climb, "Wejdź na drabinę", "Jesteś na górze.", 4.85f, 81f, 4),
                        NewStep(StepKind.Splice, "Zespawaj zerwany kabel", "Kabel naprawiony.", 4.85f, 81f, 2, true),
                        NewStep(StepKind.Descend, "Zejdź z drabiny", "Zszedłeś z drabiny.", 4.85f, 81f, 4),
                        NewStep(StepKind.Measure, "Sprawdź łącze", "Usługa przywrócona.", 4.3f, 78.5f, 4)
                    } },
                    new Mission { Title = "Serwis masztu radiowego", Reward = 2500, Xp = 300, Clients = 25, Steps = new[]
                    {
                        NewStep(StepKind.Drive, "Jedź pod maszt", "Maszt przed Tobą.", 44f, 74f, 4),
                        NewStep(StepKind.Work, "Sprawdź uziemienie", "Uziemienie sprawne.", 49.5f, 76f, 4),
                        NewStep(StepKind.Work, "Wyreguluj antenę sektorową", "Antena ustawiona.", 49.5f, 80f, 4),
                        NewStep(StepKind.Measure, "Test łącza radiowego", "Łącze działa z pełną mocą.", 49.5f, 80f, 4)
                    } }
                };
                return missions;
            }
        }

        private int MissionIndex { get { return jobs % Missions.Length; } }
        private Mission Current { get { return Missions[MissionIndex]; } }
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
            if (step.Kind == StepKind.Drive)
                return !driving && FlatDistance(driveVan ? driveVan.position : player.transform.position, step.At) < 9f;
            if (step.Kind == StepKind.Descend) return onLadder;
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
            var step = CurrentStep;
            if (step.Aloft && !onLadder)
                return FlatDistance(player.transform.position, step.At) < 2.8f ? "Wejdź na drabinę" : (NearVan() ? "Wsiądź do auta" : "");
            if (step.Kind != StepKind.Drive && InRange(step)) return step.Title;
            if (onLadder) return "Zejdź z drabiny";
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
            var step = CurrentStep;
            if (step.Aloft && !onLadder)
            {
                if (FlatDistance(player.transform.position, step.At) < 2.8f) StartClimb(1, Current.LadderZ);
                else if (NearVan()) EnterVan();
                else Notify("Idź do znacznika przy drabinie.");
                return;
            }
            if (step.Kind != StepKind.Drive && InRange(step))
            {
                switch (step.Kind)
                {
                    case StepKind.Climb: StartClimb(1, Current.LadderZ); break;
                    case StepKind.Descend: StartClimb(-1, ladderZ); break;
                    case StepKind.Splice: ShowSpliceGame(); break;
                    case StepKind.Measure: ShowMeasureGame(); break;
                    default: workLeft = workTotal = 2.2f; break;
                }
                return;
            }
            if (onLadder) { StartClimb(-1, ladderZ); return; }
            if (NearVan()) { EnterVan(); return; }
            Notify(step.Kind == StepKind.Drive ? "Podejdź do furgonetki i naciśnij dłoń." : "Idź do żółtego znacznika.");
        }

        private void CompleteStep()
        {
            var step = CurrentStep;
            missionStage++;
            if (missionStage >= Current.Steps.Length) { FinishJob(); return; }
            SaveProgress();
            Notify(step.Done + "  Dalej: " + CurrentStep.Title, 5);
        }

        private void FinishJob()
        {
            var finished = Current;
            int reward = Reward(finished), before = Level;
            money += reward; xp += finished.Xp;
            subscribers = Mathf.Min(Capacity, subscribers + finished.Clients);
            jobs++; missionStage = 0;
            SaveProgress();
            string body = finished.Title + "\n\n+" + reward + " zł    +" + finished.Xp + " XP    +" + finished.Clients + " klientów"
                + (Level > before ? "\nAWANS! Poziom " + Level : "") + "\n\nNastępne zlecenie:\n" + Current.Title;
            ShowPanel("ZLECENIE WYKONANE", body);
        }

        private void UpdateMission()
        {
            if (workLeft > 0f)
            {
                workLeft -= Time.deltaTime;
                if (workLeft <= 0f) { workLeft = 0f; CompleteStep(); }
            }
            // The very first job starts at the pole with the van already parked beside it.
            else if (jobs == 0 && missionStage == 0) missionStage = 1;
            // Leaving to the menu or restarting puts the player back on the ground.
            else if (CurrentStep.Kind == StepKind.Descend && !onLadder) CompleteStep();
            // Driving steps finish on their own once the van is parked at the site.
            else if (CurrentStep.Kind == StepKind.Drive && InRange(CurrentStep) && !DialogOpen) CompleteStep();
            SyncMissionProps();
        }

        private void StartClimb(int direction, float z)
        {
            climbDirection = direction;
            running = false;
            if (!onLadder)
            {
                ladderZ = z;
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
                climb = Mathf.Clamp01(climb + climbDirection * Time.deltaTime / 3f);
                if (climbDirection > 0 && climb >= 1f)
                {
                    climbDirection = 0;
                    if (CurrentStep.Kind == StepKind.Climb) CompleteStep();
                }
                else if (climbDirection < 0 && climb <= 0f)
                {
                    EndClimb();
                    player.transform.position = LadderApproach(ladderZ);
                    player.enabled = true;
                    if (CurrentStep.Kind == StepKind.Descend) CompleteStep();
                    return;
                }
            }
            player.transform.position = Vector3.Lerp(LadderApproach(ladderZ), LadderStand(ladderZ), climb);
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
            player.transform.position = LadderApproach(ladderZ);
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

            AddProp(Cable("Drop cable", cableMaterial, .06f, new Vector3(7f, 7.4f, 31f), new Vector3(9.8f, 4.6f, 30.4f), new Vector3(12.42f, 3.4f, 29.6f), new Vector3(12.42f, 1.7f, 29.6f)), 1, 2);
            AddProp(Deco(PrimitiveType.Cube, "Wall box", new Vector3(12.4f, 1.55f, 29.6f), new Vector3(.14f, .42f, .34f), white2), 1, 3);
            AddProp(Deco(PrimitiveType.Cube, "ONT", new Vector3(12.4f, 1.3f, 31.8f), new Vector3(.12f, .26f, .4f), white2), 1, 4);
            AddProp(Deco(PrimitiveType.Cube, "ONT light", new Vector3(12.32f, 1.3f, 31.8f), new Vector3(.03f, .05f, .08f), green), 1, 5);

            foreach (var p in new[] { new Vector3(4.3f, .35f, 77.5f), new Vector3(4.3f, .35f, 79.2f), new Vector3(4.3f, .35f, 83f) })
                AddProp(Deco(PrimitiveType.Cylinder, "Placed cone", p, new Vector3(.26f, .36f, .26f), orange), 3, 2, false, true);
            // The broken span hangs down until it is spliced.
            AddProp(Cable("Broken cable", cableMaterial, .08f, new Vector3(6.8f, 6.8f, 81f), new Vector3(6.3f, 3.4f, 80.2f), new Vector3(5.6f, .1f, 78.6f)), 3, 4, true);
            AddProp(Deco(PrimitiveType.Cylinder, "Repair closure", new Vector3(6.68f, 5.2f, 81f), new Vector3(.3f, .34f, .3f), orange), 3, 4);
        }

        private void SyncMissionProps()
        {
            foreach (var prop in missionProps)
            {
                bool active = prop.MissionIndex == MissionIndex;
                bool reached = active && missionStage >= prop.FromStep;
                // A job in progress shows what has been done so far; finished work stays in the world.
                bool show = prop.OnlyWhilePending ? active && !reached : active ? reached : !prop.Temporary && jobs > prop.MissionIndex;
                if (prop.Object && prop.Object.activeSelf != show) prop.Object.SetActive(show);
            }
        }
    }
}
