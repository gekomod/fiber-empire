using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Scenery built from code: textured ground, grass, distant forest and the work site.
    public sealed partial class FiberEmpireBootstrap
    {
        private static readonly Vector3 SpawnPoint = new Vector3(5.2f, .1f, -6f);
        private static readonly Vector3 CabinetPoint = new Vector3(6.2f, 0f, 17f);
        private readonly List<Rect> houseAreas = new List<Rect>();
        private Transform objectiveMarker;

        private static float RoadBend(float z) { return Mathf.Sin(z * .018f) * 2.1f; }

        private static float GroundHeight(float wx, float wz)
        {
            float broad = Mathf.PerlinNoise((wx + 310f) * .018f, (wz + 170f) * .018f);
            float detail = Mathf.PerlinNoise((wx + 80f) * .075f, (wz + 90f) * .075f);
            float roadDistance = Mathf.Abs(wx - RoadBend(wz));
            // Flat around the village street, rolling further out.
            float hills = Mathf.Clamp01((roadDistance - 24f) / 20f);
            return ((broad - .5f) * 3f + (detail - .5f) * .24f) * hills - .03f;
        }

        private Material TexMat(string texture, Color tint, Vector2 tiling, float smoothness = .08f)
        {
            if (runtimeTemplate == null) runtimeTemplate = Resources.Load<Material>("FiberEmpireRuntime");
            var m = new Material(runtimeTemplate);
            m.SetTexture("_MainTex", Resources.Load<Texture2D>("FiberEmpire/Textures/" + texture));
            m.mainTextureScale = tiling;
            m.SetColor("_Color", tint);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smoothness);
            mats.Add(m);
            return m;
        }

        private void SetUpAtmosphere()
        {
            var skyShader = Resources.Load<Shader>("FiberEmpire/Shaders/Sky");
            if (skyShader != null)
            {
                var sky = new Material(skyShader); mats.Add(sky);
                RenderSettings.skybox = sky;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.62f, .72f, .86f);
            RenderSettings.ambientEquatorColor = new Color(.52f, .54f, .52f);
            RenderSettings.ambientGroundColor = new Color(.30f, .28f, .24f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.72f, .82f, .91f);
            RenderSettings.fogStartDistance = 55f; RenderSettings.fogEndDistance = 260f;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.antiAliasing = 2;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            foreach (var existing in FindObjectsByType<Light>(FindObjectsSortMode.None)) existing.enabled = false;
            var sun = new GameObject("Fiber Empire sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .93f, .80f); sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = .6f;
            sun.shadowBias = .05f; sun.shadowNormalBias = .4f;
            sun.transform.rotation = Quaternion.Euler(40, -32, 0);
            RenderSettings.sun = sun;
        }

        // Primitive without a collider, used for scenery only.
        private GameObject Deco(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Vector3 euler = default(Vector3))
        {
            var g = Make(type, name, position, scale, material);
            var collider = g.GetComponent<Collider>();
            if (collider) Destroy(collider);
            g.transform.rotation = Quaternion.Euler(euler);
            return g;
        }

        private void Bar(string name, Vector3 a, Vector3 b, float thickness, Material material)
        {
            var g = Deco(PrimitiveType.Cylinder, name, (a + b) * .5f, new Vector3(thickness, Vector3.Distance(a, b) * .5f, thickness), material);
            g.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
        }

        private GameObject MeshObject(string name, List<Vector3> vertices, List<Vector2> uv, List<int> triangles, Material material)
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            if (uv != null) mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var g = new GameObject(name);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = material;
            return g;
        }

        private static void AddFrustum(List<Vector3> v, List<int> t, Vector3 basePoint, float bottom, float top, float height, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                var da = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var db = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                int n = v.Count;
                v.Add(basePoint + da * bottom); v.Add(basePoint + db * bottom);
                v.Add(basePoint + da * top + Vector3.up * height); v.Add(basePoint + db * top + Vector3.up * height);
                t.Add(n); t.Add(n + 2); t.Add(n + 1);
                t.Add(n + 1); t.Add(n + 2); t.Add(n + 3);
            }
        }

        private void BuildScenery()
        {
            BuildSidewalk();
            BuildGrass();
            BuildForest();
            BuildWorkSite();
        }

        private void BuildSidewalk()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= 60; i++)
            {
                float z = -45f + i * 3f, x = RoadBend(z) - 4.1f;
                v.Add(new Vector3(x - 1.9f, .05f, z)); v.Add(new Vector3(x, .05f, z));
                uv.Add(new Vector2(0, z / 2f)); uv.Add(new Vector2(1, z / 2f));
                if (i == 60) break;
                int a = i * 2;
                t.Add(a); t.Add(a + 2); t.Add(a + 1); t.Add(a + 1); t.Add(a + 2); t.Add(a + 3);
            }
            MeshObject("Paved sidewalk", v, uv, t, TexMat("paving", Color.white, Vector2.one));
        }

        private void BuildGrass()
        {
            var shader = Resources.Load<Shader>("FiberEmpire/Shaders/Cutout");
            if (shader == null) return;
            var material = new Material(shader); mats.Add(material);
            material.mainTexture = Resources.Load<Texture2D>("FiberEmpire/Textures/tuft");
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var random = new System.Random(11);
            for (int i = 0; i < 2600; i++)
            {
                float z = -32f + (float)random.NextDouble() * 75f;
                float side = random.Next(2) == 0 ? -1f : 1f;
                float x = RoadBend(z) + side * (side < 0 ? 6.2f + (float)random.NextDouble() * 9f : 4.3f + (float)random.NextDouble() * 10f);
                if (houseAreas.Exists(r => r.Contains(new Vector2(x, z)))) continue;
                if (x > 4.6f && x < 7.6f && z > -4f && z < 4f) continue;   // open trench
                float size = .22f + (float)random.NextDouble() * .28f;
                float turn = (float)random.NextDouble() * Mathf.PI;
                for (int q = 0; q < 2; q++)
                {
                    var d = new Vector3(Mathf.Cos(turn + q * 1.57f), 0, Mathf.Sin(turn + q * 1.57f)) * size * .7f;
                    var p = new Vector3(x, GroundHeight(x, z), z);
                    int n = v.Count;
                    v.Add(p - d); v.Add(p + d); v.Add(p - d + Vector3.up * size); v.Add(p + d + Vector3.up * size);
                    uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1));
                    t.Add(n); t.Add(n + 2); t.Add(n + 1); t.Add(n + 1); t.Add(n + 2); t.Add(n + 3);
                }
            }
            var grassObject = MeshObject("Grass tufts", v, uv, t, material);
            grassObject.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void BuildForest()
        {
            var random = new System.Random(5);
            var colors = new[] { new Color(.11f, .24f, .15f), new Color(.15f, .30f, .16f), new Color(.20f, .34f, .18f) };
            for (int c = 0; c < colors.Length; c++)
            {
                var v = new List<Vector3>(); var t = new List<int>();
                for (int i = 0; i < 420; i++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float radius = 88f + (float)random.NextDouble() * 48f;
                    float x = Mathf.Cos(angle) * radius, z = 35f + Mathf.Sin(angle) * radius;
                    float height = 5f + (float)random.NextDouble() * 6f + (radius - 88f) * .12f;
                    AddFrustum(v, t, new Vector3(x, GroundHeight(x, z) - .5f, z), height * .28f, 0f, height, 7);
                }
                var forest = MeshObject("Distant forest", v, null, t, Mat(colors[c]));
                forest.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void TrafficCone(Vector3 p, Material orange, Material stripe, Material rubber)
        {
            Deco(PrimitiveType.Cube, "Cone base", p + Vector3.up * .03f, new Vector3(.46f, .06f, .46f), rubber);
            float[] y = { .06f, .30f, .48f, .78f };
            float[] r = { .17f, .12f, .085f, .025f };
            for (int i = 0; i < 3; i++)
            {
                var v = new List<Vector3>(); var t = new List<int>();
                AddFrustum(v, t, p + Vector3.up * y[i], r[i], r[i + 1], y[i + 1] - y[i], 16);
                MeshObject("Traffic cone", v, null, t, i == 1 ? stripe : orange);
            }
        }

        private void BuildWorkSite()
        {
            var wood = TexMat("wood", Color.white, Vector2.one);
            var poleWood = TexMat("wood", new Color(.55f, .45f, .36f), new Vector2(1, 4));
            var soil = TexMat("soil", Color.white, new Vector2(1, 6));
            var black = Mat(new Color(.04f, .045f, .05f), .2f);
            var steel = Mat(new Color(.55f, .58f, .60f), .7f);
            var orange = Mat(new Color(.98f, .38f, .05f));
            var white2 = Mat(new Color(.93f, .93f, .90f));
            var yellow2 = Mat(new Color(.95f, .72f, .08f), .3f);

            // Wooden utility poles with overhead lines.
            float[] poles = { 6f, 31f, 56f, 81f };
            foreach (float z in poles)
            {
                Deco(PrimitiveType.Cylinder, "Wooden utility pole", new Vector3(7f, 4.2f, z), new Vector3(.3f, 4.2f, .3f), poleWood);
                Deco(PrimitiveType.Cube, "Crossarm", new Vector3(7f, 7.9f, z), new Vector3(1.4f, .1f, .1f), black);
                Deco(PrimitiveType.Cube, "Splice box", new Vector3(6.72f, 5.6f, z), new Vector3(.22f, .5f, .36f), black);
                Deco(PrimitiveType.Cube, "Warning plate", new Vector3(6.6f, 5.6f, z), new Vector3(.02f, .2f, .2f), yellow2);
            }
            for (int i = 0; i + 1 < poles.Length; i++)
                foreach (float offset in new[] { -.6f, 0f, .6f })
                {
                    var line = new GameObject("Overhead line").AddComponent<LineRenderer>();
                    line.sharedMaterial = black; line.startWidth = line.endWidth = .03f;
                    line.positionCount = 11;
                    for (int k = 0; k <= 10; k++)
                    {
                        float u = k / 10f;
                        line.SetPosition(k, new Vector3(7f + offset, 7.98f - Mathf.Sin(u * Mathf.PI) * .55f, Mathf.Lerp(poles[i], poles[i + 1], u)));
                    }
                }

            // Extension ladder with a second technician.
            var foot = new Vector3(5.25f, 0f, 6f); var top = new Vector3(6.8f, 5.4f, 6f);
            var rail = new Vector3(0, 0, .24f);
            Bar("Ladder rail", foot + rail, top + rail, .07f, yellow2);
            Bar("Ladder rail", foot - rail, top - rail, .07f, yellow2);
            for (int i = 1; i < 18; i++)
            {
                var p = Vector3.Lerp(foot, top, i / 18f);
                Bar("Ladder rung", p - rail, p + rail, .045f, steel);
            }
            if (workerModel != null)
            {
                var helper = Instantiate(workerModel);
                helper.name = "Technician on the ladder";
                helper.transform.position = Vector3.Lerp(foot, top, .5f) + new Vector3(-.12f, 0, 0);
                helper.transform.rotation = Quaternion.Euler(0, 90, 0);
                helper.SetActive(true);
                var animation = helper.GetComponentInChildren<Animation>(true);
                if (animation != null) { animation.wrapMode = WrapMode.Loop; animation.Play("Idle"); }
            }

            // Cable drum next to the trench.
            var hub = new Vector3(7.9f, .8f, -2.4f);
            foreach (float side in new[] { -.42f, .42f })
            {
                Deco(PrimitiveType.Cylinder, "Drum flange", hub + Vector3.forward * side, new Vector3(1.6f, .05f, 1.6f), wood, new Vector3(90, 0, 0));
                Deco(PrimitiveType.Cylinder, "Drum hub", hub + Vector3.forward * side * 1.16f, new Vector3(.22f, .03f, .22f), black, new Vector3(90, 0, 0));
            }
            Deco(PrimitiveType.Cylinder, "Wound cable", hub, new Vector3(1.05f, .37f, 1.05f), black, new Vector3(90, 0, 0));

            // Open trench with ducts.
            Deco(PrimitiveType.Cube, "Trench", new Vector3(6.25f, -.02f, 0f), new Vector3(.9f, .05f, 7.5f), soil);
            var random = new System.Random(3);
            for (int i = 0; i < 46; i++)
            {
                float s = .18f + (float)random.NextDouble() * .3f;
                Deco(PrimitiveType.Sphere, "Spoil heap", new Vector3(6.95f + (float)random.NextDouble() * .3f, .02f, -3.6f + i * .16f), new Vector3(s * 1.4f, s * .7f, s * 1.2f), soil);
            }
            foreach (float x in new[] { 6.05f, 6.22f, 6.4f })
                Bar("Cable duct", new Vector3(x, .06f, -3.6f), new Vector3(x + .1f, .06f, 3.6f), .11f, orange);
            Bar("Fiber cable", hub + new Vector3(-.3f, -.45f, 0), new Vector3(6.25f, .12f, -.6f), .05f, black);

            var rubber = Mat(new Color(.08f, .08f, .09f));
            foreach (var p in new[] { new Vector3(4.35f, 0, -3.5f), new Vector3(4.35f, 0, .5f), new Vector3(4.4f, 0, 4.4f), new Vector3(4.5f, 0, 9.5f) })
                TrafficCone(p, orange, white2, rubber);

            // Garden fence.
            for (int i = 0; i <= 48; i++)
                Deco(PrimitiveType.Cube, "Fence picket", new Vector3(11.2f, .65f, -20f + i * .5f), new Vector3(.05f, 1.3f, .08f), black);
            Deco(PrimitiveType.Cube, "Fence rail", new Vector3(11.2f, .95f, -8f), new Vector3(.07f, .07f, 24f), black);
            Deco(PrimitiveType.Cube, "Fence rail", new Vector3(11.2f, .35f, -8f), new Vector3(.07f, .07f, 24f), black);

            // Objective marker above the FTTH cabinet.
            var marker = Deco(PrimitiveType.Cube, "Objective marker", CabinetPoint + Vector3.up * 2.6f, Vector3.one * .34f, yellow2, new Vector3(45, 0, 45));
            marker.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            objectiveMarker = marker.transform;
        }

        private void BuildCabinet(Vector3 p)
        {
            var shell = TexMat("concrete", new Color(.95f, .96f, .98f), Vector2.one, .35f);
            var dark = Mat(new Color(.07f, .09f, .11f), .2f);
            var green = Mat(new Color(.10f, .72f, .30f));
            var cable = Mat(new Color(.96f, .80f, .10f));
            Deco(PrimitiveType.Cube, "Cabinet plinth", p + new Vector3(0, .1f, 0), new Vector3(.62f, .2f, 1.36f), dark);
            var body = Make(PrimitiveType.Cube, "FTTH cabinet", p + new Vector3(.04f, .9f, 0), new Vector3(.5f, 1.45f, 1.3f), shell);
            Deco(PrimitiveType.Cube, "Cabinet interior", p + new Vector3(-.215f, .9f, 0), new Vector3(.02f, 1.3f, 1.14f), dark);
            for (int row = 0; row < 3; row++)
                for (int port = 0; port < 12; port++)
                {
                    var at = p + new Vector3(-.235f, 1.34f - row * .2f, -.49f + port * .09f);
                    Deco(PrimitiveType.Cube, "SC adapter", at, new Vector3(.03f, .06f, .055f), green);
                    Bar("Pigtail", at + Vector3.down * .03f, new Vector3(at.x, p.y + .42f, p.z + (port - 5.5f) * .03f), .012f, cable);
                }
            Deco(PrimitiveType.Cube, "Cabinet roof", p + new Vector3(.02f, 1.66f, 0), new Vector3(.68f, .08f, 1.42f), shell);
            Deco(PrimitiveType.Cube, "Open door", p + new Vector3(-.54f, .9f, .86f), new Vector3(.62f, 1.4f, .05f), shell, new Vector3(0, 22, 0));
        }

        private void BuildTower(Vector3 p)
        {
            var red = Mat(new Color(.80f, .10f, .08f), .3f);
            var white2 = Mat(new Color(.92f, .92f, .92f), .3f);
            const int levels = 8; const float step = 3f;
            for (int level = 0; level < levels; level++)
            {
                var material = level % 2 == 0 ? red : white2;
                float a = Mathf.Lerp(2.6f, .45f, level / (float)levels), b = Mathf.Lerp(2.6f, .45f, (level + 1) / (float)levels);
                for (int c = 0; c < 4; c++)
                {
                    var from = Corner(c, a) + p + Vector3.up * level * step;
                    var to = Corner(c, b) + p + Vector3.up * (level + 1) * step;
                    var next = Corner(c + 1, b) + p + Vector3.up * (level + 1) * step;
                    Bar("Tower leg", from, to, .16f, material);
                    Bar("Tower brace", from, next, .07f, material);
                    Bar("Tower ring", to, next, .07f, material);
                }
            }
            for (int i = 0; i < 3; i++)
                Deco(PrimitiveType.Cube, "Panel antenna", p + new Vector3(Mathf.Cos(i * 2.09f) * .7f, levels * step - 1f, Mathf.Sin(i * 2.09f) * .7f), new Vector3(.28f, 1.7f, .18f), white2, new Vector3(0, -i * 120 + 90, 0));
        }

        private static Vector3 Corner(int index, float half)
        {
            int i = index % 4;
            return new Vector3(i == 0 || i == 3 ? -half : half, 0, i < 2 ? -half : half);
        }
    }
}
