using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Driving the FiberNet van between jobs.
    public sealed partial class FiberEmpireBootstrap
    {
        private static readonly Vector3 VanStart = new Vector3(1.9f, 0f, 11f);
        private const float VanStartYaw = -24f;

        private Transform driveVan;
        private bool driving;
        private float vanSpeed, vanYaw, chaseYaw;

        private float TopSpeed { get { return 18f + vanLevel * 4f + (carChoice == 1 ? 7f : 0f); } }

        private sealed class Wheel
        {
            public Transform Part;
            public Quaternion Rest;
            public bool Front;
        }

        private readonly System.Collections.Generic.List<Wheel> wheels = new System.Collections.Generic.List<Wheel>();
        private Transform wheelsOf;
        private float wheelSpin, steering;

        private void RollWheels(float steerInput)
        {
            if (wheelsOf != driveVan)
            {
                wheelsOf = driveVan; wheels.Clear();
                foreach (var part in driveVan.GetComponentsInChildren<Transform>(true))
                    if (part.name.StartsWith("wheel_"))
                        wheels.Add(new Wheel { Part = part, Rest = Quaternion.Inverse(driveVan.rotation) * part.rotation, Front = part.name.StartsWith("wheel_F") });
            }
            steering = Mathf.MoveTowards(steering, steerInput, 3.5f * Time.deltaTime);
            wheelSpin = Mathf.Repeat(wheelSpin + vanSpeed / .45f * Mathf.Rad2Deg * Time.deltaTime, 360f);
            foreach (var wheel in wheels)
                wheel.Part.rotation = driveVan.rotation * Quaternion.Euler(0, wheel.Front ? steering * 28f : 0f, 0) * Quaternion.Euler(wheelSpin, 0, 0) * wheel.Rest;
        }

        private bool NearVan()
        {
            if (driving || operating || onLadder || !driveVan) return false;
            var local = Quaternion.Inverse(driveVan.rotation) * (player.transform.position - driveVan.position);
            return Mathf.Abs(local.x) < 3f && Mathf.Abs(local.z) < 4f;
        }

        private void ToggleVan()
        {
            if (Working || onLadder) return;
            if (operating) { ExitExcavator(); return; }
            if (driving)
            {
                if (Mathf.Abs(vanSpeed) < 1.5f) ExitVan();
                else Notify("Zatrzymaj auto, aby wysiąść.");
            }
            else if (NearVan()) EnterVan();
        }

        private void EnterVan()
        {
            driving = true; running = false; vanSpeed = 0f;
            vanYaw = chaseYaw = driveVan.eulerAngles.y;
            player.gameObject.SetActive(false);
            Notify("Joystick: góra/dół – gaz i wsteczny, lewo/prawo – skręt.", 5);
        }

        private void ExitVan()
        {
            driving = false; vanSpeed = 0f;
            var side = driveVan.rotation * Vector3.right * 2f;
            var spot = driveVan.position - side;
            if (Blocked(spot + Vector3.up, new Vector3(.3f, .6f, .3f), Quaternion.identity)) spot = driveVan.position + side;
            spot.y = GroundHeight(spot.x, spot.z) + .12f;
            player.transform.position = spot;
            player.gameObject.SetActive(true);
            yaw = driveVan.eulerAngles.y; pitch = 8f;
            if (workerAnimation != null) workerAnimation.Play("Idle");
        }

        private bool Blocked(Vector3 centre, Vector3 half, Quaternion rotation, Transform self = null)
        {
            if (self == null) self = driveVan;
            foreach (var hit in Physics.OverlapBox(centre, half, rotation))
            {
                if (self && hit.transform.IsChildOf(self)) continue;
                if (hit.name == "Collision" || hit.name == "FTTH cabinet") return true;
            }
            return false;
        }

        private bool VanBlocked(Vector3 position, float heading)
        {
            var rotation = Quaternion.Euler(0, heading, 0);
            return Blocked(position + Vector3.up * 1.3f, new Vector3(1.05f, .9f, 2.7f), rotation);
        }

        private void UpdateDriving(float steer, float throttle)
        {
            float target = throttle >= 0f ? throttle * TopSpeed : throttle * 6f;
            float rate = Mathf.Abs(target) < Mathf.Abs(vanSpeed) || target * vanSpeed < 0f ? 16f : 7f;
            vanSpeed = Mathf.MoveTowards(vanSpeed, target, rate * Time.deltaTime);

            // Front-wheel steering: a tight circle when creeping, a gentle one at speed.
            RollWheels(steer);
            float lockAngle = steering * Mathf.Lerp(32f, 9f, Mathf.Clamp01(Mathf.Abs(vanSpeed) / TopSpeed));
            float turn = Mathf.Clamp(vanSpeed / 3.4f * Mathf.Tan(lockAngle * Mathf.Deg2Rad) * Mathf.Rad2Deg, -75f, 75f);
            float heading = vanYaw + turn * Time.deltaTime;
            var position = driveVan.position + Quaternion.Euler(0, heading, 0) * Vector3.forward * (vanSpeed * Time.deltaTime);
            position.x = Mathf.Clamp(position.x, -290f, 290f);
            position.z = Mathf.Clamp(position.z, -90f, 410f);
            position.y = GroundHeight(position.x, position.z);

            // Never trap a van that is already touching something.
            if (VanBlocked(position, heading) && !VanBlocked(driveVan.position, vanYaw))
            {
                vanSpeed = -vanSpeed * .2f;
            }
            else
            {
                vanYaw = heading;
                driveVan.position = position;
                driveVan.rotation = Quaternion.Euler(0, vanYaw, 0);
            }
            player.transform.position = driveVan.position;
            player.transform.rotation = driveVan.rotation;
        }

        private void FollowVan()
        {
            chaseYaw = Mathf.LerpAngle(chaseYaw, vanYaw, Time.deltaTime * 3.5f);
            var rotation = Quaternion.Euler(13f, chaseYaw, 0);
            cam.position = driveVan.position + Vector3.up * 2f + rotation * new Vector3(0f, .6f, farCamera ? -15f : -9.5f);
            cam.rotation = rotation;
        }

        private void ResetVan()
        {
            driving = false; vanSpeed = 0f;
            ResetMachines();
            if (player) player.gameObject.SetActive(true);
            if (!driveVan) return;
            driveVan.position = VanStart;
            driveVan.rotation = Quaternion.Euler(0, VanStartYaw, 0);
            vanYaw = VanStartYaw;
            if (companyVan) UseVehicle(carChoice);
        }
    }
}
