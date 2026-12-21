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
    public sealed class FiberEmpireBootstrap : MonoBehaviour
    {
        private readonly List<Material> mats = new List<Material>();
        private readonly List<GltfImport> gltfImports = new List<GltfImport>();
        private Material runtimeTemplate;
        private GameObject workerModel, houseOneModel, houseTwoModel, pineModel, autumnTreeModel, streetlightModel, serviceTruckModel, ftthCabinetModel, telecomTowerModel;
        private CharacterController player;
        private Transform cam;
        private float yaw, pitch = 14f;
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
            grass=Mat(new Color(.20f,.34f,.19f),0f,"FiberEmpire/Terrain"); asphalt=Mat(new Color(.12f,.14f,.16f),0f,"FiberEmpire/Asphalt");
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
            BuildWorld(); BuildPlayer(); BuildCamera(); BuildUnityUI();
            Notify("Witaj w FiberNet — rozpocznij nową grę.",5);
        }

        private async Task<GameObject> LoadArtModelAsync(string relativePath)
        {
            var uri = Application.streamingAssetsPath + "/Models/" + relativePath;
            var importer = new GltfImport();
            bool loaded = await importer.Load(uri);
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

            template.SetActive(false);
            gltfImports.Add(importer);
            Debug.Log("Fiber Empire: GLB loaded successfully: " + relativePath);
            return template;
        }

        private async Task LoadArtModelsAsync()
        {
            workerModel = await LoadArtModelAsync("characters/Worker.glb");
            houseOneModel = await LoadArtModelAsync("buildings/House1.glb");
            houseTwoModel = await LoadArtModelAsync("buildings/House2.glb");
            pineModel = await LoadArtModelAsync("nature/PineTree.glb");
            autumnTreeModel = await LoadArtModelAsync("nature/Tree_Autumn.glb");
            streetlightModel = await LoadArtModelAsync("props/Streetlight.glb");
            serviceTruckModel = await LoadArtModelAsync("vehicles/ServiceTruck.glb");
            ftthCabinetModel = await LoadArtModelAsync("props/FTTHCabinet.glb");
            telecomTowerModel = await LoadArtModelAsync("infrastructure/TelecomTower.glb");
            Debug.Log($"Fiber Empire runtime GLB status: worker={workerModel != null}, house1={houseOneModel != null}, house2={houseTwoModel != null}, pine={pineModel != null}, autumn={autumnTreeModel != null}, truck={serviceTruckModel != null}, cabinet={ftthCabinetModel != null}, tower={telecomTowerModel != null}, pole={streetlightModel != null}");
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
            // Preserve the authored proportions of every imported mesh. Never stretch a model independently on X/Y/Z.
            float uniformScale = Mathf.Min(targetSize.x / size.x, targetSize.y / size.y, targetSize.z / size.z);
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
                renderer.shadowCastingMode = foliage
                    ? UnityEngine.Rendering.ShadowCastingMode.Off
                    : UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
                foreach (var material in renderer.materials)
                {
                    if (material == null) continue;
                    // Preserve authored albedo maps; remove accidental dark/brown vertex tint.
                    if (material.HasProperty("_Color"))
                    {
                        var tint = material.color;
                        tint.r = Mathf.Max(tint.r, .82f);
                        tint.g = Mathf.Max(tint.g, .82f);
                        tint.b = Mathf.Max(tint.b, .82f);
                        material.color = tint;
                    }
                    if (material.HasProperty("_BaseColor"))
                    {
                        var tint = material.GetColor("_BaseColor");
                        tint.r = Mathf.Max(tint.r, .82f);
                        tint.g = Mathf.Max(tint.g, .82f);
                        tint.b = Mathf.Max(tint.b, .82f);
                        material.SetColor("_BaseColor", tint);
                    }
                }
            }
            Debug.Log($"Fiber Empire model validation: {objectName}, renderers={renderers.Length}, bounds={bounds.size}, uniformScale={uniformScale:F3}");
            return instance;
        }

        private void BuildWorld()
        {
            // Neutral late-afternoon daylight: no orange/brown cast and no crushed black shadows.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.78f,.82f,.86f);
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.reflectionIntensity = .55f;
            RenderSettings.fog = false; RenderSettings.fogColor = new Color(.70f,.78f,.84f);
            RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 95; RenderSettings.fogEndDistance = 260;
            BuildTerrain();
            House(new Vector3(-9,0,3),new Vector3(8,4.5f,7),plaster);
            House(new Vector3(10,0,12),new Vector3(9,4.8f,8),white);
            Van(new Vector3(-1,0,-1),180);
            BuildRoad();
            House(new Vector3(-16,0,14),new Vector3(11,5.5f,10),plaster);
            House(new Vector3(16,0,31),new Vector3(12,5.8f,11),white);
            House(new Vector3(-19,0,58),new Vector3(13,5.8f,11),plaster);
            House(new Vector3(18,0,82),new Vector3(11,5.4f,10),white);
            House(new Vector3(39,0,106),new Vector3(13,5.7f,11),plaster);
            for(int z=-28;z<125;z+=13){Tree(new Vector3(-8.2f,0,z));Tree(new Vector3(8.4f,0,z+5));}
            for(int z=2;z<=102;z+=20) Pole(new Vector3(-6.2f,0,z));
            Cabinet(new Vector3(6.2f,0,17)); Cabinet(new Vector3(6.2f,0,57));
            Office(); Van(new Vector3(3.2f,0,1.8f),180); Van(new Vector3(22,0,42),90);
            TelecomTower(new Vector3(53,0,78)); BuildFiberLines();
            var sun = new GameObject("Fiber Empire sunset sun").AddComponent<Light>();
            sun.type=LightType.Directional; sun.color=new Color(1f,.96f,.88f); sun.intensity=1.15f; sun.shadowStrength=.28f; sun.enabled=true;
            sun.transform.rotation=Quaternion.Euler(28,-34,0); sun.shadows=LightShadows.None;
        }
        private void BuildTerrain()
        {
            // A continuous rolling terrain mesh replaces the giant flat cube.
            const int cells = 100;
            const float step = 2.8f;
            var mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var vertices = new Vector3[(cells + 1) * (cells + 1)];
            var uv = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            int[] triangles = new int[cells * cells * 6];
            for (int z = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++)
            {
                float wx = (x - cells * .5f) * step;
                float wz = (z - cells * .5f) * step + 35f;
                float broad = Mathf.PerlinNoise((wx + 310f) * .018f, (wz + 170f) * .018f);
                float detail = Mathf.PerlinNoise((wx + 80f) * .075f, (wz + 90f) * .075f);
                float roadDistance = Mathf.Abs(wx - Mathf.Sin(wz * .018f) * 2.1f);
                float height = (broad - .5f) * 2.1f + (detail - .5f) * .24f;
                height += Mathf.Clamp01((roadDistance - 7f) * .12f) * .24f;
                int index = z * (cells + 1) + x;
                vertices[index] = new Vector3(wx, height - .12f, wz);
                uv[index] = new Vector2(x / 8f, z / 8f);
                float variation = .88f + detail * .22f;
                colors[index] = new Color(variation, variation * (.96f + broad * .05f), variation * .82f, 1f);
                if (x < cells && z < cells)
                {
                    int t = (z * cells + x) * 6;
                    triangles[t] = index; triangles[t + 1] = index + cells + 1; triangles[t + 2] = index + 1;
                    triangles[t + 3] = index + 1; triangles[t + 4] = index + cells + 1; triangles[t + 5] = index + cells + 2;
                }
            }
            mesh.vertices = vertices; mesh.uv = uv; mesh.colors = colors; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var terrain = new GameObject("Rolling Polish countryside terrain");
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = grass;
            terrain.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private void BuildRoad()
        {
            var road = new GameObject("Main village asphalt road");
            var mesh = new Mesh();
            var vertices = new Vector3[42]; var uv = new Vector2[42]; var triangles = new int[120];
            for(int i=0;i<21;i++){float z=-45+i*9f;float bend=Mathf.Sin(z*.018f)*2.1f;vertices[i*2]=new Vector3(bend-4.1f,.015f,z);vertices[i*2+1]=new Vector3(bend+4.1f,.015f,z);uv[i*2]=new Vector2(0,i);uv[i*2+1]=new Vector2(1,i);}
            int t=0;for(int i=0;i<20;i++){int a=i*2;triangles[t++]=a;triangles[t++]=a+2;triangles[t++]=a+1;triangles[t++]=a+1;triangles[t++]=a+2;triangles[t++]=a+3;}
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();
            road.AddComponent<MeshFilter>().sharedMesh=mesh;road.AddComponent<MeshRenderer>().sharedMaterial=asphalt;
            for(int z=-40;z<140;z+=12) Make(PrimitiveType.Cube,"Road center marking",new Vector3(Mathf.Sin(z*.018f)*2.1f,.045f,z),new Vector3(.13f,.025f,5.2f),yellow);
            for(int side=-1;side<=1;side+=2) for(int z=-40;z<140;z+=18) Make(PrimitiveType.Cube,"Roadside reflector",new Vector3(Mathf.Sin(z*.018f)*2.1f+side*4.55f,.25f,z),new Vector3(.12f,.5f,.12f),white);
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
        private void House(Vector3 p,Vector3 s,Material wall)
        {
            var model = Mathf.Abs(p.x) > 10f ? houseTwoModel : houseOneModel;
            if (SpawnImportedModel(model, "Detailed village house", p, new Vector3(s.x, s.y + 2.2f, s.z)) != null) return;
            Debug.LogError("Fiber Empire: house GLB is unavailable; refusing to replace it with a block model.");
            return;
            // Deliberately no primitive fallback: a missing art asset must be visible in the log, not disguised as a finished model.
            /* Make(PrimitiveType.Cube,"Polish village house",p+Vector3.up*s.y/2,s,wall);
            var roofL=Make(PrimitiveType.Cube,"Pitched roof left",p+Vector3.up*(s.y+.82f)+Vector3.left*(s.x*.23f),new Vector3(s.x*.58f,.34f,s.z+1),roof); roofL.transform.rotation=Quaternion.Euler(0,0,-25);
            var roofR=Make(PrimitiveType.Cube,"Pitched roof right",p+Vector3.up*(s.y+.82f)+Vector3.right*(s.x*.23f),new Vector3(s.x*.58f,.34f,s.z+1),roof); roofR.transform.rotation=Quaternion.Euler(0,0,25);
            Make(PrimitiveType.Cube,"Front door",p+new Vector3(0,1.05f,-s.z/2-.06f),new Vector3(1,2.1f,.12f),wood);
            for(int side=-1;side<=1;side+=2)
            {
                var w=p+new Vector3(side*s.x*.27f,2.7f,-s.z/2-.08f);
                Make(PrimitiveType.Cube,"Window frame",w,new Vector3(1.7f,1.5f,.14f),white);
                Make(PrimitiveType.Cube,"Window glass",w+new Vector3(0,0,-.09f),new Vector3(1.42f,1.23f,.04f),glass);
                Make(PrimitiveType.Cube,"Window crossbar",w+new Vector3(0,0,-.13f),new Vector3(.07f,1.2f,.04f),white);
            }
            Make(PrimitiveType.Cube,"Chimney",p+new Vector3(s.x*.25f,s.y+2,0),new Vector3(.75f,2,.75f),plaster);
            for(int i=0;i<5;i++) Make(PrimitiveType.Cube,"Garden fence",p+new Vector3(s.x/2+1,.6f,-s.z/2+i*2),new Vector3(.12f,1.2f,.12f),wood); */
        }
        private void Tree(Vector3 p)
        {
            var treePrefab = (Mathf.Abs(p.z) % 2f < 1f && autumnTreeModel != null) ? autumnTreeModel : pineModel;
            if (SpawnImportedModel(treePrefab, "Detailed village tree", p, new Vector3(5.2f, 8.5f, 5.2f)) != null) return;
            Debug.LogError("Fiber Empire: tree GLB is unavailable; refusing to replace it with spheres.");
        }
        private void Pole(Vector3 p)
        {
            if (SpawnImportedModel(streetlightModel, "Detailed roadside telecom pole", p,
                new Vector3(1.05f, 10.2f, 1.05f)) == null)
                Debug.LogError("Fiber Empire: Streetlight GLB missing; pole omitted instead of spawning primitives.");
        }
        private void Cabinet(Vector3 p)
        {
            if (SpawnImportedModel(ftthCabinetModel, "Real FTTH street distribution cabinet", p,
                new Vector3(1.3f, 1.34f, .5f)) == null)
                Debug.LogError("Fiber Empire: FTTH cabinet GLB missing; cabinet omitted instead of spawning primitives.");
        }
        private void Office()
        {
            // Use the detailed imported building mesh as the operations-centre shell;
            // never substitute a primitive block for a missing building asset.
            var p = new Vector3(32, 0, 17);
            if (SpawnImportedModel(houseTwoModel, "FiberNet operations centre", p,
                new Vector3(17f, 8f, 13f)) == null)
                Debug.LogError("Fiber Empire: operations-centre building asset missing.");
        }
        private void Van(Vector3 p,float rot)
        {
            var root = new GameObject("FiberNet service vehicle").transform;
            root.position = p;
            root.rotation = Quaternion.Euler(0, rot, 0);
            if (SpawnImportedModel(serviceTruckModel, "FiberNet detailed utility service truck",
                p, new Vector3(2.2f, 2.2f, 4.8f), root) == null)
            {
                Destroy(root.gameObject);
                Debug.LogError("Fiber Empire: service truck GLB missing; vehicle omitted instead of spawning primitive geometry.");
            }
        }
        private void TelecomTower(Vector3 p)
        {
            if (SpawnImportedModel(telecomTowerModel, "Realistic lattice telecom tower", p,
                new Vector3(7.4f, 24f, 7.5f)) == null)
                Debug.LogError("Fiber Empire: telecom tower GLB missing; tower omitted instead of spawning primitives.");
        }
        private void BuildPlayer()
        {
            var go=new GameObject("FiberNet field technician");go.transform.position=new Vector3(0,0,-4);
            player=go.AddComponent<CharacterController>();
            player.height=1.9f; player.radius=.34f; player.center=new Vector3(0,.95f,0);
            if (workerModel != null)
            {
                var model=SpawnImportedModel(workerModel,"Worker 3D model",go.transform.position,new Vector3(0.95f,1.95f,0.72f),go.transform);
                if (model != null)
                {
                    // Do not reference the legacy Animation component: the Animation module
                    // is not included in this project's Unity module set. GLB rendering
                    // remains independent from optional legacy animation playback.
                    return;
                }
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
        private void BuildCamera()
        {
            // Reconfigure every scene camera: some Android builds retained the serialized
            // placeholder camera settings instead of the runtime camera selected by Camera.main.
            var cameras=FindObjectsOfType<Camera>();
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
                candidate.farClipPlane=500f;
                candidate.fieldOfView=58f;
                candidate.clearFlags=CameraClearFlags.SolidColor;
                candidate.backgroundColor=new Color(.48f,.62f,.72f,1f);
                if(candidate.CompareTag("MainCamera")) c=candidate;
            }
            if(!c)
            {
                var g=new GameObject("Fiber Empire Runtime Camera");
                g.tag="MainCamera"; c=g.AddComponent<Camera>();
                c.cullingMask=~0; c.nearClipPlane=.05f; c.farClipPlane=500f;
                c.fieldOfView=68f; c.clearFlags=CameraClearFlags.SolidColor;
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
            var target=player.transform.position+Vector3.up*1.35f;
            var rot=Quaternion.Euler(pitch,yaw,0);
            cam.position=target+rot*new Vector3(0,2.1f,-8.5f);
            cam.rotation=Quaternion.LookRotation(target+Vector3.up*.25f-cam.position);
        }
        private void Update()
        {
            if(!player || !started)return;
            float h=0f,v=0f;
#if ENABLE_INPUT_SYSTEM
            if (movementJoystick != null)
            {
                h = movementJoystick.Value.x;
                v = movementJoystick.Value.y;
            }
            var screen = Touchscreen.current;
            if (screen != null)
            {
                // Fallback touch controls work even when the UI input module does not dispatch drag events.
                foreach (var touch in screen.touches)
                {
                    if (!touch.press.isPressed) continue;
                    var touchPosition = touch.position.ReadValue();
                    if (touchPosition.x < Screen.width * 0.42f)
                    {
                        var center = new Vector2(Screen.width * 0.14f, Screen.height * 0.19f);
                        var radius = Mathf.Min(Screen.width, Screen.height) * 0.115f;
                        var axis = Vector2.ClampMagnitude((touchPosition - center) / Mathf.Max(1f, radius), 1f);
                        h = axis.x;
                        v = axis.y;
                    }
                    else
                    {
                        var delta = touch.delta.ReadValue();
                        yaw += delta.x * 0.18f;
                        pitch = Mathf.Clamp(pitch - delta.y * 0.10f, 7f, 32f);
                    }
                }
            }
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                h = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                v = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            }
#else
            try { h=Input.GetAxisRaw("Horizontal"); v=Input.GetAxisRaw("Vertical"); }
            catch (System.InvalidOperationException) { }
#endif
            var move=Quaternion.Euler(0,yaw,0)*new Vector3(h,0,v);
            if(move.sqrMagnitude>1) move.Normalize();
            if(player.enabled)
            {
                player.Move((move*4.2f+Vector3.down*2f)*Time.deltaTime);
                if(move.sqrMagnitude>.02f) player.transform.rotation=Quaternion.Slerp(player.transform.rotation,Quaternion.LookRotation(move),Time.deltaTime*10);
            }
            FollowCamera();
            RefreshUnityUI();
        }
        private void Notify(string text,float seconds=3){notice=text;noticeUntil=Time.time+seconds;}
        private void BuildUnityUI()
        {
            var canvasGo=new GameObject("Fiber Empire Unity UI",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            uiCanvas=canvasGo.GetComponent<Canvas>();uiCanvas.renderMode=RenderMode.ScreenSpaceOverlay;uiCanvas.sortingOrder=100;
            var scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            uiFont=Resources.GetBuiltinResource<Font>("Arial.ttf");
            if(FindObjectOfType<EventSystem>()==null)
            {
                var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
                eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
            }
            menuRoot=Panel("Main Menu Overlay",canvasGo.transform,new Color(.015f,.035f,.06f,.58f),new Vector2(.035f,.055f),new Vector2(.405f,.945f),Vector2.zero,Vector2.zero);
            Label(menuRoot.transform,"FIBERNET  /  PRESENTS",17,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(.09f,.84f),new Vector2(.9f,.92f));
            Label(menuRoot.transform,"FIBER\nEMPIRE",68,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(.08f,.61f),new Vector2(.94f,.84f));
            Label(menuRoot.transform,"ZBUDUJ SIEĆ, KTÓRA ŁĄCZY LUDZI.",18,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(.09f,.53f),new Vector2(.92f,.61f));
            Label(menuRoot.transform,"Wejdź do świata telekomunikacji. Rozwijaj firmę,\nrealizuj zlecenia i buduj własną sieć światłowodową.",15,FontStyle.Normal,TextAnchor.UpperLeft,new Vector2(.09f,.40f),new Vector2(.92f,.51f));
            MakeMenuButton(menuRoot.transform,"ROZPOCZNIJ GRĘ",new Vector2(.09f,.275f),new Vector2(.91f,.365f),()=>{started=true;player.enabled=true;player.transform.position=new Vector3(0,0,-4);menuRoot.SetActive(false);gameHud.SetActive(true);Notify("Witaj w FiberNet. Podejdź do pierwszego zlecenia.",5);});
            MakeMenuButton(menuRoot.transform,"KONTYNUUJ",new Vector2(.09f,.165f),new Vector2(.91f,.255f),()=>{started=true;player.enabled=true;menuRoot.SetActive(false);gameHud.SetActive(true);});
            Label(menuRoot.transform,"FIBERNET STUDIOS     •     2026",13,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(.09f,.045f),new Vector2(.91f,.105f));
            gameHud=Panel("Gameplay HUD",canvasGo.transform,new Color(0,0,0,0),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var topLeft=Panel("Operations panel",gameHud.transform,new Color(.025f,.055f,.09f,.9f),new Vector2(.012f,.87f),new Vector2(.34f,.985f),Vector2.zero,Vector2.zero);
            Label(topLeft.transform,"FIBERNET  /  FIELD OPERATIONS",24,FontStyle.Bold,TextAnchor.MiddleLeft,new Vector2(.04f,.52f),new Vector2(.96f,.9f));
            balanceText=Label(topLeft.transform,"SALDO  25 000 PLN",17,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(.04f,.12f),new Vector2(.48f,.5f));
            subscriberText=Label(topLeft.transform,"ABONENCI  128",17,FontStyle.Normal,TextAnchor.MiddleLeft,new Vector2(.5f,.12f),new Vector2(.96f,.5f));
            var mission=Panel("Current contract",gameHud.transform,new Color(.025f,.055f,.09f,.92f),new Vector2(.39f,.87f),new Vector2(.68f,.985f),Vector2.zero,Vector2.zero);
            Label(mission.transform,"AKTUALNE ZLECENIE",15,FontStyle.Normal,TextAnchor.MiddleCenter,new Vector2(.05f,.52f),new Vector2(.95f,.9f));
            missionText=Label(mission.transform,MissionLabel(),25,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(.04f,.08f),new Vector2(.96f,.56f));
            var controls=Panel("Movement joystick area",gameHud.transform,new Color(0,0,0,0),new Vector2(.035f,.035f),new Vector2(.245f,.385f),Vector2.zero,Vector2.zero);
            var baseGo=Panel("Virtual joystick base",controls.transform,new Color(.025f,.055f,.08f,.62f),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var baseImage=baseGo.GetComponent<Image>();
            baseImage.sprite=CreateCircleSprite(128);
            baseImage.type=Image.Type.Simple;
            baseImage.raycastTarget=true;
            var knob=Panel("Virtual joystick thumb",baseGo.transform,new Color(.16f,.57f,.82f,.96f),new Vector2(.34f,.34f),new Vector2(.66f,.66f),Vector2.zero,Vector2.zero);
            var knobImage=knob.GetComponent<Image>();
            knobImage.sprite=CreateCircleSprite(128);
            knobImage.raycastTarget=false;
            movementJoystick=baseGo.AddComponent<VirtualJoystick>();
            movementJoystick.Initialize(baseGo.GetComponent<RectTransform>(),knob.GetComponent<RectTransform>());
            var task=Panel("Installation action",gameHud.transform,new Color(.025f,.055f,.09f,.9f),new Vector2(.84f,.025f),new Vector2(.988f,.19f),Vector2.zero,Vector2.zero);
            Label(task.transform,"ETAP INSTALACJI",15,FontStyle.Normal,TextAnchor.MiddleCenter,new Vector2(.04f,.55f),new Vector2(.96f,.92f));
            actionButton=MakeMenuButton(task.transform,"WYKONAJ ETAP",new Vector2(.05f,.08f),new Vector2(.95f,.55f),Contract);
            noticeText=Label(gameHud.transform,"",18,FontStyle.Bold,TextAnchor.MiddleCenter,new Vector2(.25f,.76f),new Vector2(.75f,.84f));
            gameHud.SetActive(false);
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
            if(balanceText)balanceText.text=$"SALDO  {money:N0} PLN";
            if(subscriberText)subscriberText.text=$"ABONENCI  {subscribers}";
            if(missionText)missionText.text=MissionLabel();
            if(noticeText)noticeText.text=Time.time<noticeUntil?notice:"";
        }
        private void Step(float x,float z){if(!started || !player)return;var d=Quaternion.Euler(0,yaw,0)*new Vector3(x,0,z);player.Move(d.normalized*4.2f*Time.deltaTime*2.5f);if(d.sqrMagnitude>.01f)player.transform.rotation=Quaternion.LookRotation(d);}
        private string MissionLabel()
        {
            string[] stages={"Podejdź do szafy FTTH","Ułóż kabel przyłączeniowy","Wykonaj spawanie włókna","Przetestuj tor optyczny","Aktywuj ONT u abonenta"};
            return jobs>=12?"BRAK NOWYCH ZLECEŃ":stages[Mathf.Clamp(missionStage,0,4)];
        }
        private void Contract()
        {
            if(jobs>=12){Notify("Wszystkie dzisiejsze zlecenia wykonane.");return;}
            if(Vector3.Distance(player.transform.position,new Vector3(6.2f,0,17f))>7f){Notify("Podejdź do szafy FTTH oznaczonej przy drodze.",3);return;}
            string[] actions={"Lokalizacja szafy potwierdzona","Kabel przyłączeniowy ułożony","Spawanie włókna zakończone","Pomiar mocy optycznej poprawny","ONT aktywowany — abonent podłączony"};
            if(missionStage<4){Notify(actions[missionStage],3);missionStage++;SaveProgress();return;}
            jobs++;subscribers++;money+=450;missionStage=0;SaveProgress();
            Notify("Zlecenie FTTH zakończone! +450 PLN",4);
        }
        private void LoadProgress()
        {
            money=PlayerPrefs.GetInt("fe_money",25000);
            subscribers=PlayerPrefs.GetInt("fe_subscribers",128);
            jobs=PlayerPrefs.GetInt("fe_jobs",0);
            missionStage=PlayerPrefs.GetInt("fe_mission_stage",0);
        }
        private void SaveProgress()
        {
            PlayerPrefs.SetInt("fe_money",money);
            PlayerPrefs.SetInt("fe_subscribers",subscribers);
            PlayerPrefs.SetInt("fe_jobs",jobs);
            PlayerPrefs.SetInt("fe_mission_stage",missionStage);
            PlayerPrefs.Save();
        }
        private void OnDestroy()
        {
            foreach(var m in mats) if(m) Destroy(m);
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
            radius = Mathf.Min(area.rect.width, area.rect.height) * 0.32f;
        }

        public void OnPointerDown(PointerEventData eventData) { OnDrag(eventData); }
        public void OnDrag(PointerEventData eventData)
        {
            if (area == null || knob == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position,
                canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null, out local)) return;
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