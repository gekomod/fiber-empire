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
                            float shine = name.Contains("glass") ? .8f : name.Contains("paint") ? .45f : name.Contains("metal") ? .5f : .12f;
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
                    if (Mathf.Abs(x - HqCentre.x) < 18f && Mathf.Abs(z - HqCentre.z) < 14f) continue;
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
            foreach (var p in spots) House(p);
        }

    }
}
