using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Villagers, customers and staff: scanned-style characters that stand, walk and talk.
    public sealed partial class FiberEmpireBootstrap
    {
        private GameObject[] personModels;

        private sealed class Person
        {
            public Transform Body;
            public Animation Animation;
            public Vector3 A, B;
            public float Wait, FaceYaw;
            public bool TowardsB = true, Talking;
        }

        private readonly List<Person> people = new List<Person>();

        private Person SpawnPerson(int look, Vector3 a, Vector3 b, float faceYaw = 0f)
        {
            if (personModels == null) return null;
            return SpawnPerson(personModels[look % personModels.Length], a, b, faceYaw, look);
        }

        private Person SpawnPerson(GameObject prefab, Vector3 a, Vector3 b, float faceYaw, int look)
        {
            if (prefab == null) return null;
            var holder = new GameObject("Person");
            var model = Instantiate(prefab, holder.transform);
            model.SetActive(true);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            holder.transform.position = a;
            holder.transform.rotation = Quaternion.Euler(0, faceYaw, 0);
            var person = new Person { Body = holder.transform, Animation = model.GetComponentInChildren<Animation>(true), A = a, B = b, FaceYaw = faceYaw, Wait = look % 4 };
            people.Add(person);
            return person;
        }

        private void RemovePerson(Person person)
        {
            if (person == null) return;
            people.Remove(person);
            Destroy(person.Body.gameObject);
        }

        private void Pose(Person person, string clip)
        {
            if (person.Animation == null || person.Animation[clip] == null) return;
            person.Animation[clip].wrapMode = WrapMode.Loop;
            if (!person.Animation.IsPlaying(clip)) person.Animation.CrossFade(clip, .25f);
        }

        // Residents stroll up and down outside their houses.
        private void BuildVillagers()
        {
            int look = 0;
            foreach (var village in Villages)
            {
                int count = 0;
                foreach (var house in village.Houses)
                {
                    if (++count > 4) break;
                    var front = Quaternion.Euler(0, house.Yaw, 0) * Vector3.forward;
                    var right = new Vector3(front.z, 0, -front.x);
                    var a = house.At + front * 5.4f + right * 4f;
                    var b = house.At + front * 5.4f - right * 4f;
                    SpawnPerson(look++, a, b);
                }
            }
        }

        private void UpdatePeople()
        {
            var eye = cam.position;
            for (int i = 0; i < people.Count; i++)
            {
                var person = people[i];
                bool near = FlatDistance(eye, person.Body.position) < 75f;
                if (person.Body.gameObject.activeSelf != near) person.Body.gameObject.SetActive(near);
                if (!near) continue;

                var toPlayer = player.transform.position - person.Body.position; toPlayer.y = 0f;
                if (person.Talking || (!driving && !operating && toPlayer.magnitude < 2.2f))
                {
                    // Turn to whoever walks up.
                    if (toPlayer.sqrMagnitude > .01f)
                        person.Body.rotation = Quaternion.Slerp(person.Body.rotation, Quaternion.LookRotation(toPlayer), Time.deltaTime * 6f);
                    Pose(person, person.Talking ? "Talk" : "Idle");
                    continue;
                }

                var target = person.TowardsB ? person.B : person.A;
                var path = target - person.Body.position; path.y = 0f;
                if (person.Wait > 0f || path.magnitude < .15f)
                {
                    if (person.Wait <= 0f) { person.Wait = 3f + i % 5; person.TowardsB = !person.TowardsB; }
                    person.Wait -= Time.deltaTime;
                    Pose(person, "Idle");
                    if (FlatDistance(person.A, person.B) < .3f)
                        person.Body.rotation = Quaternion.Slerp(person.Body.rotation, Quaternion.Euler(0, person.FaceYaw, 0), Time.deltaTime * 4f);
                    continue;
                }
                Pose(person, "Walk");
                var step = path.normalized * Mathf.Min(1.3f * Time.deltaTime, path.magnitude);
                var next = person.Body.position + step;
                next.y = Mathf.Max(GroundHeight(next.x, next.z) + .02f, target.y);
                person.Body.position = next;
                person.Body.rotation = Quaternion.Slerp(person.Body.rotation, Quaternion.LookRotation(path), Time.deltaTime * 6f);
            }
        }
    }
}
