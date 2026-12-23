using System.Collections.Generic;
using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Dense tufts of grass in a ring of tiles that follows the player.
    public sealed partial class FiberEmpireBootstrap
    {
        private const float TileSize = 10f;
        private const int TileRing = 2, ClumpsPerTile = 750;

        private sealed class GrassTile
        {
            public int X, Z;
            public bool Used;
            public Mesh Mesh;
            public GameObject Object;
        }

        private readonly List<GrassTile> grassTiles = new List<GrassTile>();
        private Material bladeMaterial;

        private bool Paved(float x, float z)
        {
            if (x > InteriorEdge) return true;
            if (x > 3f && x < 56f && z > 212f && z < 270f && (x < 17.2f || Mathf.Abs(z - 241f) < 2.2f)) return true;   // estate car park and paths
            if (z > MainRoadStart - 2f && z < MainRoadEnd + 2f && Mathf.Abs(x - RoadBend(z)) < 4.7f) return true;
            if (Mathf.Abs(x) < CrossRoadHalf + 2f && Mathf.Abs(z - CrossRoadZ(x)) < 4.7f) return true;
            float side = x - RoadBend(z);
            if (z > -46f && z < 137f && side > -6.1f && side < -4f) return true;                       // sidewalk
            if (x > HqCentre.x - 22f && x < -4f && Mathf.Abs(z - HqCentre.z) < 17f) return true;          // headquarters and its yard
            if (x > ServerCentre.x - 5f && x < -4f && Mathf.Abs(z - ServerCentre.z) < 5.5f) return true;   // server room plot and uplink
            if (x > 4.6f && x < 7.8f && z > -4f && z < 4f) return true;                                  // open trench
            return false;
        }

        private void RefreshGrass(Vector3 at)
        {
            foreach (var tile in grassTiles)
                if (at.x > tile.X * TileSize - 4f && at.x < (tile.X + 1) * TileSize + 4f && at.z > tile.Z * TileSize - 4f && at.z < (tile.Z + 1) * TileSize + 4f)
                    tile.Used = false;
        }

        private void UpdateGrass()
        {
            if (bladeMaterial == null)
            {
                var shader = Resources.Load<Shader>("FiberEmpire/Shaders/Grass");
                if (shader == null) return;
                bladeMaterial = new Material(shader); mats.Add(bladeMaterial);
                var card = Resources.Load<Texture2D>("FiberEmpire/Textures/tuft_card");
                if (card) card.wrapMode = TextureWrapMode.Clamp;
                bladeMaterial.SetTexture("_MainTex", card);
                for (int i = 0; i < (TileRing * 2 + 1) * (TileRing * 2 + 1); i++)
                {
                    var tile = new GrassTile { Mesh = new Mesh(), Object = new GameObject("Grass tile") };
                    tile.Object.AddComponent<MeshFilter>().sharedMesh = tile.Mesh;
                    var renderer = tile.Object.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = bladeMaterial;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    grassTiles.Add(tile);
                }
            }
            // Centre the ring a little ahead of the camera.
            var focus = cam.position + cam.forward * 12f;
            int cx = Mathf.FloorToInt(focus.x / TileSize), cz = Mathf.FloorToInt(focus.z / TileSize);
            for (int dx = -TileRing; dx <= TileRing; dx++)
                for (int dz = -TileRing; dz <= TileRing; dz++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (grassTiles.Exists(t => t.Used && t.X == x && t.Z == z)) continue;
                    var free = grassTiles.Find(t => !t.Used || Mathf.Abs(t.X - cx) > TileRing || Mathf.Abs(t.Z - cz) > TileRing);
                    if (free == null) return;
                    free.X = x; free.Z = z; free.Used = true;
                    FillTile(free);
                    return;   // one tile per frame keeps the frame rate even
                }
        }

        private void FillTile(GrassTile tile)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tall = new List<Vector2>(); var normals = new List<Vector3>(); var t = new List<int>();
            var random = new System.Random(tile.X * 73856093 ^ tile.Z * 19349663);
            float x0 = tile.X * TileSize, z0 = tile.Z * TileSize;
            var near = new List<Rect>();
            var area = new Rect(x0, z0, TileSize, TileSize);
            foreach (var house in houseAreas)
                if (house.Overlaps(area)) near.Add(house);
            for (int i = 0; i < ClumpsPerTile; i++)
            {
                float px = x0 + (float)random.NextDouble() * TileSize, pz = z0 + (float)random.NextDouble() * TileSize;
                float dry = Mathf.PerlinNoise(px * .09f + 7f, pz * .09f + 3f) * 2.2f - .9f;
                float lush = Mathf.PerlinNoise(px * .17f, pz * .17f);
                if (Paved(px, pz) || DugGround(px, pz) || near.Exists(r => r.Contains(new Vector2(px, pz)))) continue;
                var root = new Vector3(px, GroundHeight(px, pz), pz);
                float height = (.09f + (float)random.NextDouble() * .09f) * (.6f + lush);
                float width = .38f + (float)random.NextDouble() * .18f;
                float angle = (float)random.NextDouble() * Mathf.PI;
                float tint = dry * .8f;
                // Two crossed cards per tuft, leaning a little so they read from above.
                for (int card = 0; card < 2; card++)
                {
                    float a = angle + card * Mathf.PI * .5f;
                    var half = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (width * .5f);
                    var lean = new Vector3(-half.z, 0, half.x) * .3f;
                    int n = v.Count;
                    v.Add(root - half); v.Add(root + half);
                    v.Add(root + half + lean + Vector3.up * height); v.Add(root - half + lean + Vector3.up * height);
                    uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                    tall.Add(new Vector2(0, tint)); tall.Add(new Vector2(0, tint)); tall.Add(new Vector2(height, tint)); tall.Add(new Vector2(height, tint));
                    for (int k = 0; k < 4; k++) normals.Add(Vector3.up);
                    t.Add(n); t.Add(n + 2); t.Add(n + 1); t.Add(n); t.Add(n + 3); t.Add(n + 2);
                }
            }
            tile.Mesh.Clear();
            tile.Mesh.SetVertices(v); tile.Mesh.SetUVs(0, uv); tile.Mesh.SetUVs(1, tall); tile.Mesh.SetNormals(normals);
            tile.Mesh.SetTriangles(t, 0); tile.Mesh.RecalculateBounds();
        }
    }
}
