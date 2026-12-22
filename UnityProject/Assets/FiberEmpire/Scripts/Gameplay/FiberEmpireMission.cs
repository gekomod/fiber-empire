using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // The player's job: secure the pole, climb the ladder, hang the cable, mount the closure.
    public sealed partial class FiberEmpireBootstrap
    {
        private static readonly Vector3 LadderFoot = new Vector3(5.25f, 0f, 6f);
        private static readonly Vector3 LadderTop = new Vector3(6.8f, 5.4f, 6f);
        private static readonly Vector3 LadderApproach = new Vector3(4.85f, .08f, 6f);

        private bool onLadder;
        private int climbDirection;
        private float climb;
        private Animation climbAnimation;
        private readonly Dictionary<string, Transform> climbBones = new Dictionary<string, Transform>();
        private readonly Dictionary<Transform, Quaternion> climbRest = new Dictionary<Transform, Quaternion>();
        private GameObject hungCable, mountedClosure;

        private static Vector3 LadderStand { get { return Vector3.Lerp(LadderFoot, LadderTop, .52f) + new Vector3(-.3f, 0, 0); } }

        private bool NearLadder()
        {
            var offset = player.transform.position - LadderApproach;
            offset.y = 0f;
            return offset.magnitude < 3.5f;
        }

        private void Contract()
        {
            if (jobs >= 12) { Notify("Wszystkie dzisiejsze zlecenia wykonane."); return; }
            if (climbDirection != 0) return;
            if (!onLadder && !NearLadder()) { Notify("Podejdź do drabiny przy słupie (żółty znacznik).", 3); return; }
            switch (missionStage)
            {
                case 0:
                    Advance("Słup sprawdzony i zabezpieczony. Naciśnij dłoń, aby wejść na drabinę.");
                    break;
                case 1:
                    if (onLadder) Advance("Jesteś na górze. Naciśnij dłoń, aby zawiesić kabel.");
                    else StartClimb(1);
                    break;
                case 2:
                    if (onLadder) Advance("Kabel zawieszony. Naciśnij dłoń, aby zamontować mufę.");
                    else StartClimb(1);
                    break;
                case 3:
                    if (onLadder) Advance("Mufa zamontowana. Naciśnij dłoń, aby zejść i zgłosić wykonanie.");
                    else StartClimb(1);
                    break;
                default:
                    if (onLadder) StartClimb(-1);
                    else FinishJob();
                    break;
            }
        }

        private void Advance(string message)
        {
            missionStage++;
            SaveProgress();
            Notify(message, 5);
        }

        private void FinishJob()
        {
            jobs++; subscribers++; money += 450; missionStage = 0;
            SaveProgress();
            Notify("Zlecenie zakończone! +450 PLN", 4);
        }

        private void StartClimb(int direction)
        {
            climbDirection = direction;
            running = false;
            if (!onLadder)
            {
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
                climb = Mathf.Clamp01(climb + climbDirection * Time.deltaTime / 2.6f);
                if (climbDirection > 0 && climb >= 1f)
                {
                    climbDirection = 0;
                    if (missionStage == 1) Advance("Jesteś na górze. Naciśnij dłoń, aby zawiesić kabel.");
                }
                else if (climbDirection < 0 && climb <= 0f)
                {
                    EndClimb();
                    player.transform.position = LadderApproach;
                    player.enabled = true;
                    if (missionStage >= 4) FinishJob();
                    return;
                }
            }
            player.transform.position = Vector3.Lerp(LadderApproach, LadderStand, climb);
            player.transform.rotation = Quaternion.Euler(0, 90, 0);
        }

        // Runs after animation, so the hand-made climbing pose is what gets rendered.
        private void LateUpdate()
        {
            if (!onLadder || !player) return;
            RestoreClimbPose();
            float step = climbDirection != 0 ? Mathf.Sin(climb * Mathf.PI * 9f) : 0f;
            // Positive angles swing a hanging limb towards the pole (+x).
            Swing("Bip01 L UpperArm", 70f + step * 22f);
            Swing("Bip01 R UpperArm", 70f - step * 22f);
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
            if (climbBones.TryGetValue(bone, out target)) target.Rotate(Vector3.forward, angle * climb, Space.World);
        }

        private void ResetClimb()
        {
            if (onLadder) EndClimb();
        }

        private void BuildMissionProps(Material cableMaterial, Material boxMaterial)
        {
            var line = new GameObject("Hung fiber cable").AddComponent<LineRenderer>();
            line.sharedMaterial = cableMaterial;
            line.startWidth = line.endWidth = .08f;
            var points = new[] { new Vector3(8.4f, 1f, -2.4f), new Vector3(7.2f, .25f, 3f), new Vector3(6.8f, .4f, 6f), new Vector3(6.78f, 5.2f, 6f), new Vector3(6.8f, 6.6f, 6.4f), new Vector3(6.9f, 6.9f, 19f), new Vector3(7f, 7.3f, 31f) };
            line.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++) line.SetPosition(i, points[i]);
            hungCable = line.gameObject;
            mountedClosure = Deco(PrimitiveType.Cylinder, "Fiber closure", new Vector3(6.68f, 4.55f, 6f), new Vector3(.3f, .34f, .3f), boxMaterial);
            SyncMissionProps();
        }

        private void SyncMissionProps()
        {
            if (hungCable) hungCable.SetActive(missionStage >= 3);
            if (mountedClosure) mountedClosure.SetActive(missionStage >= 4);
        }
    }
}
