using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FiberEmpire.Gameplay
{
    public sealed class FiberEmpireBootstrap : MonoBehaviour
    {
        private readonly List<Material> mats = new List<Material>();
        private CharacterController player;
        private Transform cam;
        private float yaw, pitch = 14f;
        private int money = 25000, subscribers = 128, jobs;
        private bool started;
        private bool showSettings;
        private string notice = "Witaj w FiberNet — odbierz pierwsze zlecenie.";
        private float noticeUntil;
        private GUIStyle title, small, button;
        private Material Mat(Color c, float metal = 0f)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh); m.color = c;
            if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metal);
            if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",0.3f);
            mats.Add(m); return m;
        }
        private GameObject Make(PrimitiveType t,string n,Vector3 p,Vector3 s,Material m,Transform parent=null)
        {
            var g=GameObject.CreatePrimitive(t); g.name=n; g.transform.SetParent(parent,false);
            g.transform.position=p; g.transform.localScale=s;
            var r=g.GetComponent<Renderer>(); if(r) r.sharedMaterial=m; return g;
        }
        private Material grass, asphalt, plaster, roof, blue, metal, yellow, fiber, van, white, leaves, wood, glass;
        private void Start()
        {
            Application.targetFrameRate=60; Screen.sleepTimeout=SleepTimeout.NeverSleep;
            grass=Mat(new Color(.20f,.34f,.19f)); asphalt=Mat(new Color(.12f,.14f,.16f));
            plaster=Mat(new Color(.78f,.69f,.56f)); roof=Mat(new Color(.48f,.18f,.14f));
            blue=Mat(new Color(.13f,.29f,.43f)); metal=Mat(new Color(.08f,.11f,.14f),.65f);
            yellow=Mat(new Color(.96f,.69f,.25f)); fiber=Mat(new Color(.10f,.43f,.78f),.3f);
            van=Mat(new Color(.13f,.18f,.22f)); white=Mat(new Color(.84f,.87f,.84f));
            leaves=Mat(new Color(.12f,.29f,.16f)); wood=Mat(new Color(.31f,.19f,.11f));
            glass=Mat(new Color(.07f,.15f,.20f),.25f);
            LoadProgress();
            BuildWorld(); BuildPlayer(); BuildCamera();
            player.enabled = false;
            Notify("Witaj w FiberNet — rozpocznij nową grę.",5);
        }
        private void BuildWorld()
        {
            RenderSettings.ambientLight=new Color(.58f,.58f,.62f);
            RenderSettings.fog=true; RenderSettings.fogColor=new Color(.68f,.62f,.53f);
            RenderSettings.fogMode=FogMode.Linear; RenderSettings.fogStartDistance=65; RenderSettings.fogEndDistance=190;
            Make(PrimitiveType.Cube,"Rural terrain",new Vector3(0,-.7f,30),new Vector3(180,1.3f,190),grass);
            Make(PrimitiveType.Cube,"Village asphalt road",new Vector3(0,-.02f,25),new Vector3(8,.12f,150),asphalt);
            Make(PrimitiveType.Cube,"Road shoulder left",new Vector3(-4.3f,-.04f,25),new Vector3(.65f,.15f,150),plaster);
            Make(PrimitiveType.Cube,"Road shoulder right",new Vector3(4.3f,-.04f,25),new Vector3(.65f,.15f,150),plaster);
            for(int z=-40;z<100;z+=12) Make(PrimitiveType.Cube,"Road marking",new Vector3(0,.05f,z),new Vector3(.13f,.025f,5),yellow);
            House(new Vector3(-13,0,9),new Vector3(10,5,9),plaster);
            House(new Vector3(14,0,27),new Vector3(11,5.6f,10),white);
            House(new Vector3(-16,0,48),new Vector3(12,5.3f,10),plaster);
            House(new Vector3(15,0,69),new Vector3(10,5,9),white);
            House(new Vector3(-13,0,88),new Vector3(10,5.5f,10),plaster);
            for(int z=-28;z<105;z+=13){Tree(new Vector3(-7.3f,0,z+2));Tree(new Vector3(7.5f,0,z-4));}
            for(int z=4;z<=84;z+=20) Pole(new Vector3(-5.8f,0,z));
            Cabinet(new Vector3(5.7f,0,14)); Cabinet(new Vector3(5.7f,0,54));
            Office(); Van(new Vector3(3.1f,0,1.5f),180); Van(new Vector3(18,0,39),90);
            BuildFiberLines();
            var sun=new GameObject("Late afternoon sun").AddComponent<Light>();
            sun.type=LightType.Directional; sun.color=new Color(1,.79f,.58f); sun.intensity=1.35f;
            sun.transform.rotation=Quaternion.Euler(38,-32,0); sun.shadows=LightShadows.Soft;
        }
        private void BuildFiberLines()
        {
            for (int z=4; z<84; z+=20)
            {
                var lineObject = new GameObject("Aerial fiber optic cable");
                var line = lineObject.AddComponent<LineRenderer>();
                line.positionCount = 9; line.useWorldSpace = true;
                line.startWidth = 0.045f; line.endWidth = 0.035f;
                line.material = fiber; line.numCapVertices = 3; line.numCornerVertices = 2;
                for (int i=0; i<9; i++)
                {
                    float t=i/8f;
                    line.SetPosition(i,new Vector3(-5.8f,9.55f-Mathf.Sin(t*Mathf.PI)*0.75f,z+t*20f));
                }
            }
        }
        private void House(Vector3 p,Vector3 s,Material wall)
        {
            Make(PrimitiveType.Cube,"Polish village house",p+Vector3.up*s.y/2,s,wall);
            Make(PrimitiveType.Cube,"Red pitched roof",p+Vector3.up*(s.y+1),new Vector3(s.x+1,.4f,s.z+1),roof);
            Make(PrimitiveType.Cube,"Front door",p+new Vector3(0,1.05f,-s.z/2-.06f),new Vector3(1,2.1f,.12f),wood);
            for(int side=-1;side<=1;side+=2)
            {
                var w=p+new Vector3(side*s.x*.27f,2.7f,-s.z/2-.08f);
                Make(PrimitiveType.Cube,"Window frame",w,new Vector3(1.7f,1.5f,.14f),white);
                Make(PrimitiveType.Cube,"Window glass",w+new Vector3(0,0,-.09f),new Vector3(1.42f,1.23f,.04f),glass);
                Make(PrimitiveType.Cube,"Window crossbar",w+new Vector3(0,0,-.13f),new Vector3(.07f,1.2f,.04f),white);
            }
            Make(PrimitiveType.Cube,"Chimney",p+new Vector3(s.x*.25f,s.y+2,0),new Vector3(.75f,2,.75f),plaster);
            for(int i=0;i<5;i++) Make(PrimitiveType.Cube,"Garden fence",p+new Vector3(s.x/2+1,.6f,-s.z/2+i*2),new Vector3(.12f,1.2f,.12f),wood);
        }
        private void Tree(Vector3 p)
        {
            Make(PrimitiveType.Cylinder,"Tree trunk",p+Vector3.up*2,new Vector3(.45f,2,.45f),wood);
            Make(PrimitiveType.Sphere,"Tree crown",p+Vector3.up*4.4f,new Vector3(3.4f,4.2f,3.4f),leaves);
            Make(PrimitiveType.Sphere,"Tree crown upper",p+Vector3.up*5.5f,new Vector3(2.4f,3,2.4f),leaves);
        }
        private void Pole(Vector3 p)
        {
            Make(PrimitiveType.Cylinder,"Concrete telecom pole",p+Vector3.up*5.2f,new Vector3(.26f,5.2f,.26f),white);
            Make(PrimitiveType.Cylinder,"Pole crossarm",p+Vector3.up*9.7f,new Vector3(.12f,2.1f,.12f),wood).transform.rotation=Quaternion.Euler(0,0,90);
            for(int x=-1;x<=1;x++) Make(PrimitiveType.Cylinder,"Insulator",p+new Vector3(x*.8f,10,0),new Vector3(.12f,.34f,.12f),metal);
        }
        private void Cabinet(Vector3 p)
        {
            Make(PrimitiveType.Cube,"FTTH distribution cabinet",p+Vector3.up*1.1f,new Vector3(1.35f,2.2f,.75f),blue);
            Make(PrimitiveType.Cube,"Cabinet door",p+new Vector3(0,1.1f,-.4f),new Vector3(1.18f,2,.06f),white);
            Make(PrimitiveType.Cube,"FiberNet badge",p+new Vector3(0,1.7f,-.44f),new Vector3(.9f,.3f,.04f),fiber);
            Make(PrimitiveType.Sphere,"Cabinet status LED",p+new Vector3(.42f,.5f,-.46f),Vector3.one*.1f,yellow);
        }
        private void Office()
        {
            var p=new Vector3(32,0,17);
            Make(PrimitiveType.Cube,"FiberNet operations center",p+Vector3.up*3,new Vector3(17,6,13),blue);
            Make(PrimitiveType.Cube,"Office glass facade",p+new Vector3(0,3,-6.58f),new Vector3(13,3.4f,.12f),glass);
            Make(PrimitiveType.Cube,"FiberNet sign",p+new Vector3(0,5.2f,-6.7f),new Vector3(8,.9f,.16f),fiber);
            Make(PrimitiveType.Cube,"Office entrance",p+new Vector3(0,1.3f,-6.72f),new Vector3(1.8f,2.6f,.15f),white);
        }
        private void Van(Vector3 p,float rot)
        {
            var root=new GameObject("FiberNet service van").transform;root.position=p;root.rotation=Quaternion.Euler(0,rot,0);
            Make(PrimitiveType.Cube,"Van body",p+Vector3.up*.95f,new Vector3(2.2f,1.35f,4.5f),van,root);
            Make(PrimitiveType.Cube,"Van cabin",p+new Vector3(0,1.95f,.55f),new Vector3(2.1f,1.15f,2.1f),white,root);
            Make(PrimitiveType.Cube,"Van windshield",p+new Vector3(0,2,-.53f),new Vector3(1.8f,.8f,.06f),glass,root);
            Make(PrimitiveType.Cube,"Blue van stripe",p+new Vector3(0,1.12f,0),new Vector3(2.23f,.24f,4.3f),fiber,root);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                Make(PrimitiveType.Cylinder,"Van wheel",p+new Vector3(x*1.12f,.58f,z*1.45f),new Vector3(.58f,.58f,.25f),metal,root).transform.rotation=Quaternion.Euler(0,0,90);
        }
        private void BuildPlayer()
        {
            var go=new GameObject("Technician Player");go.transform.position=new Vector3(0,0,-4);
            player=go.AddComponent<CharacterController>();player.height=1.85f;player.radius=.36f;player.center=new Vector3(0,.93f,0);
            Make(PrimitiveType.Capsule,"Technician blue uniform",go.transform.position+Vector3.up*.95f,new Vector3(.72f,.9f,.48f),fiber,go.transform);
            Make(PrimitiveType.Sphere,"Technician head",go.transform.position+Vector3.up*1.78f,new Vector3(.42f,.46f,.42f),white,go.transform);
            Make(PrimitiveType.Cylinder,"Safety helmet",go.transform.position+Vector3.up*2.02f,new Vector3(.52f,.13f,.52f),yellow,go.transform);
            Make(PrimitiveType.Cube,"Tool belt",go.transform.position+Vector3.up*.72f,new Vector3(.76f,.15f,.5f),metal,go.transform);
        }
        private void BuildCamera()
        {
            var c=Camera.main;if(!c)c=FindObjectOfType<Camera>();
            if(!c){var g=new GameObject("Main Camera");g.tag="MainCamera";c=g.AddComponent<Camera>();}
            c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.47f,.61f,.72f);c.fieldOfView=62;cam=c.transform;
            FollowCamera();
        }
        private void FollowCamera()
        {
            if(!cam||!player)return;var target=player.transform.position+Vector3.up*1.35f;
            var rot=Quaternion.Euler(pitch,yaw,0);cam.position=target+rot*new Vector3(0,1.8f,-7.2f);
            cam.rotation=Quaternion.LookRotation(target+Vector3.up*.25f-cam.position);
        }
        private void Update()
        {
            if(!player || !started)return;
            float h=0f,v=0f;
#if ENABLE_INPUT_SYSTEM
            var screen = Touchscreen.current;
            if (screen != null && screen.primaryTouch.press.isPressed)
            {
                var touchPosition = screen.primaryTouch.position.ReadValue();
                var delta = screen.primaryTouch.delta.ReadValue();
                if (touchPosition.x > Screen.width * 0.35f) yaw += delta.x * 0.18f;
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
            var move=Quaternion.Euler(0,yaw,0)*new Vector3(h,0,v);if(move.sqrMagnitude>1)move.Normalize();
            player.Move((move*4.2f+Vector3.down*2f)*Time.deltaTime);
            if(move.sqrMagnitude>.02f)player.transform.rotation=Quaternion.Slerp(player.transform.rotation,Quaternion.LookRotation(move),Time.deltaTime*10);
            FollowCamera();
        }
        private void Notify(string text,float seconds=3){notice=text;noticeUntil=Time.time+seconds;}
        private void OnGUI()
        {
            if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,normal={textColor=Color.white}};small=new GUIStyle(GUI.skin.label){fontSize=14,normal={textColor=Color.white}};button=new GUIStyle(GUI.skin.button){fontSize=18,fontStyle=FontStyle.Bold};}
            float scale=Mathf.Clamp(Screen.width/900f,.72f,1.25f);GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            if (!started)
            {
                GUI.color = new Color(0.025f,0.055f,0.09f,0.88f);
                GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Box(new Rect(w*.18f,h*.12f,w*.64f,h*.76f),"");
                GUI.Label(new Rect(w*.23f,h*.19f,w*.54f,54),"FIBER EMPIRE",new GUIStyle(title){fontSize=42,alignment=TextAnchor.MiddleCenter});
                GUI.Label(new Rect(w*.25f,h*.29f,w*.5f,32),"ZBUDUJ WŁASNĄ SIEĆ ŚWIATŁOWODOWĄ",new GUIStyle(small){fontSize=17,alignment=TextAnchor.MiddleCenter});
                GUI.Label(new Rect(w*.25f,h*.39f,w*.5f,28),"Zacznij od lokalnych przyłączy FTTH.",new GUIStyle(small){fontSize=15,alignment=TextAnchor.MiddleCenter});
                GUI.Label(new Rect(w*.25f,h*.43f,w*.5f,28),"Rozwijaj firmę, zatrudniaj monterów i buduj sieć.",new GUIStyle(small){fontSize=15,alignment=TextAnchor.MiddleCenter});
                if (GUI.Button(new Rect(w*.34f,h*.55f,w*.32f,58),"NOWA GRA",new GUIStyle(button){fontSize=22}))
                {
                    started=true; player.enabled=true; player.transform.position=new Vector3(0,0,-4);
                    Notify("Witaj w FiberNet. Podejdź do pierwszego zlecenia.",5);
                }
                if (GUI.Button(new Rect(w*.34f,h*.66f,w*.32f,46),"USTAWIENIA",button)) showSettings=!showSettings;
                if (showSettings) GUI.Box(new Rect(w*.30f,h*.74f,w*.40f,54),"Grafika: automatyczna  •  Sterowanie: dotykowe");
                GUI.Label(new Rect(w*.25f,h*.84f,w*.5f,24),"WERSJA 0.1.0  •  FIBERNET STUDIOS",new GUIStyle(small){alignment=TextAnchor.MiddleCenter});
                GUI.matrix=Matrix4x4.identity; return;
            }
            GUI.Box(new Rect(16,14,Mathf.Min(440,w-32),82),"");
            GUI.Label(new Rect(30,20,400,30),"FIBERNET  /  FIELD OPERATIONS",title);
            GUI.Label(new Rect(31,53,400,24),$"SALDO  {money:N0} PLN     ABONENCI  {subscribers}",small);
            GUI.Box(new Rect(w-210,14,194,68),"");GUI.Label(new Rect(w-195,24,180,22),"DZIEŃ 01  •  16:40",small);GUI.Label(new Rect(w-195,48,180,22),$"ZLECENIA  {jobs}/12",small);
            GUI.Box(new Rect(16,h-112,230,96),"");GUI.Label(new Rect(30,h-105,200,20),"STEROWANIE",small);
            if(GUI.RepeatButton(new Rect(83,h-79,54,46),"▲",button))Step(0,1);
            if(GUI.RepeatButton(new Rect(25,h-29,54,46),"◀",button))Step(-1,0);
            if(GUI.RepeatButton(new Rect(83,h-29,54,46),"▼",button))Step(0,-1);
            if(GUI.RepeatButton(new Rect(141,h-29,54,46),"▶",button))Step(1,0);
            GUI.Box(new Rect(w-218,h-112,202,96),"");GUI.Label(new Rect(w-202,h-104,180,22),"PRACA MONTERA",small);
            if(GUI.Button(new Rect(w-202,h-76,170,48),"ROZPOCZNIJ",button))Contract();
            if(Time.time<noticeUntil){GUI.Box(new Rect(w*.25f,112,w*.5f,48),"");GUI.Label(new Rect(w*.27f,120,w*.46f,32),notice,small);}
            GUI.matrix=Matrix4x4.identity;
        }
        private void Step(float x,float z){if(!started || !player)return;var d=Quaternion.Euler(0,yaw,0)*new Vector3(x,0,z);player.Move(d.normalized*4.2f*Time.deltaTime*2.5f);if(d.sqrMagnitude>.01f)player.transform.rotation=Quaternion.LookRotation(d);}
        private void Contract()
        {
            if(jobs>=12){Notify("Wszystkie dzisiejsze zlecenia wykonane.");return;}
            if (Vector3.Distance(player.transform.position,new Vector3(5.7f,0,14f)) > 6f)
            {
                Notify("Podejdź do szafy FTTH przy drodze, aby wykonać aktywację.",3);
                return;
            }
            jobs++; subscribers++; money+=450; SaveProgress();
            Notify("Przyłącze FTTH aktywowane!  +450 PLN",4);
        }
        private void LoadProgress()
        {
            money=PlayerPrefs.GetInt("fe_money",25000);
            subscribers=PlayerPrefs.GetInt("fe_subscribers",128);
            jobs=PlayerPrefs.GetInt("fe_jobs",0);
        }
        private void SaveProgress()
        {
            PlayerPrefs.SetInt("fe_money",money);
            PlayerPrefs.SetInt("fe_subscribers",subscribers);
            PlayerPrefs.SetInt("fe_jobs",jobs);
            PlayerPrefs.Save();
        }
        private void OnDestroy(){foreach(var m in mats)if(m)Destroy(m);}
    }
}