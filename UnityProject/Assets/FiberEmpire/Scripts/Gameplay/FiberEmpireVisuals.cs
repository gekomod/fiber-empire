using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Fixes for imported models plus the richer scenery around the work site.
    public sealed partial class FiberEmpireBootstrap
    {
        private readonly Dictionary<Material, Material> convertedMaterials = new Dictionary<Material, Material>();

        // Runtime-loaded glTF materials depend on shader keywords that the Android build strips:
        // PBR models turned into black metal and leaf cards into solid squares.
        // Swap them for shaders that ship with the game.
        private void UseBuildSafeMaterials(GameObject model)
        {
            var cutout = Resources.Load<Shader>("FiberEmpire/Shaders/Cutout");
            if (runtimeTemplate == null) runtimeTemplate = Resources.Load<Material>("FiberEmpireRuntime");
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var list = renderer.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                {
                    var source = list[i];
                    if (source == null) continue;
                    Material replacement;
                    if (!convertedMaterials.TryGetValue(source, out replacement))
                    {
                        string name = source.name.ToLowerInvariant();
                        bool foliage = cutout != null && (name.Contains("leaves") || name.Contains("needle"));
                        replacement = foliage ? new Material(cutout) : new Material(runtimeTemplate);
                        if (source.HasProperty("baseColorTexture"))
                        {
                            replacement.SetTexture("_MainTex", source.GetTexture("baseColorTexture"));
                            replacement.SetTextureScale("_MainTex", source.GetTextureScale("baseColorTexture"));
                            replacement.SetTextureOffset("_MainTex", source.GetTextureOffset("baseColorTexture"));
                        }
                        if (source.HasProperty("baseColorFactor"))
                            replacement.SetColor("_Color", source.GetColor("baseColorFactor"));
                        if (foliage) replacement.SetFloat("_Cutoff", .4f);
                        else
                        {
                            replacement.SetFloat("_Metallic", 0f);
                            replacement.SetFloat("_Smoothness", .12f);
                        }
                        mats.Add(replacement);
                        convertedMaterials[source] = replacement;
                    }
                    list[i] = replacement;
                }
                renderer.sharedMaterials = list;
            }
        }

        private Material CutoutMat(string texture, Color tint)
        {
            var shader = Resources.Load<Shader>("FiberEmpire/Shaders/Cutout");
            if (shader == null) return Mat(tint);
            var material = new Material(shader); mats.Add(material);
            material.SetTexture("_MainTex", Resources.Load<Texture2D>("FiberEmpire/Textures/" + texture));
            material.SetColor("_Color", tint);
            return material;
        }

        // Crossed quad with upward normals, so both planes are lit like the ground.
        private static void AddCross(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 p, float width, float height, float turn)
        {
            for (int q = 0; q < 2; q++)
            {
                var d = new Vector3(Mathf.Cos(turn + q * 1.57f), 0, Mathf.Sin(turn + q * 1.57f)) * width * .5f;
                int n = v.Count;
                v.Add(p - d); v.Add(p + d); v.Add(p - d + Vector3.up * height); v.Add(p + d + Vector3.up * height);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1));
                t.Add(n); t.Add(n + 2); t.Add(n + 1); t.Add(n + 1); t.Add(n + 2); t.Add(n + 3);
            }
        }

        private void FoliageMesh(string name, List<Vector3> v, List<Vector2> uv, List<int> t, Material material)
        {
            var g = MeshObject(name, v, uv, t, material);
            var normals = new Vector3[v.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            g.GetComponent<MeshFilter>().sharedMesh.normals = normals;
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildForest()
        {
            var random = new System.Random(5);
            var textures = new[] { "conifer", "broadleaf", "conifer" };
            var tints = new[] { new Color(.82f, .9f, .86f), Color.white, new Color(.95f, 1f, .82f) };
            for (int c = 0; c < textures.Length; c++)
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                for (int i = 0; i < 520; i++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float radius = 72f + (float)random.NextDouble() * 75f;
                    float x = Mathf.Cos(angle) * radius, z = 35f + Mathf.Sin(angle) * radius;
                    if (Mathf.Abs(x - RoadBend(z)) < 9f) continue;
                    // The ground rises towards the edge to form wooded hills on the horizon.
                    float hill = Mathf.Max(0f, radius - 100f) * .28f;
                    float height = 5f + (float)random.NextDouble() * 5f;
                    AddCross(v, uv, t, new Vector3(x, GroundHeight(x, z) - .4f + hill, z), height * .6f, height, (float)random.NextDouble() * 3f);
                }
                FoliageMesh("Distant forest", v, uv, t, CutoutMat(textures[c], tints[c]));
            }

            // Hill slope under the outer trees.
            var hv = new List<Vector3>(); var ht = new List<int>();
            const int segments = 72;
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var centre = new Vector3(0, 0, 35f);
                hv.Add(centre + dir * 100f + Vector3.down * 1.5f);
                hv.Add(centre + dir * 148f + Vector3.up * 13f);
                if (i == segments) break;
                int n = i * 2;
                ht.Add(n); ht.Add(n + 2); ht.Add(n + 1); ht.Add(n + 1); ht.Add(n + 2); ht.Add(n + 3);
            }
            var hills = MeshObject("Wooded hills", hv, null, ht, Mat(new Color(.17f, .30f, .16f)));
            hills.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildFarVillage()
        {
            var spots = new[] { new Vector3(-24, 0, 90), new Vector3(27, 0, 62), new Vector3(-12, 0, 122), new Vector3(16, 0, 136), new Vector3(-30, 0, 38) };
            foreach (var p in spots) House(p, new Vector3(10f, 5f, 9f), white);
        }

        // Excavated earth: one continuous rough ridge beside the trench.
        private void BuildSpoilHeap(Material soil)
        {
            var random = new System.Random(3);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            const int steps = 48, points = 7;
            for (int i = 0; i <= steps; i++)
            {
                float z = -3.6f + i * .15f;
                float taper = Mathf.Clamp01(Mathf.Min(i, steps - i) / 5f);
                for (int k = 0; k < points; k++)
                {
                    float u = k / (float)(points - 1);
                    float rough = (float)random.NextDouble() * .09f;
                    float y = Mathf.Sin(u * Mathf.PI) * (.22f + rough) * taper;
                    v.Add(new Vector3(6.72f + u * .8f, y - .01f, z + rough * .5f));
                    uv.Add(new Vector2(u, z));
                }
                if (i == steps) break;
                for (int k = 0; k + 1 < points; k++)
                {
                    int a = i * points + k, b = a + points;
                    t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1);
                }
            }
            MeshObject("Spoil heap", v, uv, t, soil);
        }

        // Company lettering on both sides of the service body. The truck body side sits
        // at about 80% of the half width of its bounds (the mirrors stick out further).
        private void AddVanLogo(GameObject truck)
        {
            var renderers = truck.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var yaw = truck.transform.rotation;
            truck.transform.rotation = Quaternion.identity;
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            var material = CutoutMat("vanlogo", Color.white);
            var pivot = truck.transform.position;
            float length = bounds.size.z, height = bounds.size.y;
            float width = length * .36f, tall = width * .375f;
            foreach (float side in new[] { -1f, 1f })
            {
                float x = bounds.center.x + side * (bounds.extents.x * .815f);
                float y = bounds.min.y + height * .46f;
                float z = bounds.center.z - length * .24f;
                var centre = new Vector3(x, y, z) - pivot;
                // Text runs towards +z seen from the +x side and towards -z from the other.
                var right = Vector3.forward * side * width * .5f;
                var up = Vector3.up * tall * .5f;
                var v = new List<Vector3> { centre - right - up, centre + right - up, centre - right + up, centre + right + up };
                var uv = new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
                var t = new List<int> { 0, 2, 1, 1, 2, 3 };
                var decal = MeshObject("FiberNet lettering", v, uv, t, material);
                decal.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                decal.transform.position = pivot;
                decal.transform.SetParent(truck.transform, true);
            }
            truck.transform.rotation = yaw;
        }

        // A still pose holding on to the ladder instead of standing in mid-air.
        private void PoseClimber(GameObject helper)
        {
            var animation = helper.GetComponentInChildren<Animation>(true);
            if (animation != null && animation["Idle"] != null)
            {
                animation.Play("Idle");
                animation.Sample();
                animation.enabled = false;
            }
            var bones = new Dictionary<string, Transform>();
            foreach (var bone in helper.GetComponentsInChildren<Transform>(true)) bones[bone.name] = bone;
            // Positive angles swing a hanging limb towards the pole (+x).
            string[] names = { "Bip01 L UpperArm", "Bip01 R UpperArm", "Bip01 L Forearm", "Bip01 R Forearm", "Bip01 L Thigh", "Bip01 L Calf" };
            float[] angles = { 70f, 55f, 35f, 45f, 48f, -58f };
            for (int i = 0; i < names.Length; i++)
            {
                Transform bone;
                if (bones.TryGetValue(names[i], out bone)) bone.Rotate(Vector3.forward, angles[i], Space.World);
            }
        }
    }
}
