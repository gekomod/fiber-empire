using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // The housing estate: apartment blocks, their stairwell and basement, and the basement server room job.
    public sealed partial class FiberEmpireBootstrap
    {
        private sealed class BlockSpot
        {
            public string Name;
            public Vector3 At;
            public float Depth, Width, Height, DoorAlong;
            public int Reward, Xp, Clients;

            public Vector3 Door { get { return At + new Vector3(-Depth / 2f, 0f, DoorAlong); } }
        }

        private static readonly BlockSpot[] Blocks =
        {
            new BlockSpot { Name = "Blok 3", At = new Vector3(22f, 0f, 225f), Depth = 10f, Width = 20f, Height = 15f, DoorAlong = 1.57f, Reward = 4000, Xp = 300, Clients = 24 },
            new BlockSpot { Name = "Blok 5", At = new Vector3(22f, 0f, 257f), Depth = 10f, Width = 20f, Height = 15f, DoorAlong = 1.57f, Reward = 5000, Xp = 350, Clients = 24 },
            new BlockSpot { Name = "Wieżowiec 7", At = new Vector3(48f, 0f, 241f), Depth = 12f, Width = 15f, Height = 32f, DoorAlong = 1.73f, Reward = 7500, Xp = 450, Clients = 44 }
        };

        // Order numbers from this one upwards are the basement jobs, one per block.
        private const int BlockOrder = 100000;

        // Both interiors sit far outside the map; the player is moved there through a door.
        private static readonly Vector3 LobbyOrigin = new Vector3(600f, 40f, 0f);
        private static readonly Vector3 BasementOrigin = new Vector3(640f, 40f, 0f);
        private const float InteriorEdge = 500f;

        private GameObject blockModel, towerModel, lobbyModel, basementModel, basement;
        private Transform looseCables, routedCables, blockRack, patchCords;
        private int blockEntered, blocksWired;

        // 0 outside, 1 stairwell, 2 basement.
        private int Interior
        {
            get
            {
                if (!player || player.transform.position.x < InteriorEdge) return 0;
                return player.transform.position.x < (LobbyOrigin.x + BasementOrigin.x) / 2f ? 1 : 2;
            }
        }

        private static Mission BlockJob(int index)
        {
            var block = Blocks[index];
            var door = block.Door;
            var rack = BasementOrigin + new Vector3(3.2f, 0f, 0f);
            var middle = BasementOrigin + new Vector3(-.8f, 0f, 0f);
            return new Mission
            {
                Title = block.Name + ": serwerownia w piwnicy", Reward = block.Reward, Xp = block.Xp, Clients = block.Clients, Steps = new[]
                {
                    NewStep(StepKind.Drive, "Jedź na osiedle: " + block.Name, "Jesteś pod blokiem. Wejdź do klatki i zejdź do piwnicy.", RoadBend(door.z) + 1.2f, door.z, 4),
                    At(StepKind.Work, "Zamontuj szafę w serwerowni", "Szafa stoi.", rack, 1),
                    At(StepKind.Work, "Sprowadź kable z pionów do szafy", "Wszystkie kable z bloku są w szafie.", middle, 0),
                    At(StepKind.Splice, "Zespawaj włókna z mieszkań", "Włókna zespawane.", rack, 2),
                    At(StepKind.Patch, "Wepnij piony w przełącznicę", "Piony wpięte.", rack, 2),
                    At(StepKind.Measure, "Zmierz tłumienie", "Blok ma internet!", rack, 4)
                }
            };
        }

        private bool BlockWired(int index) { return (blocksWired & (1 << index)) != 0; }

        private int NextBlock()
        {
            for (int i = 0; i < Blocks.Length; i++)
                if (!BlockWired(i)) return i;
            return -1;
        }

        private void BuildEstate()
        {
            var asphalt = Mat(new Color(.2f, .21f, .23f));
            var paving = Mat(new Color(.56f, .55f, .53f));
            Deco(PrimitiveType.Cube, "Estate car park", new Vector3(8.6f, -.02f, 241f), new Vector3(10.4f, .07f, 56f), asphalt);
            Deco(PrimitiveType.Cube, "Estate pavement", new Vector3(15.3f, 0f, 241f), new Vector3(3.4f, .08f, 56f), paving);
            Deco(PrimitiveType.Cube, "Estate path", new Vector3(34.5f, -.01f, 241f), new Vector3(15f, .08f, 4f), paving);
            for (float z = 216f; z < 268f; z += 3f)
                Deco(PrimitiveType.Cube, "Parking line", new Vector3(11f, .025f, z), new Vector3(4.6f, .01f, .12f), paving);

            for (int i = 0; i < Blocks.Length; i++)
            {
                var block = Blocks[i];
                var model = i == 2 ? towerModel : blockModel;
                if (model != null) PlaceModel(model, block.Name, block.At, 0f);
                Solid(block.Name, block.At + Vector3.up * (block.Height * .5f), new Vector3(block.Depth + .2f, block.Height, block.Width + .2f));
                houseAreas.Add(new Rect(block.At.x - block.Depth / 2f - 1f, block.At.z - block.Width / 2f - 1f, block.Depth + 2f, block.Width + 2f));
            }
            Sign("OSIEDLE SŁONECZNE", new Vector3(5f, 3.1f, 209f), .045f, Color.white, 0f);
            Deco(PrimitiveType.Cube, "Estate sign", new Vector3(5f, 3.1f, 209.1f), new Vector3(7f, .9f, .12f), Mat(new Color(.07f, .25f, .5f)));
            foreach (float x in new[] { 2.2f, 7.8f })
                Deco(PrimitiveType.Cylinder, "Estate sign post", new Vector3(x + .2f, 1.4f, 209.1f), new Vector3(.12f, 1.4f, .12f), paving);

            BuildLobby();
            BuildBasement();
        }

        private void ApplyBake(GameObject model, string name)
        {
            var shader = Resources.Load<Shader>("FiberEmpire/Shaders/Baked");
            var light = Resources.Load<Texture2D>("FiberEmpire/Textures/bake_" + name);
            if (!model || shader == null || light == null) return;
            var material = new Material(shader);
            material.mainTexture = light;
            mats.Add(material);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var list = renderer.sharedMaterials;
                for (int i = 0; i < list.Length; i++) list[i] = material;
                renderer.sharedMaterials = list;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // Floor, ceiling and four walls.
        private void RoomWalls(string name, Vector3 origin, float halfX, float halfZ, float height)
        {
            Solid(name + " floor", origin + Vector3.down * .25f, new Vector3(halfX * 2f + 1f, .5f, halfZ * 2f + 1f));
            Solid(name + " ceiling", origin + Vector3.up * (height + .25f), new Vector3(halfX * 2f + 1f, .5f, halfZ * 2f + 1f));
            foreach (float side in new[] { -1f, 1f })
            {
                Solid(name + " wall", origin + new Vector3(side * (halfX + .1f), height / 2f, 0f), new Vector3(.2f, height, halfZ * 2f + .4f));
                Solid(name + " wall", origin + new Vector3(0f, height / 2f, side * (halfZ + .1f)), new Vector3(halfX * 2f + .4f, height, .2f));
            }
        }

        private void BuildLobby()
        {
            var o = LobbyOrigin;
            if (lobbyModel != null) PlaceModel(lobbyModel, "Stairwell", o, 0f);
            RoomWalls("Stairwell", o, 3.2f, 2.8f, 2.9f);
            Solid("Stairs", o + new Vector3(1.5f, 1f, 2.1f), new Vector3(2.8f, 2f, 1.45f));
        }

        private void BuildBasement()
        {
            var o = BasementOrigin;
            if (basementModel != null) basement = PlaceModel(basementModel, "Basement", o, 0f);
            looseCables = Part(basement, "loose");
            routedCables = Part(basement, "run");
            blockRack = Part(basement, "rack");
            patchCords = Part(basement, "patched");
            RoomWalls("Basement", o, 4.6f, 3.4f, 2.75f);
            foreach (float side in new[] { -1f, 1f })
                Solid("Server cage", o + new Vector3(2f, 1.2f, side * 2.07f), new Vector3(.12f, 2.4f, 2.65f));
            Solid("Block rack", o + new Vector3(4.25f, 1.05f, 0f), new Vector3(.65f, 2.1f, 1.18f), blockRack);
        }

        private void UpdateBlocks()
        {
            if (Interior != 2) return;
            int index = blockEntered;
            bool working = orderActive && orderStory < 0 && orderId == BlockOrder + index;
            bool wired = !working && BlockWired(index);
            Show(blockRack, wired || working && missionStage >= 2);
            Show(routedCables, wired || working && missionStage >= 3);
            Show(looseCables, !(wired || working && missionStage >= 3));
            Show(patchCords, wired || working && missionStage >= 5);
        }

        private static void Show(Transform part, bool visible)
        {
            if (part && part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }

        // ---- doors ----
        private static Vector3 StreetSide(BlockSpot block) { return block.Door + new Vector3(-1.5f, .1f, 0f); }
        private static Vector3 LobbyExit { get { return LobbyOrigin + new Vector3(-1.9f, .05f, 0f); } }
        private static Vector3 LobbyToBasement { get { return LobbyOrigin + new Vector3(2f, .05f, -1.7f); } }
        private static Vector3 BasementExit { get { return BasementOrigin + new Vector3(-3.1f, .05f, 0f); } }

        private bool AtDoor(Vector3 spot, float reach = 1.5f) { return FlatDistance(player.transform.position, spot) < reach; }

        // What the hand button does at a door; null when no door is in reach.
        private string DoorPrompt()
        {
            if (driving || operating || onLadder) return null;
            int inside = Interior;
            if (inside == 0)
            {
                foreach (var block in Blocks)
                    if (AtDoor(StreetSide(block), 1.8f)) return "Wejdź do klatki – " + block.Name;
                return null;
            }
            if (inside == 1) return AtDoor(LobbyExit) ? "Wyjdź z bloku" : AtDoor(LobbyToBasement) ? "Zejdź do piwnicy" : null;
            return AtDoor(BasementExit) ? "Wróć na klatkę" : null;
        }

        private void UseDoor()
        {
            int inside = Interior;
            if (inside == 0)
            {
                for (int i = 0; i < Blocks.Length; i++)
                    if (AtDoor(StreetSide(Blocks[i]), 1.8f)) { blockEntered = i; MovePlayer(LobbyExit, 90f); return; }
            }
            else if (inside == 1)
            {
                if (AtDoor(LobbyExit)) MovePlayer(StreetSide(Blocks[blockEntered]), -90f);
                else MovePlayer(BasementExit, 90f);
            }
            else MovePlayer(LobbyToBasement, -90f);
        }

        private void MovePlayer(Vector3 to, float facing)
        {
            player.enabled = false;
            player.transform.position = to;
            player.transform.rotation = Quaternion.Euler(0, facing, 0);
            player.enabled = true;
            yaw = facing; pitch = 8f;
            PlaySound(clickClip);
            UpdateBlocks();
        }

        // Which door leads towards a target that is in a different place from the player.
        private bool DoorTowards(Vector3 target, out Vector3 door)
        {
            int from = Interior, to = target.x < InteriorEdge ? 0 : 2;
            door = target;
            if (from == to) return false;
            if (from == 0)
            {
                // The block of the current job, or else the nearest one.
                int index = orderActive && orderStory < 0 && orderId >= BlockOrder ? orderId - BlockOrder : blockEntered;
                door = StreetSide(Blocks[Mathf.Clamp(index, 0, Blocks.Length - 1)]);
            }
            else if (from == 1) door = to == 0 ? LobbyExit : LobbyToBasement;
            else door = BasementExit;
            return true;
        }
    }
}
