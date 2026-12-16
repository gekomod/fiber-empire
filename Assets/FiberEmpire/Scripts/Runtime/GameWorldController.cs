using UnityEngine;
using UnityEngine.UI;

namespace FiberEmpire
{
    public sealed class GameWorldController : MonoBehaviour
    {
        private Transform _world;
        private Text _hud;
        private float _money = 12500f;
        private int _customers = 12;
        private Vector3 _player = new Vector3(0, 0, 5);
        private Camera _camera;
        private CharacterController _playerController;
        private float _verticalVelocity;
        private int _contractStage;

        public void Build()
        {
            _world = new GameObject("Fiber Empire 3D World").transform;
            CreateLighting();
            Material grass = Mat(new Color(0.13f,0.24f,0.15f), 0.96f);
            Material asphalt = Mat(new Color(0.075f,0.085f,0.095f), 0.92f);
            Material concrete = Mat(new Color(0.43f,0.44f,0.42f), 0.9f);
            Material wallA = Mat(new Color(0.68f,0.62f,0.51f), 0.84f);
            Material wallB = Mat(new Color(0.57f,0.64f,0.67f), 0.84f);
            Material roof = Mat(new Color(0.16f,0.075f,0.055f), 0.78f);
            Material metal = Mat(new Color(0.18f,0.23f,0.27f), 0.34f, 0.72f);
            Material blue = Mat(new Color(0.015f,0.32f,0.72f), 0.38f, 0.25f);
            Material glass = Mat(new Color(0.035f,0.13f,0.19f), 0.14f, 0.2f);
            Material fiber = Mat(new Color(0.95f,0.66f,0.08f), 0.48f);

            Cube("Terrain", new Vector3(0,-0.45f,0), new Vector3(100,0.8f,100), grass);
            Cube("Asphalt road", new Vector3(0,-0.02f,0), new Vector3(8,0.12f,100), asphalt);
            Cube("Left sidewalk", new Vector3(-5.1f,0.02f,0), new Vector3(2.2f,0.2f,100), concrete);
            Cube("Right sidewalk", new Vector3(5.1f,0.02f,0), new Vector3(2.2f,0.2f,100), concrete);
            for (int z=-45; z<48; z+=8) Cube("Road marking",new Vector3(0,0.05f,z),new Vector3(0.14f,0.025f,3.2f),Mat(Color.white,0.8f));
            House(new Vector3(-12,0,-12),wallA,roof,glass);
            House(new Vector3(13,0,-26),wallB,roof,glass);
            House(new Vector3(-13,0,18),wallB,roof,glass);
            House(new Vector3(13,0,8),wallA,roof,glass);
            Pole(new Vector3(5.8f,0,-15),metal);
            Pole(new Vector3(5.8f,0,12),metal);
            Cabinet(new Vector3(8.5f,0,-4),metal,blue,fiber);
            Van(new Vector3(-1.5f,0,8),glass,blue,metal);
            for(int i=0;i<14;i++) Tree(new Vector3((i%2==0?-1:1)*12f,0,-42+i*6f));
            CreatePlayer();
            CreateCamera();
            CreateHud();
            CreateTaskButton();
        }

        private void CreateLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f,0.5f,0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.31f,0.34f,0.31f);
            RenderSettings.ambientGroundColor = new Color(0.12f,0.13f,0.1f);
            RenderSettings.fog = true; RenderSettings.fogColor = new Color(0.58f,0.63f,0.67f);
            RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogDensity = 0.004f;
            var sun = new GameObject("Golden hour sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f,0.78f,0.58f);
            sun.intensity = 1.35f; sun.transform.rotation = Quaternion.Euler(38,-32,0);
            sun.shadows = LightShadows.Soft;
        }
        private Material Mat(Color c,float rough,float metalness=0)
        {
            var s=Shader.Find("Universal Render Pipeline/Lit");
            if(s==null)s=Shader.Find("Standard");
            var m=new Material(s); m.color=c;
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",1f-rough);
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metalness);
            return m;
        }
        private GameObject Cube(string n,Vector3 p,Vector3 s,Material m)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(_world);
            g.transform.position=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;return g;
        }
        private void House(Vector3 p,Material wall,Material roof,Material glass)
        {
            Cube("House facade",p+new Vector3(0,2,0),new Vector3(7,4,6),wall);
            var r=Cube("Roof left",p+new Vector3(-1.7f,4.7f,0),new Vector3(4.4f,.22f,6.8f),roof);r.transform.rotation=Quaternion.Euler(0,0,-27);
            r=Cube("Roof right",p+new Vector3(1.7f,4.7f,0),new Vector3(4.4f,.22f,6.8f),roof);r.transform.rotation=Quaternion.Euler(0,0,27);
            Cube("Front door",p+new Vector3(0,1.1f,-3.06f),new Vector3(1.1f,2.2f,.08f),Mat(new Color(.12f,.07f,.04f),.8f));
            foreach(float x in new[]{-2f,2f}) Cube("Window",p+new Vector3(x,2.6f,-3.08f),new Vector3(1.4f,1.3f,.08f),glass);
        }
        private void Pole(Vector3 p,Material metal)
        {
            var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pole.transform.SetParent(_world);
            pole.transform.position=p+Vector3.up*4;pole.transform.localScale=new Vector3(.28f,4,.28f);
            pole.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.25f,.16f,.1f),.95f);
            Cube("Crossarm",p+new Vector3(0,7.1f,0),new Vector3(1.9f,.15f,.2f),metal);
            for(int i=-1;i<=1;i++) {var ins=GameObject.CreatePrimitive(PrimitiveType.Cylinder);ins.transform.SetParent(_world);ins.transform.position=p+new Vector3(i*.65f,7.4f,0);ins.transform.localScale=new Vector3(.18f,.28f,.18f);ins.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.8f,.82f,.78f),.32f);}
        }
        private void Cabinet(Vector3 p,Material metal,Material blue,Material fiber)
        {
            Cube("FTTH plinth",p+new Vector3(0,.15f,0),new Vector3(1.25f,.3f,1),Mat(new Color(.25f,.27f,.28f),.9f));
            Cube("FTTH cabinet",p+new Vector3(0,1.2f,0),new Vector3(1.1f,1.8f,.8f),metal);
            Cube("Cabinet door",p+new Vector3(0,1.2f,-.42f),new Vector3(.96f,1.65f,.06f),blue);
            for(int i=0;i<8;i++)Cube("SC APC adapter",p+new Vector3(-.34f+i*.095f,1.3f,-.47f),new Vector3(.06f,.09f,.025f),fiber);
        }
        private void Van(Vector3 p,Material glass,Material blue,Material metal)
        {
            Cube("Service van chassis",p+new Vector3(0,.85f,0),new Vector3(3.8f,1.45f,6.4f),Mat(new Color(.82f,.84f,.84f),.45f));
            Cube("Van blue livery",p+new Vector3(0,.48f,-.03f),new Vector3(3.82f,.38f,6.42f),blue);
            Cube("Windshield",p+new Vector3(0,1.55f,-2.95f),new Vector3(2.8f,.75f,.05f),glass);
            foreach(float x in new[]{-1.45f,1.45f})foreach(float z in new[]{-2f,2f})
            {var w=GameObject.CreatePrimitive(PrimitiveType.Cylinder);w.transform.SetParent(_world);w.transform.position=p+new Vector3(x,.48f,z);w.transform.rotation=Quaternion.Euler(0,0,90);w.transform.localScale=new Vector3(.78f,.18f,.78f);w.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.035f,.04f,.045f),.9f);}
            Cube("Roof rack",p+new Vector3(0,1.72f,0),new Vector3(2.4f,.12f,4.4f),metal);
            Cube("Cable reel",p+new Vector3(0,2.05f,.4f),new Vector3(1.1f,.55f,.45f),Mat(new Color(.82f,.58f,.08f),.7f));
        }
        private void Tree(Vector3 p)
        {
            var trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);trunk.transform.SetParent(_world);trunk.transform.position=p+Vector3.up*1.5f;trunk.transform.localScale=new Vector3(.35f,1.5f,.35f);trunk.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.23f,.13f,.07f),.98f);
            foreach(float h in new[]{2.8f,3.5f,4.1f}){var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);crown.transform.SetParent(_world);crown.transform.position=p+Vector3.up*h;crown.transform.localScale=Vector3.one*(h==3.5f?2.3f:1.8f);crown.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.08f,.22f,.12f),.98f);}
        }
        private void CreatePlayer()
        {
            var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);body.name="Technician";body.transform.SetParent(_world);body.transform.position=_player+Vector3.up;
            body.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.28f,.035f),.75f);
            _playerController=body.AddComponent<CharacterController>();
            _playerController.height=2f; _playerController.radius=.38f; _playerController.center=Vector3.zero;
        }
        private void CreateCamera()
        {
            var go=new GameObject("Gameplay camera");_camera=go.AddComponent<Camera>();
            go.transform.position=new Vector3(0,13,22);go.transform.rotation=Quaternion.Euler(24,0,0);
            _camera.fieldOfView=58;_camera.farClipPlane=180;
        }

        private void Update()
        {
            if (_playerController == null) return;
            float x=Input.GetAxisRaw("Horizontal"), z=Input.GetAxisRaw("Vertical");
            Vector3 direction=new Vector3(x,0,z);
            if(direction.sqrMagnitude>1f) direction.Normalize();
            if(_playerController.isGrounded) _verticalVelocity=-1f;
            else _verticalVelocity-=20f*Time.deltaTime;
            _playerController.Move((direction*4.2f+Vector3.up*_verticalVelocity)*Time.deltaTime);
            if(direction.sqrMagnitude>.01f)
                _playerController.transform.rotation=Quaternion.Slerp(_playerController.transform.rotation,Quaternion.LookRotation(direction),10f*Time.deltaTime);
            _player=_playerController.transform.position;
            if(_camera!=null)
            {
                Vector3 target=_player+new Vector3(0,8.5f,11f);
                _camera.transform.position=Vector3.Lerp(_camera.transform.position,target,5f*Time.deltaTime);
                _camera.transform.LookAt(_player+Vector3.up);
            }
            if(Input.GetKeyDown(KeyCode.E)) CompleteTask();
        }

        private void CreateTaskButton()
        {
            var canvas=FindObjectOfType<Canvas>();
            if(canvas==null)return;
            var go=new GameObject("Complete FTTH task",typeof(RectTransform),typeof(Image),typeof(Button));
            go.transform.SetParent(canvas.transform,false);
            var rect=go.GetComponent<RectTransform>();
            rect.anchorMin=new Vector2(.76f,.06f);rect.anchorMax=new Vector2(.96f,.16f);
            rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
            go.GetComponent<Image>().color=new Color(.015f,.36f,.56f,.96f);
            go.GetComponent<Button>().onClick.AddListener(CompleteTask);
            var label=new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(go.transform,false);
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text="WYKONAJ ETAP";label.fontSize=18;label.fontStyle=FontStyle.Bold;
            label.color=Color.white;label.alignment=TextAnchor.MiddleCenter;
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.offsetMin=Vector2.zero;label.rectTransform.offsetMax=Vector2.zero;
        }

        private void CompleteTask()
        {
            _contractStage++;
            if(_contractStage>=4){_contractStage=0;_customers++;_money+=850f;}
            else _money+=120f;
            if(_hud!=null)_hud.text="FIBER EMPIRE   |   "+_customers+" abonentów     "+_money.ToString("N0")+" zł     ETAP "+(_contractStage+1)+"/4";
        }

        private void CreateHud()
        {
            var go=new GameObject("Gameplay HUD");var canvas=go.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            go.AddComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;go.AddComponent<GraphicRaycaster>();
            var panel=new GameObject("HUD panel",typeof(RectTransform),typeof(Image));panel.transform.SetParent(canvas.transform,false);
            var rect=panel.GetComponent<RectTransform>();rect.anchorMin=new Vector2(0,1);rect.anchorMax=new Vector2(1,1);rect.pivot=new Vector2(.5f,1);rect.sizeDelta=new Vector2(0,90);
            panel.GetComponent<Image>().color=new Color(.015f,.04f,.065f,.88f);
            _hud=new GameObject("Company stats",typeof(RectTransform),typeof(Text)).GetComponent<Text>();_hud.transform.SetParent(panel.transform,false);
            _hud.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");_hud.fontSize=26;_hud.color=Color.white;_hud.text="FIBER EMPIRE   |   FiberNet     12 abonentów     12 500 zł     FTTH / NOWA WIEŚ";
            _hud.alignment=TextAnchor.MiddleCenter;_hud.rectTransform.anchorMin=Vector2.zero;_hud.rectTransform.anchorMax=Vector2.one;
        }
    }
}
