using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Front gardens: picket fences, thuja hedges, shrubs and flower beds, plus the wooded hills on the horizon.
    public sealed partial class FiberEmpireBootstrap
    {
        private sealed class HousePlot { public Vector3 At; public float Yaw; }
        private readonly List<HousePlot> plots = new List<HousePlot>();

        private sealed class MeshLists
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector2> Uv = new List<Vector2>();
            public readonly List<int> T = new List<int>();
        }

        private void BuildGardens()
        {
            var random = new System.Random(11);
            var bushes = new MeshLists(); var thujas = new MeshLists(); var flowers = new MeshLists();
            var wood = new MeshLists(); var stone = new MeshLists();
            foreach (var plot in plots)
            {
                var turn = Quaternion.Euler(0, plot.Yaw, 0);
                System.Func<float, float, Vector3> spot = (x, z) =>
                {
                    var p = plot.At + turn * new Vector3(x, 0f, z);
                    p.y = GroundHeight(p.x, p.z);
                    return p;
                };
                // Picket fence with a gateway in front of the door, and along both sides.
                for (float x = -4.6f; x < 4.5f; x += .23f)
                    if (Mathf.Abs(x) > 1.2f) Picket(wood, spot(x, 4.25f), turn);
                for (float z = -3.8f; z < 4.2f; z += .23f)
                    Picket(wood, spot(-4.7f, z), turn * Quaternion.Euler(0, 90f, 0));
                foreach (float x in new[] { -4.65f, -1.25f, 1.25f, 4.6f })
                {
                    var foot = spot(x, 4.25f);
                    if (!Paved(foot.x, foot.z)) AddBox(stone, foot + Vector3.up * .65f, new Vector3(.3f, 1.3f, .3f), turn);
                }
                foreach (float rail in new[] { .3f, .8f })
                    foreach (float x in new[] { -2.93f, 2.93f })
                    {
                        var middle = spot(x, 4.23f);
                        if (!Paved(middle.x, middle.z)) AddBox(wood, middle + Vector3.up * rail, new Vector3(3.35f, .07f, .04f), turn);
                    }
                // A thuja screen on one side, shrubs and flowers by the wall.
                for (float z = -3.4f; z < 3.9f; z += .85f)
                    Plant(thujas, spot(4.75f, z), .95f, 1.9f + (float)random.NextDouble() * .5f, random);
                foreach (float x in new[] { -3.7f, -2.6f, 2.5f, 3.6f })
                {
                    float size = .75f + (float)random.NextDouble() * .5f;
                    Plant(random.Next(3) == 0 ? flowers : bushes, spot(x, 3.75f), size * 1.25f, size, random);
                }
                for (float x = -4f; x < 4.2f; x += .75f)
                    if (Mathf.Abs(x) > 1.4f && random.Next(3) > 0) Plant(flowers, spot(x, 4.7f), .7f, .45f, random);
                Plant(bushes, spot(-3.9f, -3.3f), 2.4f, 2.3f, random);
            }
            // Loose shrubs along the roadside verges.
            for (float z = -40f; z < 330f; z += 3.7f)
            {
                float x = RoadBend(z) + (random.Next(2) == 0 ? -1f : 1f) * (7.4f + (float)random.NextDouble() * 1.4f);
                if (Paved(x, z) || houseAreas.Exists(r => r.Contains(new Vector2(x, z)))) continue;
                float size = .5f + (float)random.NextDouble() * .8f;
                Plant(random.Next(5) == 0 ? flowers : bushes, new Vector3(x, GroundHeight(x, z), z), size * 1.3f, size, random);
            }

            Leafage("Garden shrubs", bushes, "bush_card");
            Leafage("Thuja hedges", thujas, "thuja_card");
            Leafage("Flower beds", flowers, "flower_card");
            if (wood.T.Count > 0) MeshObject("Picket fences", wood.V, wood.Uv, wood.T, Mat(new Color(.42f, .27f, .16f)));
            if (stone.T.Count > 0) MeshObject("Fence posts", stone.V, stone.Uv, stone.T, Mat(new Color(.55f, .53f, .5f)));
        }

        private void Leafage(string name, MeshLists lists, string texture)
        {
            if (lists.T.Count == 0) return;
            var material = CutoutMat(texture, Color.white);
            FoliageMesh(name, lists.V, lists.Uv, lists.T, material);
        }

        private void Plant(MeshLists lists, Vector3 at, float width, float height, System.Random random)
        {
            if (Paved(at.x, at.z)) return;
            float turn = (float)random.NextDouble() * 3f;
            AddCross(lists.V, lists.Uv, lists.T, at - Vector3.up * .06f, width, height, turn);
            AddCross(lists.V, lists.Uv, lists.T, at - Vector3.up * .08f, width * .85f, height * .93f, turn + .78f);
        }

        private void Picket(MeshLists lists, Vector3 foot, Quaternion turn)
        {
            if (!Paved(foot.x, foot.z)) AddBox(lists, foot + Vector3.up * .55f, new Vector3(.1f, 1.05f, .035f), turn);
        }

        private static void AddBox(MeshLists lists, Vector3 centre, Vector3 size, Quaternion turn)
        {
            var x = turn * Vector3.right * (size.x * .5f);
            var y = Vector3.up * (size.y * .5f);
            var z = turn * Vector3.forward * (size.z * .5f);
            AddFace(lists, centre - z, x, y);
            AddFace(lists, centre + z, -x, y);
            AddFace(lists, centre + x, z, y);
            AddFace(lists, centre - x, -z, y);
            AddFace(lists, centre + y, x, z);
        }

        // Clockwise as seen from outside: that is the side Unity draws.
        private static void AddFace(MeshLists lists, Vector3 centre, Vector3 right, Vector3 up)
        {
            int n = lists.V.Count;
            lists.V.Add(centre - right - up); lists.V.Add(centre + right - up); lists.V.Add(centre - right + up); lists.V.Add(centre + right + up);
            lists.Uv.Add(new Vector2(0, 0)); lists.Uv.Add(new Vector2(1, 0)); lists.Uv.Add(new Vector2(0, 1)); lists.Uv.Add(new Vector2(1, 1));
            lists.T.Add(n); lists.T.Add(n + 2); lists.T.Add(n + 1); lists.T.Add(n + 1); lists.T.Add(n + 2); lists.T.Add(n + 3);
        }

        // Rolling wooded hills all round the map; the haze turns them blue with distance.
        private void BuildHorizon(Material[] woods)
        {
            const int around = 96, rows = 5;
            const float centreZ = 160f;
            var random = new System.Random(23);
            var v = new List<Vector3>(); var t = new List<int>();
            var trees = new MeshLists[] { new MeshLists(), new MeshLists() };
            var points = new Vector3[rows, around];
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2f / around;
                float crest = 24f + Mathf.PerlinNoise(i * .13f, 3.1f) * 38f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int r = 0; r < rows; r++)
                {
                    float k = r / (rows - 1f);
                    // The inner edge follows the edge of the terrain, which is a rectangle.
                    float edge = Mathf.Min(312f / Mathf.Max(.01f, Mathf.Abs(out_.x)), 272f / Mathf.Max(.01f, Mathf.Abs(out_.z)));
                    var p = new Vector3(0f, 0f, centreZ) + out_ * (edge + k * 110f);
                    p.y = -2f + crest * Mathf.Sin(k * Mathf.PI * .5f);
                    points[r, i] = p;
                    v.Add(p);
                }
            }
            for (int r = 0; r < rows - 1; r++)
                for (int i = 0; i < around; i++)
                {
                    int a = i * rows + r, b = ((i + 1) % around) * rows + r;
                    t.Add(a); t.Add(a + 1); t.Add(b); t.Add(b); t.Add(a + 1); t.Add(b + 1);
                    t.Add(a); t.Add(b); t.Add(a + 1); t.Add(b); t.Add(b + 1); t.Add(a + 1);
                    for (int n = 0; n < 9; n++)
                    {
                        float u = (float)random.NextDouble(), w = (float)random.NextDouble();
                        var foot = Vector3.Lerp(Vector3.Lerp(points[r, i], points[r, (i + 1) % around], u), Vector3.Lerp(points[r + 1, i], points[r + 1, (i + 1) % around], u), w);
                        float height = 9f + (float)random.NextDouble() * 6f;
                        var list = trees[random.Next(3) == 0 ? 1 : 0];
                        AddCross(list.V, list.Uv, list.T, foot - Vector3.up * 1.5f, height * .62f, height, (float)random.NextDouble() * 3f);
                    }
                }
            var hills = MeshObject("Wooded hills", v, null, t, Mat(new Color(.20f, .31f, .17f)));
            var normals = new Vector3[v.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            hills.GetComponent<MeshFilter>().sharedMesh.normals = normals;
            hills.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int c = 0; c < trees.Length; c++) FoliageMesh("Hill woods", trees[c].V, trees[c].Uv, trees[c].T, woods[c]);
        }
    }
}
