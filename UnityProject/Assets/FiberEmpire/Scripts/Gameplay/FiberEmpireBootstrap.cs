using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace FiberEmpire.Gameplay
{
    public sealed partial class FiberEmpireBootstrap : MonoBehaviour
    {
        private readonly List<Material> mats = new List<Material>();
        private readonly List<GltfImport> gltfImports = new List<GltfImport>();
        private Material runtimeTemplate;
        private GameObject workerModel, pineModel, autumnTreeModel, streetlightModel, serviceTruckModel, ftthCabinetModel, telecomTowerModel;
        private CharacterController player;
        private Transform cam;
        private Animation workerAnimation;
        private float yaw, pitch = 8f;
        private int money = 25000, subscribers = 128, jobs, missionStage;
        private bool started;
        private bool showSettings;
        private string notice = "Witaj w FiberNet — odbierz pierwsze zlecenie.";
        private float noticeUntil;
        private Canvas uiCanvas;
        private Font uiFont;
        private GameObject menuRoot, gameHud;
        private Text missionText, balanceText, subscriberText, noticeText;
        private Button actionButton;
        private RectTransform leftStick;
        private VirtualJoystick movementJoystick;
        private bool cameraDragging;
        private Vector2 lastCameraPointer;
        private Material Mat(Color c, float metal = 0f, string shaderName = null)
        {
            // The material is a serialized Resources asset, so Unity keeps its shader in Android builds.
            if (runtimeTemplate == null)
                runtimeTemplate = Resources.Load<Material>("FiberEmpireRuntime");
            if (runtimeTemplate == null || runtimeTemplate.shader == null)
            {
                Debug.LogError("Fiber Empire: Resources/FiberEmpireRuntime.mat is missing or has no shader.");
                throw new System.InvalidOperationException("Fiber Empire runtime material is unavailable.");
            }
            var selectedShader = string.IsNullOrEmpty(shaderName) ? null : Shader.Find(shaderName);
            var m = selectedShader != null ? new Material(selectedShader) : new Material(runtimeTemplate);
            var tex = new Texture2D(96,96,TextureFormat.RGBA32,false);
            tex.wrapMode = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Bilinear;
            float seed = Mathf.Abs(c.r*173f+c.g*317f+c.b*521f);
            for(int y=0;y<96;y++) for(int x=0;x<96;x++)
            {
                float n=Mathf.PerlinNoise((x+seed)*.075f,(y+seed)*.075f);
                float grain=Mathf.PerlinNoise((x+seed)*.31f,(y+seed)*.31f);
                float shade=.82f+n*.22f+grain*.05f;
                tex.SetPixel(x,y,new Color(Mathf.Clamp01(c.r*shade),Mathf.Clamp01(c.g*shade),Mathf.Clamp01(c.b*shade),1));
            }
            tex.Apply(false,true);
            if(m.HasProperty("_MainTex")) m.SetTexture("_MainTex",tex);
            if(m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metal);
            if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",metal>.4f?.55f:.18f);
            if(m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 1.8f);
            mats.Add(m); return m;
        }
        private GameObject Make(PrimitiveType t,string n,Vector3 p,Vector3 s,Material m,Transform parent=null)
        {
            var g=GameObject.CreatePrimitive(t); g.name=n; g.transform.SetParent(parent,false);
            g.transform.position=p; g.transform.localScale=s;
            var r=g.GetComponent<Renderer>(); if(r) r.sharedMaterial=m; return g;
        }
        private Material grass, asphalt, plaster, roof, blue, metal, yellow, fiber, van, white, leaves, wood, glass;
        private async void Start()
        {
            Application.targetFrameRate=60; Screen.sleepTimeout=SleepTimeout.NeverSleep; Screen.orientation=ScreenOrientation.LandscapeLeft;
            grass=TexMat("grass",Color.white,Vector2.one);
            var ground=Resources.Load<Shader>("FiberEmpire/Shaders/Ground");
            if(ground!=null)grass.shader=ground; asphalt=TexMat("asphalt",Color.white,new Vector2(2,2),.18f);
            //new Color(.20f,.34f,.19f),0f,"FiberEmpire/Terrain"); asphalt=Mat(new Color(.12f,.14f,.16f),0f,"FiberEmpire/Asphalt");
            plaster=Mat(new Color(.78f,.69f,.56f)); roof=Mat(new Color(.48f,.18f,.14f));
            blue=Mat(new Color(.13f,.29f,.43f)); metal=Mat(new Color(.08f,.11f,.14f),.65f);
            yellow=Mat(new Color(.96f,.69f,.25f)); fiber=Mat(new Color(.10f,.43f,.78f),.3f,"FiberEmpire/OpticalCable");
            van=Mat(new Color(.13f,.18f,.22f)); white=Mat(new Color(.84f,.87f,.84f));
            leaves=Mat(new Color(.12f,.29f,.16f)); wood=Mat(new Color(.31f,.19f,.11f));
            glass=Mat(new Color(.07f,.15f,.20f,.35f),.25f,"FiberEmpire/Glass");
            LoadProgress();
            try
            {
                await LoadArtModelsAsync();
            }
            catch(Exception ex)
            {
                Debug.LogError("Fiber Empire: runtime GLB import failed: " + ex);
            }
            BuildWorld(); BuildPlayer(); BuildCamera(); BuildAudio(); BuildVillagers(); BuildUnityUI();
            Notify("Witaj w FiberNet — rozpocznij nową grę.",5);
            var shots = ShotFolder();
            if (shots != null) StartCoroutine(TakeShots(shots));
        }

        private async Task<GameObject> LoadArtModelAsync(string relativePath)
        {
            var uri = Application.streamingAssetsPath + "/Models/" + relativePath;
            var importer = new GltfImport();
            // Without mipmaps brick and roof tiles shimmer into noise at a distance.
            bool loaded = await importer.Load(uri, new ImportSettings { GenerateMipMaps = true, AnisotropicFilterLevel = 4 });
            if (!loaded)
            {
                importer.Dispose();
                Debug.LogError("Fiber Empire: glTFast could not load " + uri);
                return null;
            }

            var template = new GameObject("GLB template - " + relativePath);
            bool instantiated = await importer.InstantiateMainSceneAsync(template.transform);
            if (!instantiated)
            {
                Destroy(template);
                importer.Dispose();
                Debug.LogError("Fiber Empire: glTFast could not instantiate " + relativePath);
                return null;
            }

            // The technician renders correctly with its own materials.
            if (!relativePath.StartsWith("characters/")) UseBuildSafeMaterials(template);
            template.SetActive(false);
            gltfImports.Add(importer);
            Debug.Log("Fiber Empire: GLB loaded successfully: " + relativePath);
            return template;
        }

        private async Task LoadArtModelsAsync()
        {
            workerModel = await LoadArtModelAsync("characters/Worker.glb");
            personModels = new[]
            {
                await LoadArtModelAsync("people/PersonA.glb"),
                await LoadArtModelAsync("people/PersonB.glb"),
                await LoadArtModelAsync("people/PersonC.glb"),
                await LoadArtModelAsync("people/PersonD.glb")
            };
            houseModels = new[]
            {
                await LoadArtModelAsync("buildings/VillageA.glb"),
                await LoadArtModelAsync("buildings/VillageB.glb"),
                await LoadArtModelAsync("buildings/VillageC.glb")
            };
            for (int i = 0; i < houseModels.Length; i++) ShadeHouse(houseModels[i], "VillageA VillageB VillageC".Split(' ')[i]);
            pickupModel = await LoadArtModelAsync("vehicles/Pickup.glb");
            excavatorModel = await LoadArtModelAsync("vehicles/Excavator.glb");
            drillModel = await LoadArtModelAsync("vehicles/Drill.glb");
            drumModel = await LoadArtModelAsync("props/CableDrum.glb");
            trenchModel = await LoadArtModelAsync("props/Trench.glb");
            pineModel = await LoadArtModelAsync("nature/PineTree.glb");
            autumnTreeModel = await LoadArtModelAsync("nature/Tree_Autumn.glb");
            streetlightModel = await LoadArtModelAsync("props/Streetlight.glb");
            serviceTruckModel = await LoadArtModelAsync("vehicles/FiberVan.glb");
            ftthCabinetModel = await LoadArtModelAsync("props/FTTHCabinet.glb");
            hqModel = await LoadArtModelAsync("buildings/HQ.glb");
            serverModel = await LoadArtModelAsync("buildings/ServerRoom.glb");
            blockModel = await LoadArtModelAsync("buildings/Blok.glb");
            towerModel = await LoadArtModelAsync("buildings/Wiezowiec.glb");
            lobbyModel = await LoadArtModelAsync("buildings/Lobby.glb");
            basementModel = await LoadArtModelAsync("buildings/Basement.glb");
            ShadeHouse(blockModel, "Blok");
            ShadeHouse(towerModel, "Wiezowiec");
            ApplyBake(lobbyModel, "Lobby");
            ApplyBake(basementModel, "Basement");
            ShadeHouse(ftthCabinetModel, "FTTHCabinet"); ShadeHouse(hqModel, "HQ"); ShadeHouse(serverModel, "ServerRoom");
            telecomTowerModel = await LoadArtModelAsync("infrastructure/TelecomTower.glb");
            Debug.Log($"Fiber Empire runtime GLB status: worker={workerModel != null}, houses={houseModels != null}, pine={pineModel != null}, autumn={autumnTreeModel != null}, truck={serviceTruckModel != null}, cabinet={ftthCabinetModel != null}, tower={telecomTowerModel != null}, pole={streetlightModel != null}");
        }

        private GameObject SpawnImportedModel(GameObject prefab, string objectName, Vector3 position, Vector3 targetSize, Transform parent = null)
        {
            if (prefab == null) return null;
            var instance = Instantiate(prefab, position, Quaternion.identity, parent);
            instance.name = objectName;
            instance.SetActive(true);
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) { Destroy(instance); return null; }
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            var size = bounds.size;
            if (size.x < .001f || size.y < .001f || size.z < .001f) { Destroy(instance); return null; }
            // Characters must be sized by their standing height, not their T-pose arm span.
            // A human rig imported in T-pose can be almost twice as wide as it is tall;
            // fitting that width into targetSize.x shrinks the entire technician to half height.
            bool isCharacter = objectName.IndexOf("worker", StringComparison.OrdinalIgnoreCase) >= 0
                || objectName.IndexOf("technician", StringComparison.OrdinalIgnoreCase) >= 0;
            float uniformScale = isCharacter
                ? targetSize.y / size.y
                : Mathf.Min(targetSize.x / size.x, targetSize.y / size.y, targetSize.z / size.z);
            instance.transform.localScale *= uniformScale;
            renderers = instance.GetComponentsInChildren<Renderer>(true);
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            instance.transform.position += new Vector3(position.x - bounds.center.x, position.y - bounds.min.y, position.z - bounds.center.z);

            // Imported foliage and architecture must not inherit the extreme black,
            // razor-edged shadow artifacts visible on mobile in the previous build.
            bool foliage = objectName.IndexOf("tree", StringComparison.OrdinalIgnoreCase) >= 0;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = !foliage;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
            }
            Debug.Log($"Fiber Empire model validation: {objectName}, renderers={renderers.Length}, sourceBounds={size}, finalBounds={bounds.size}, uniformScale={uniformScale:F3}, heightFit={isCharacter}");
            return instance;
        }

        private void BuildWorld()
        {
            SetUpAtmosphere();
            BuildTerrain();
            House(new Vector3(-10.5f,0,3), 90f);
            House(new Vector3(11.8f,0,13), -90f);
            BuildRoad();
            House(new Vector3(-16,0,15), 90f);
            House(new Vector3(16,0,31), -90f);
            House(new Vector3(-17,0,58), 90f);
            House(new Vector3(17,0,82), -90f);
            House(new Vector3(30,0,106), -90f);
            for(int z=-28;z<125;z+=13){Tree(new Vector3(-8.6f,0,z));if(z+5<-14||z+5>22)Tree(new Vector3(9.4f,0,z+5));}
            for(int z=2;z<=102;z+=20) Pole(new Vector3(-6.2f,0,z));
            Cabinet(new Vector3(6.2f,0,17)); Cabinet(new Vector3(6.2f,0,57));
            House(new Vector3(30,0,17), -90f, 1.3f); Van(VanStart,VanStartYaw); Van(new Vector3(22,0,42),90);
            TelecomTower(new Vector3(53,0,78)); BuildFiberLines();
            BuildFarVillage();
            BuildRegion();
            BuildHeadquarters();
            BuildHqLevels();
            BuildServerRoom();
            BuildEstate();
            BuildMachines();
            BuildScenery();
        }
        private void BuildTerrain()
        {
            // A continuous rolling terrain mesh covering the whole region.
            const int cellsX = 160, cellsZ = 140;
            const float step = 4f;
            var mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var vertices = new Vector3[(cellsX + 1) * (cellsZ + 1)];
            var uv = new Vector2[vertices.Length];
            int[] triangles = new int[cellsX * cellsZ * 6];
            for (int z = 0; z <= cellsZ; z++)
            for (int x = 0; x <= cellsX; x++)
            {
                float wx = (x - cellsX * .5f) * step;
                float wz = (z - cellsZ * .5f) * step + 160f;
                int index = z * (cellsX + 1) + x;
                vertices[index] = new Vector3(wx, GroundHeight(wx, wz), wz);
                uv[index] = new Vector2(wx / 4.5f, wz / 4.5f);
                if (x < cellsX && z < cellsZ)
                {
                    int t = (z * cellsX + x) * 6;
                    triangles[t] = index; triangles[t + 1] = index + cellsX + 1; triangles[t + 2] = index + 1;
                    triangles[t + 3] = index + 1; triangles[t + 4] = index + cellsX + 1; triangles[t + 5] = index + cellsX + 2;
                }
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var terrain = new GameObject("Rolling Polish countryside terrain");
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = grass;
            terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private void BuildRoad()
        {
            roadSurface = TexMat("road", Color.white, Vector2.one, .16f);
            var main = new List<Vector3>();
            for (float z = MainRoadStart; z <= MainRoadEnd + .1f; z += 9f) main.Add(new Vector3(RoadBend(z), .015f, z));
            RoadStrip("Main village asphalt road", main, new Vector3(RoadHalfWidth, 0, 0));
            var cross = new List<Vector3>();
            for (float x = -CrossRoadHalf; x <= CrossRoadHalf + .1f; x += 10f) cross.Add(new Vector3(x, .022f, CrossRoadZ(x)));
            RoadStrip("East-west asphalt road", cross, new Vector3(0, 0, -RoadHalfWidth));
            // Plain asphalt over the crossing so the lane markings do not run through each other.
            float cz = CrossRoadZ(0f);
            for (int i = 0; i < 2; i++) cz = CrossRoadZ(RoadBend(cz));
            Make(PrimitiveType.Cube, "Crossroads", new Vector3(RoadBend(cz), .025f, cz), new Vector3(8.4f, .012f, 7.9f), asphalt);
            for (int side = -1; side <= 1; side += 2)
                for (int z = -40; z < 140; z += 18)
                    Make(PrimitiveType.Cube, "Roadside reflector", new Vector3(RoadBend(z) + side * 4.55f, .25f, z), new Vector3(.12f, .5f, .12f), white);
        }

        private Material roadSurface;

        // across points from the centre line to one edge; it decides which way the faces wind.
        private void RoadStrip(string name, List<Vector3> centre, Vector3 across)
        {
            var road = new GameObject(name);
            var mesh = new Mesh();
            var vertices = new Vector3[centre.Count * 2]; var uv = new Vector2[vertices.Length];
            var triangles = new int[(centre.Count - 1) * 6];
            float along = 0f;
            for (int i = 0; i < centre.Count; i++)
            {
                vertices[i * 2] = centre[i] - across; vertices[i * 2 + 1] = centre[i] + across;
                uv[i * 2] = new Vector2(0, along / 8.2f); uv[i * 2 + 1] = new Vector2(1, along / 8.2f);
                if (i + 1 < centre.Count) along += Vector3.Distance(centre[i], centre[i + 1]);
            }
            int t = 0;
            for (int i = 0; i + 1 < centre.Count; i++)
            {
                int a = i * 2;
                triangles[t++] = a; triangles[t++] = a + 2; triangles[t++] = a + 1;
                triangles[t++] = a + 1; triangles[t++] = a + 2; triangles[t++] = a + 3;
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles; mesh.RecalculateNormals();
            road.AddComponent<MeshFilter>().sharedMesh = mesh; road.AddComponent<MeshRenderer>().sharedMaterial = roadSurface;
        }
        private void BuildFiberLines()
        {
            // Sagging aerial fiber spans along the roadside poles.
            for(int z=2;z<103;z+=20)
            {
                var cableObject=new GameObject("Aerial fiber optic cable");
                var cable=cableObject.AddComponent<LineRenderer>();
                cable.positionCount=9; cable.useWorldSpace=true;
                cable.startWidth=.045f; cable.endWidth=.035f;
                cable.numCapVertices=3; cable.numCornerVertices=2;
                cable.sharedMaterial=fiber;
                for(int i=0;i<9;i++)
                {
                    float t=i/8f;
                    float x=-6.2f;
                    float y=9.4f-Mathf.Sin(t*Mathf.PI)*.72f;
                    cable.SetPosition(i,new Vector3(x,y,z+t*20f));
                }
            }
        }
        private GameObject PlaceModel(GameObject prefab, string objectName, Vector3 position, float yawDegrees, float scale = 1f)
        {
            if (prefab == null) { Debug.LogError("Fiber Empire: model missing for " + objectName); return null; }
            var instance = Instantiate(prefab, position, Quaternion.Euler(0, yawDegrees, 0));
            instance.name = objectName;
            instance.transform.localScale = Vector3.one * scale;
            instance.SetActive(true);
            return instance;
        }
        private static void Block(Transform owner, Vector3 centre, Vector3 size)
        {
            var box = new GameObject("Collision").AddComponent<BoxCollider>();
            box.transform.SetParent(owner, false);
            box.transform.localPosition = centre;
            box.size = size;
        }
        private void House(Vector3 p, float yaw, float scale = 1f)
        {
            // Front door faces the street.
            if (scale == 1f) plots.Add(new HousePlot { At = p, Yaw = yaw });
            houseAreas.Add(new Rect(p.x - 4.6f * scale, p.z - 5f * scale, 9.2f * scale, 10f * scale));
            int variant = houseAreas.Count % 3;
            var house = PlaceModel(houseModels != null ? houseModels[variant] : null, "Village house", p, yaw, scale);
            if (house) Block(house.transform, new Vector3(0, 3f, 0), new Vector3(8.4f, 6f, 7f));
        }
        private void Tree(Vector3 p)
        {
            var treePrefab = (Mathf.Abs(p.z) % 2f < 1f && autumnTreeModel != null) ? autumnTreeModel : pineModel;
            if (SpawnImportedModel(treePrefab, "Detailed village tree", p, new Vector3(5.2f, 8.5f, 5.2f)) != null) return;
            Debug.LogError("Fiber Empire: tree GLB is unavailable; refusing to replace it with spheres.");
        }
        private void Pole(Vector3 p)
        {
            Block(new GameObject("Streetlight footing").transform, p + Vector3.up * 2f, new Vector3(.4f, 4f, .4f));
            if (SpawnImportedModel(streetlightModel, "Detailed roadside telecom pole", p,
                new Vector3(1.05f, 10.2f, 1.05f)) == null)
                Debug.LogError("Fiber Empire: Streetlight GLB missing; pole omitted instead of spawning primitives.");
        }
        private void Cabinet(Vector3 p)
        {
            if (ftthCabinetModel == null) { BuildCabinet(p); return; }
            // The door faces the side the technician stands on.
            var cabinet = PlaceModel(ftthCabinetModel, "FTTH cabinet", p, -90f);
            Block(cabinet.transform, new Vector3(0, .75f, 0), new Vector3(1.34f, 1.5f, .56f));
            var door = Part(cabinet, "door");
            if (door) { cabinetDoors.Add(door); cabinetSpots.Add(p); doorAngles.Add(0f); doorRests.Add(door.localRotation); }
        }
        private GameObject pickupModel, excavatorModel, drillModel;
        private void Van(Vector3 p, float rot)
        {
            var van = PlaceModel(serviceTruckModel, "FiberNet service van", p, rot);
            if (!van) return;
            Block(van.transform, new Vector3(0, 1.3f, 0), new Vector3(2.2f, 2.4f, 5.4f));
            if (!driveVan) driveVan = van.transform;
        }
        private void TelecomTower(Vector3 p)
        {
            if (SpawnImportedModel(telecomTowerModel, "Realistic lattice telecom tower", p,
                new Vector3(7.4f, 24f, 7.5f)) == null)
                BuildTower(p);
        }
        private void BuildPlayer()
        {
            var go=new GameObject("FiberNet field technician");go.transform.position=SpawnPoint;
            player=go.AddComponent<CharacterController>();
            player.height=1.9f; player.radius=.34f; player.center=new Vector3(0,.95f,0);
            if (workerModel != null)
            {
                // The technician GLB is authored in metres with its origin at the feet,
                // so it is placed as-is instead of being refitted to renderer bounds.
                var model = Instantiate(workerModel, go.transform);
                model.name = "Worker 3D model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.SetActive(true);
                foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    skin.updateWhenOffscreen = true;
                workerAnimation = model.GetComponentInChildren<Animation>(true);
                if (workerAnimation != null)
                {
                    foreach (AnimationState state in workerAnimation) state.wrapMode = WrapMode.Loop;
                    workerAnimation.Play("Idle");
                }
                return;
            }
            Debug.LogError("Fiber Empire: worker model did not load. No capsule/block substitute will be spawned.");
            // Keep the controller operational even if the visual asset fails to load.
            player.enabled = true;
            /* var root=go.transform;
            Make(PrimitiveType.Capsule,"Technician work trousers",root.position+Vector3.up*.48f,new Vector3(.62f,.55f,.42f),van,root);
            Make(PrimitiveType.Capsule,"Technician jacket",root.position+Vector3.up*1.12f,new Vector3(.72f,.66f,.48f),blue,root);
            Make(PrimitiveType.Cube,"Reflective safety vest",root.position+new Vector3(0,1.18f,-.245f),new Vector3(.62f,.48f,.035f),yellow,root);
            Make(PrimitiveType.Sphere,"Technician head",root.position+Vector3.up*1.78f,new Vector3(.40f,.44f,.38f),white,root);
            Make(PrimitiveType.Cylinder,"Safety helmet shell",root.position+Vector3.up*2.02f,new Vector3(.52f,.14f,.52f),yellow,root);
            Make(PrimitiveType.Cube,"Helmet brim",root.position+Vector3.up*1.98f,new Vector3(.62f,.045f,.58f),yellow,root);
            Make(PrimitiveType.Cube,"Tool belt",root.position+Vector3.up*.78f,new Vector3(.72f,.13f,.46f),metal,root);
            Make(PrimitiveType.Cube,"Technician tool backpack",root.position+new Vector3(0,1.12f,.29f),new Vector3(.48f,.62f,.22f),van,root);
            for(int side=-1;side<=1;side+=2)
            {
                var arm=Make(PrimitiveType.Capsule,"Technician sleeve",root.position+new Vector3(side*.48f,1.14f,0),new Vector3(.22f,.48f,.22f),blue,root);arm.transform.rotation=Quaternion.Euler(0,0,side*12f);
                Make(PrimitiveType.Sphere,"Work glove",root.position+new Vector3(side*.51f,.82f,0),new Vector3(.19f,.17f,.18f),metal,root);
                Make(PrimitiveType.Cube,"Work boot",root.position+new Vector3(side*.19f,.12f,-.06f),new Vector3(.25f,.22f,.38f),metal,root);
            } */
        }
        private void AnimateWorker(float speed)
        {
            if (workerAnimation == null) return;
            // Clip ground speeds: Walk 1.4 m/s, Run 3.07 m/s. Match playback to the
            // controller speed (4.2 m/s at full stick) so the feet do not slide.
            string clip = speed < .15f ? "Idle" : speed < 2.2f ? "Walk" : "Run";
            var state = workerAnimation[clip];
            if (state == null) return;
            state.speed = clip == "Idle" ? 1f : speed / (clip == "Walk" ? 1.4f : 3.07f);
            workerAnimation.CrossFade(clip, .2f);
        }
        private void BuildCamera()
        {
            // Reconfigure every scene camera: some Android builds retained the serialized
            // placeholder camera settings instead of the runtime camera selected by Camera.main.
            var cameras=FindObjectsByType<Camera>(FindObjectsSortMode.None);
            Camera c=null;
            foreach(var candidate in cameras)
            {
                if(!candidate) continue;
                candidate.enabled=true;
                candidate.gameObject.SetActive(true);
                candidate.cullingMask=~0;
                candidate.targetTexture=null;
                candidate.rect=new Rect(0,0,1,1);
                candidate.nearClipPlane=.05f;
                candidate.farClipPlane=750f;
                candidate.fieldOfView=55f;
                candidate.clearFlags=CameraClearFlags.Skybox;
                candidate.backgroundColor=new Color(.48f,.62f,.72f,1f);
                if(candidate.CompareTag("MainCamera")) c=candidate;
            }
            if(!c)
            {
                var g=new GameObject("Fiber Empire Runtime Camera");
                g.tag="MainCamera"; c=g.AddComponent<Camera>();
                c.cullingMask=~0; c.nearClipPlane=.05f; c.farClipPlane=750f;
                c.fieldOfView=55f; c.clearFlags=CameraClearFlags.Skybox;
                c.backgroundColor=new Color(.48f,.62f,.72f,1f);
            }
            cam=c.transform;
            FollowCamera();
        }
        private void FollowCamera()
        {
            if(!cam||!player)return;
            if(!started)
            {
                cam.position=new Vector3(18f,13f,-16f);
                cam.rotation=Quaternion.LookRotation(new Vector3(2f,2.2f,30f)-cam.position);
                return;
            }
            var target=player.transform.position+Vector3.up*1.5f;
            var rot=Quaternion.Euler(pitch,yaw,0);
            int inside=Interior;
            cam.position=target+rot*(inside>0?new Vector3(.3f,.35f,-2.7f):farCamera?new Vector3(0f,1.4f,-9f):new Vector3(.6f,.18f,-3.3f));
            var feet=player.transform.position;
            bool indoors=Mathf.Abs(feet.x-HqCentre.x)<4.5f&&Mathf.Abs(feet.z-HqCentre.z)<6f||serverBuilt&&Mathf.Abs(feet.x-ServerCentre.x)<4f&&Mathf.Abs(feet.z-ServerCentre.z)<4f;
            RaycastHit wallHit;
            if((indoors||inside>0)&&Physics.Linecast(target,cam.position,out wallHit))cam.position=Vector3.Lerp(target,wallHit.point,.85f);
            if(indoors)cam.position=new Vector3(cam.position.x,Mathf.Min(cam.position.y,3.3f),cam.position.z);
            if(inside>0)cam.position=new Vector3(cam.position.x,Mathf.Min(cam.position.y,LobbyOrigin.y+2.5f),cam.position.z);
            cam.rotation=Quaternion.Euler(farCamera&&inside==0?pitch+4f:pitch,yaw,0);
        }
        private void Update()
        {
            if(!player || !started)return;
            UpdateAudio();
            if(Interior==0) UpdateGrass();
            UpdateBlocks();
            UpdatePeople();
            UpdateWorld();
            float h=0f,v=0f;
            // The joystick is read on both input backends: this project builds with the classic one.
            if (movementJoystick != null)
            {
                h = movementJoystick.Value.x;
                v = movementJoystick.Value.y;
            }
#if ENABLE_INPUT_SYSTEM
            var screen = Touchscreen.current;
            if (screen != null)
            {
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed) continue;
                    HandleTouch(touch.startPosition.ReadValue(), touch.position.ReadValue(), touch.delta.ReadValue(), ref h, ref v);
                }
            }
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed || keyboard.dKey.isPressed))
            {
                h = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                v = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            }
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                HandleTouch(touch.rawPosition, touch.position, touch.deltaPosition, ref h, ref v);
            }
            float keyX = Input.GetAxisRaw("Horizontal"), keyY = Input.GetAxisRaw("Vertical");
            if (keyX != 0f || keyY != 0f) { h = keyX; v = keyY; }
#endif
            if(DialogOpen || Working){h=0f;v=0f;}
            UpdateMinigame();
            UpdateLocation();
            UpdateEconomy();
            if(operating)
            {
                UpdateExcavator(h, v);
                UpdateMission();
                FollowExcavator();
                RefreshUnityUI();
                return;
            }
            if(driving)
            {
                UpdateDriving(h, v);
                UpdateMission();
                FollowVan();
                RefreshUnityUI();
                return;
            }
            var move=Quaternion.Euler(0,yaw,0)*new Vector3(h,0,v);
            if(move.sqrMagnitude>1) move.Normalize();
            if(player.enabled && !onLadder)
            {
                player.Move((move*(running?6.5f:4.2f)+Vector3.down*2f)*Time.deltaTime);
                if(move.sqrMagnitude>.02f) player.transform.rotation=Quaternion.Slerp(player.transform.rotation,Quaternion.LookRotation(move),Time.deltaTime*10);
            }
            if (onLadder) UpdateClimb();
            else AnimateWorker(player.enabled ? move.magnitude * (running ? 6.5f : 4.2f) : 0f);
            UpdateMission();
            FollowCamera();
            RefreshUnityUI();
        }
        private void HandleTouch(Vector2 start, Vector2 position, Vector2 delta, ref float h, ref float v)
        {
            var center = new Vector2(Screen.width * JoystickX / DesignWidth, Screen.height * (1f - JoystickY / DesignHeight));
            var radius = Screen.height * 82f / DesignHeight;
            if (Vector2.Distance(start, center) < radius * 1.8f)
            {
                var axis = Vector2.ClampMagnitude((position - center) / Mathf.Max(1f, radius), 1f);
                h = axis.x;
                v = axis.y;
            }
            else if (!OverHud(start))
            {
                yaw += delta.x * 0.18f;
                pitch = Mathf.Clamp(pitch - delta.y * 0.10f, -6f, 32f);
            }
        }
        private void Notify(string text,float seconds=3){notice=text;noticeUntil=Time.time+seconds;}
        private void BuildUnityUI()
        {
            var canvasGo=new GameObject("Fiber Empire Unity UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            uiCanvas=canvasGo.GetComponent<Canvas>();uiCanvas.renderMode=RenderMode.ScreenSpaceOverlay;uiCanvas.sortingOrder=100;
            var scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            uiFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(FindAnyObjectByType<EventSystem>()==null)
            {
                var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
                eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
            }
            BuildMainMenu(canvasGo.transform);
            BuildHud(canvasGo.transform);
        }
        private Sprite CreateCircleSprite(int size)
        {
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size*size];
            float center = (size-1)*.5f;
            float radius = size*.47f;
            for(int y=0;y<size;y++) for(int x=0;x<size;x++)
            {
                float distance = Vector2.Distance(new Vector2(x,y),new Vector2(center,center));
                float alpha = Mathf.Clamp01(radius + 1f - distance);
                pixels[y*size+x] = new Color(1f,1f,1f,alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),size);
        }

        private GameObject Panel(string name,Transform parent,Color color,Vector2 anchorMin,Vector2 anchorMax,Vector2 offsetMin,Vector2 offsetMax)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=anchorMin;rt.anchorMax=anchorMax;rt.offsetMin=offsetMin;rt.offsetMax=offsetMax;
            go.GetComponent<Image>().color=color;return go;
        }
        private Text Label(Transform parent,string value,int size,FontStyle style,TextAnchor alignment,Vector2 min,Vector2 max)
        {
            var go=new GameObject("Text - "+value,typeof(RectTransform),typeof(CanvasRenderer),typeof(Text));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=Vector2.zero;rt.offsetMax=Vector2.zero;
            var t=go.GetComponent<Text>();t.font=uiFont;t.text=value;t.fontSize=size;t.fontStyle=style;t.alignment=alignment;t.color=Color.white;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
        }
        private Button MakeMenuButton(Transform parent,string caption,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action)
        {
            var go=new GameObject("Button - "+caption,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));go.transform.SetParent(parent,false);
            var rt=go.GetComponent<RectTransform>();rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=Vector2.zero;rt.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>();image.color=new Color(.035f,.12f,.19f,.96f);
            var button=go.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            var colors=button.colors;colors.normalColor=new Color(.035f,.12f,.19f);colors.highlightedColor=new Color(.08f,.28f,.4f);colors.pressedColor=new Color(.02f,.4f,.62f);button.colors=colors;
            Label(go.transform,caption,20,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(.03f,.05f),new Vector2(.97f,.95f));return button;
        }
        private void RefreshUnityUI()
        {
            if(!gameHud||!started)return;
            RefreshHud();
        }
        private void LoadProgress()
        {
            money=PlayerPrefs.GetInt("fe_money",25000);
            subscribers=PlayerPrefs.GetInt("fe_subscribers",128);
            jobs=PlayerPrefs.GetInt("fe_jobs",0);
            missionStage=PlayerPrefs.GetInt("fe_mission_stage",0);
            xp=PlayerPrefs.GetInt("fe_xp",jobs*100);
            staff=PlayerPrefs.GetInt("fe_staff",0);
            vanLevel=PlayerPrefs.GetInt("fe_van",0);
            oltLevel=PlayerPrefs.GetInt("fe_olt",0);
            // Saves from before the headquarters: between jobs means "report to the office".
            orderActive=PlayerPrefs.GetInt("fe_order",jobs==0||missionStage>0?1:0)==1;
            orderId=PlayerPrefs.GetInt("fe_order_id",0);
            story=PlayerPrefs.GetInt("fe_story",jobs>0?1:0);
            orderStory=PlayerPrefs.GetInt("fe_order_story",jobs==0?0:-1);
            serverBuilt=PlayerPrefs.GetInt("fe_server",0)==1;
            blocksWired=PlayerPrefs.GetInt("fe_blocks",0);
            // Older saves had a different job order: send them to the office for the next one.
            if(jobs>0&&!PlayerPrefs.HasKey("fe_story")){orderActive=false;orderStory=-1;missionStage=0;}
            owned=PlayerPrefs.GetInt("fe_owned",0);
            carChoice=PlayerPrefs.GetInt("fe_car",0);
            hqLevel=PlayerPrefs.GetInt("fe_hq",1);
        }
        private void SaveProgress()
        {
            PlayerPrefs.SetInt("fe_money",money);
            PlayerPrefs.SetInt("fe_subscribers",subscribers);
            PlayerPrefs.SetInt("fe_jobs",jobs);
            PlayerPrefs.SetInt("fe_mission_stage",missionStage);
            PlayerPrefs.SetInt("fe_xp",xp);
            PlayerPrefs.SetInt("fe_staff",staff);
            PlayerPrefs.SetInt("fe_van",vanLevel);
            PlayerPrefs.SetInt("fe_olt",oltLevel);
            PlayerPrefs.SetInt("fe_order",orderActive?1:0);
            PlayerPrefs.SetInt("fe_order_id",orderId);
            PlayerPrefs.SetInt("fe_story",story);
            PlayerPrefs.SetInt("fe_order_story",orderStory);
            PlayerPrefs.SetInt("fe_server",serverBuilt?1:0);
            PlayerPrefs.SetInt("fe_blocks",blocksWired);
            PlayerPrefs.SetInt("fe_owned",owned);
            PlayerPrefs.SetInt("fe_car",carChoice);
            PlayerPrefs.SetInt("fe_hq",hqLevel);
            PlayerPrefs.Save();
        }
        private void OnDestroy()
        {
            foreach(var m in mats) if(m) Destroy(m);
            if(mapTexture) mapTexture.Release();
            foreach(var importer in gltfImports) if(importer != null) importer.Dispose();
        }
    }

    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private RectTransform area;
        private RectTransform knob;
        private Canvas canvas;
        private float radius = 72f;
        public Vector2 Value { get; private set; }

        public void Initialize(RectTransform joystickArea, RectTransform thumb)
        {
            area = joystickArea;
            knob = thumb;
            canvas = GetComponentInParent<Canvas>();
        }

        public void OnPointerDown(PointerEventData eventData) { OnDrag(eventData); }
        public void OnDrag(PointerEventData eventData)
        {
            if (area == null || knob == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position,
                canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null, out local)) return;
            radius = Mathf.Min(area.rect.width, area.rect.height) * 0.32f;
            Vector2 clamped = Vector2.ClampMagnitude(local, radius);
            Value = clamped / Mathf.Max(1f, radius);
            knob.anchoredPosition = clamped;
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            Value = Vector2.zero;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
        }
    }
}