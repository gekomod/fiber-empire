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
        // Adds the baked ambient shading (second UV set) to a house model.
        private void ShadeHouse(GameObject model, string name)
        {
            var shader = Resources.Load<Shader>("FiberEmpire/Shaders/House");
            var shading = Resources.Load<Texture2D>("FiberEmpire/Textures/ao_" + name);
            if (!model || shader == null || shading == null) return;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                {
                    if (!material) continue;
                    material.shader = shader;
                    material.SetTexture("_AOTex", shading);
                }
        }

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
                        bool hair = name.Contains("opacity");
                        bool foliage = cutout != null && (hair || name.Contains("leaves") || name.Contains("needle"));
                        replacement = foliage ? new Material(cutout) : new Material(runtimeTemplate);
                        if (source.HasProperty("baseColorTexture"))
                        {
                            replacement.SetTexture("_MainTex", source.GetTexture("baseColorTexture"));
                            replacement.SetTextureScale("_MainTex", source.GetTextureScale("baseColorTexture"));
                            replacement.SetTextureOffset("_MainTex", source.GetTextureOffset("baseColorTexture"));
                        }
                        if (source.HasProperty("baseColorFactor"))
                            replacement.SetColor("_Color", source.GetColor("baseColorFactor"));
                        if (foliage)
                        {
                            replacement.SetFloat("_Cutoff", .4f);
                            if (hair) replacement.SetFloat("_Lift", .03f);
                        }
                        else
                        {
                            replacement.SetFloat("_Metallic", 0f);
                            float shine = name.Contains("glass") ? .86f : name.Contains("paint") ? .62f : name.Contains("metal") ? .5f : .12f;
                            replacement.SetFloat("_Smoothness", shine);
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

        private static bool OpenGround(float x, float z)
        {
            if (z > MainRoadStart - 10f && z < MainRoadEnd + 10f && Mathf.Abs(x - RoadBend(z)) < 14f) return true;
            if (Mathf.Abs(x) < CrossRoadHalf + 10f && Mathf.Abs(z - CrossRoadZ(x)) < 14f) return true;
            if (x > -42f && x < 68f && z > -50f && z < 165f) return true;   // Brzozowo and the headquarters
            foreach (var village in Villages)
                if (Mathf.Abs(x - village.Centre.x) < 52f && Mathf.Abs(z - village.Centre.z) < 52f) return true;
            return Mathf.Abs(x - DabrowaTower.x) < 12f && Mathf.Abs(z - DabrowaTower.z) < 12f;
        }

        private void BuildForest()
        {
            var random = new System.Random(5);
            var textures = new[] { "conifer", "broadleaf", "conifer" };
            var tints = new[] { new Color(.82f, .9f, .86f), Color.white, new Color(.95f, 1f, .82f) };
            var materials = new Material[textures.Length];
            for (int c = 0; c < textures.Length; c++) materials[c] = CutoutMat(textures[c], tints[c]);

            // Woods are built in square patches so the phone can skip the ones out of view.
            const float patch = 160f;
            for (float px = -320f; px < 320f; px += patch)
            for (float pz = -120f; pz < 440f; pz += patch)
            for (int c = 0; c < textures.Length; c++)
            {
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                for (int i = 0; i < 230; i++)
                {
                    float x = px + (float)random.NextDouble() * patch, z = pz + (float)random.NextDouble() * patch;
                    float height = 5f + (float)random.NextDouble() * 5f, turn = (float)random.NextDouble() * 3f;
                    bool edge = Mathf.Abs(x) > 270f || z < -80f || z > 420f;
                    if (x > 320f || z > 440f || OpenGround(x, z)) continue;
                    if (!edge && Mathf.PerlinNoise(x * .02f + 40f, z * .02f + 40f) < .45f) continue;   // fields between woods
                    AddCross(v, uv, t, new Vector3(x, GroundHeight(x, z) - .4f, z), height * .6f, height, turn);
                }
                if (t.Count > 0) FoliageMesh("Forest patch", v, uv, t, materials[c]);
            }

            // A wooded rise closes the horizon around the map.
            var hv = new List<Vector3>(); var ht = new List<int>();
            var inner = new[] { new Vector3(-300, -1.5f, -100), new Vector3(-300, -1.5f, 420), new Vector3(300, -1.5f, 420), new Vector3(300, -1.5f, -100) };
            var outer = new[] { new Vector3(-350, 18, -150), new Vector3(-350, 18, 470), new Vector3(350, 18, 470), new Vector3(350, 18, -150) };
            for (int i = 0; i <= 4; i++)
            {
                hv.Add(inner[i % 4]); hv.Add(outer[i % 4]);
                if (i == 4) break;
                int n = i * 2;
                ht.Add(n); ht.Add(n + 2); ht.Add(n + 1); ht.Add(n + 1); ht.Add(n + 2); ht.Add(n + 3);
                // Seen from inside the square whichever way the faces wind.
                ht.Add(n); ht.Add(n + 1); ht.Add(n + 2); ht.Add(n + 1); ht.Add(n + 3); ht.Add(n + 2);
            }
            var hills = MeshObject("Wooded hills", hv, null, ht, Mat(new Color(.17f, .30f, .16f)));
            hills.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildFarVillage()
        {
            var spots = new[] { new Vector3(-24, 0, 90), new Vector3(27, 0, 62), new Vector3(-12, 0, 122), new Vector3(16, 0, 136), new Vector3(-30, 0, 38) };
            foreach (var p in spots) House(p, p.x < 0 ? 90f : -90f);
        }

    }
}
