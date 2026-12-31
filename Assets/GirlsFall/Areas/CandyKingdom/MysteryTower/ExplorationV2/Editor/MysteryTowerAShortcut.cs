using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using OnlyUpPrototype;

namespace GirlsFall.MysteryTower.Editor {
    [InitializeOnLoad]
    public static class MysteryTowerAShortcut {
        private const string ScenePath = "Assets/GirlsFall/Areas/CandyKingdom/MysteryTower/ExplorationV2/CandyKingdom_MysteryTower_A_Shortcut.unity";
        private const string Pending = "MysteryTowerAShortcut.Pending";
        private const string Previous = "MysteryTowerAShortcut.Previous";
        private const string GroundStart = "MysteryTowerAShortcut.Ground";

        static MysteryTowerAShortcut() {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/Girls Fall/Mystery Tower A Shortcut/1 - Open Test Scene")]
        public static void Open() {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path == ScenePath) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Tools/Girls Fall/Mystery Tower A Shortcut/2 - Play from M0")]
        public static void PlayM0() => Launch(false);

        [MenuItem("Tools/Girls Fall/Mystery Tower A Shortcut/3 - Play from Start A")]
        public static void PlayA() => Launch(true);

        private static void Launch(bool groundStart) {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Open();
            if (SceneManager.GetActiveScene().path != ScenePath) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(GroundStart, groundStart);
            SessionState.SetBool(Pending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state) {
            if (!SessionState.GetBool(Pending, false)) return;
            if (state == PlayModeStateChange.EnteredEditMode) {
                var previousScene = SessionState.GetString(Previous, "");
                EditorApplication.delayCall += () => EditorSceneManager.playModeStartScene =
                    string.IsNullOrEmpty(previousScene) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previousScene);
                SessionState.SetBool(Pending, false);
            }
            if (state == PlayModeStateChange.EnteredPlayMode && !SessionState.GetBool(GroundStart, false))
                EditorApplication.delayCall += PlaceAtM0;
        }

        [MenuItem("Tools/Girls Fall/Mystery Tower A Shortcut/4 - Rebuild Shortcut")]
        public static void Rebuild() {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            const string dir="Assets/GirlsFall/Areas/CandyKingdom/MysteryTower/ExplorationV2";
            if(scene.path!=dir+"/CandyKingdom_MysteryTower_A_Shortcut.unity"||EditorApplication.isPlayingOrWillChangePlaymode)throw new System.Exception("Open V2 in Edit Mode");
            System.Func<float,float,float,Vector3> v=(x,y,z)=>new Vector3(x,y,z);
            System.Func<string,Color,Material> material=(name,color)=>{var path=dir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;AssetDatabase.CreateAsset(m,path);}return m;};
            var cocoa=material("Chocolate",new Color(.37f,.20f,.14f));var trim=material("DarkChocolate",new Color(.23f,.108f,.08f));var cookie=material("Cookie",new Color(.80f,.51f,.29f));var cream=material("Icing",new Color(1,.88f,.70f));var mint=material("Mint",new Color(.46f,.77f,.68f));var pink=material("Berry",new Color(.86f,.46f,.60f));
            System.Func<string,Transform,Transform> group=(n,p)=>{var g=new GameObject(n).transform;g.SetParent(p,false);return g;};
            System.Func<Transform,string,Vector3,Vector3,Material,GameObject> box=(p,n,c,s,m)=>{var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(p,false);g.transform.position=c;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;return g;};
            System.Action<Transform,string,float,float,float,float,float,Material> deck=(p,n,x,y,z,w,d,m)=>box(p,n,v(x,y-.28f,z),v(w,.56f,d),m);
            System.Action<Transform,string,Vector3,Vector3,float> stairs=(p,n,a,b,w)=>{var delta=b-a;var flat=new Vector3(delta.x,0,delta.z);if(flat.magnitude<.01f)throw new System.Exception(n);float margin=Mathf.Min(1.65f,flat.magnitude*.22f);var direction=flat.normalized;var s=a+direction*margin;var e=b-direction*margin;var q=Quaternion.LookRotation(e-s);var g=box(p,n+" sloped wafer",(s+e)*.5f-q*Vector3.up*.26f,v(w,.52f,Vector3.Distance(s,e)+.03f),cookie);g.transform.rotation=q;foreach(int i in new[]{0,1}){var c=i==0?a+direction*margin*.5f:b-direction*margin*.5f;var t=box(p,n+" level threshold",c-Vector3.up*.26f,v(w,.52f,margin+.04f),cookie);t.transform.rotation=Quaternion.LookRotation(flat);}};
            System.Action<Transform,string,bool,float,float,float,float,float> wall=(p,n,alongX,plane,a,b,low,high)=>{if(b-a<.01f||high-low<.01f)return;var c=alongX?v((a+b)/2,(low+high)/2,plane):v(plane,(low+high)/2,(a+b)/2);var size=alongX?v(b-a,high-low,.5f):v(.5f,high-low,b-a);box(p,n,c,size,cocoa);};
            System.Action<Transform,bool,float,float,float,float,float> frame=(p,alongX,plane,u,y,w,h)=>{for(int i=-1;i<=1;i+=2){var c=alongX?v(u+i*(w/2+.08f),y+h/2,plane):v(plane,y+h/2,u+i*(w/2+.08f));box(p,"Cream jamb",c,alongX?v(.16f,h,.67f):v(.67f,h,.16f),cream);}box(p,"Cream lintel",alongX?v(u,y+h+.13f,plane):v(plane,y+h+.13f,u),alongX?v(w+.32f,.26f,.7f):v(.7f,.26f,w+.32f),cream);};
            System.Action<Transform,bool,float,float,float,float,float,float,float,float> window=(p,alongX,plane,a,b,low,high,u,y,w)=>{const float h=4.6f;wall(p,"Left pier",alongX,plane,a,u-w/2,low,high);wall(p,"Right pier",alongX,plane,u+w/2,b,low,high);wall(p,"Apron",alongX,plane,u-w/2,u+w/2,low,y-.56f);wall(p,"Lintel",alongX,plane,u-w/2,u+w/2,y+h,high);frame(p,alongX,plane,u,y,w,h);};
            System.Action<Transform,float,float,float,float,float> roof=(p,x,y,z,w,d)=>{float a=24*Mathf.Deg2Rad;float rise=Mathf.Tan(a)*w*.25f;for(int i=-1;i<=1;i+=2){var g=box(p,"Cookie pitched roof",v(x+i*w*.25f,y+rise,z),v(w*.5f/Mathf.Cos(a),.48f,d),cookie);g.transform.rotation=Quaternion.Euler(0,0,-i*24);var drip=box(p,"Icing fascia",v(x+i*w*.5f,y-.12f,z),v(.42f,.65f,d),cream);}};
            System.Action save=()=>{Physics.SyncTransforms();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");AssetDatabase.SaveAssets();};var previous=GameObject.Find("A_High_Shortcut");if(previous)UnityEngine.Object.DestroyImmediate(previous);
            var root=group("A_High_Shortcut",null);
            root.gameObject.AddComponent<GirlsFall.CandyAreaGraybox.GrayboxStageSurface>().stage=1;
            var factory=typeof(GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot).GetMethod("Platform",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            if(factory==null)throw new System.Exception("Platform factory unavailable");
            var cottageAsset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/Areas/CandyKingdom/VisualPilot/Prefabs/CupcakeCottage.prefab");
            if(!cottageAsset)throw new System.Exception("Cupcake cottage missing");
            System.Action<Transform,Vector3,float,float,Quaternion> cottage=(parent,top,w,len,rotation)=>{
             var cottageRoot=group("Cupcake cottage roof landing",parent);cottageRoot.position=top;cottageRoot.rotation=rotation;
             var model=(GameObject)PrefabUtility.InstantiatePrefab(cottageAsset);model.transform.SetParent(cottageRoot,false);
             foreach(var col in model.GetComponentsInChildren<Collider>())col.enabled=false;
             var bounds=model.GetComponentsInChildren<Renderer>().First().bounds;
             foreach(var renderer in model.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);
             model.transform.localScale=Vector3.one*(Mathf.Min(w,len)*.91f/Mathf.Max(bounds.size.x,bounds.size.z));
             bounds=model.GetComponentsInChildren<Renderer>().First().bounds;
             foreach(var renderer in model.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);
             model.transform.position+=new Vector3(top.x-bounds.center.x,top.y-.12f-bounds.max.y,top.z-bounds.center.z);
             var slab=box(cottageRoot,"Iced roof landing",top-Vector3.up*.14f,v(w,.28f,len),mint);slab.transform.rotation=rotation;
            };
            
            {var top=v(-316.8f,0.7f,-301.1f);var rotation=Quaternion.LookRotation(v(3.1999999999999886f,0,-1.1000000000000227f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.35f,length=2.65f,rotation=rotation,kind="Wafer",mantle=false};factory.Invoke(null,new object[]{step,root,1,true});}
            {var top=v(-313.4f,1.4f,-302.5f);var rotation=Quaternion.LookRotation(v(3.400000000000034f,0,-1.3999999999999773f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.35f,length=2.35f,rotation=rotation,kind="Cookie",mantle=false};factory.Invoke(null,new object[]{step,root,2,true});}
            {var top=v(-309.4f,2.1f,-302.5f);var rotation=Quaternion.LookRotation(v(4f,0,0f));cottage(root,top,2.7f,3.1f,rotation);}
            {var top=v(-305.8f,3.65f,-304f);var rotation=Quaternion.LookRotation(v(3.599999999999966f,0,-1.5f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.4f,length=3f,rotation=rotation,kind="Chocolate",mantle=true};factory.Invoke(null,new object[]{step,root,4,true});}
            {var top=v(-302.7f,4.35f,-306f);var rotation=Quaternion.LookRotation(v(3.1000000000000227f,0,-2f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.35f,length=2.65f,rotation=rotation,kind="Wafer",mantle=false};factory.Invoke(null,new object[]{step,root,5,true});}
            {var top=v(-298f,4.65f,-306.5f);var rotation=Quaternion.LookRotation(v(4.699999999999989f,0,-0.5f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=1.55f,length=2f,rotation=rotation,kind="Chocolate",mantle=false};factory.Invoke(null,new object[]{step,root,6,true});}
            {var top=v(-294.4f,5.35f,-308f);var rotation=Quaternion.LookRotation(v(3.6000000000000227f,0,-1.5f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.35f,length=2.35f,rotation=rotation,kind="Cookie",mantle=false};factory.Invoke(null,new object[]{step,root,7,true});}
            {var top=v(-291f,6.9f,-310f);var rotation=Quaternion.LookRotation(v(3.3999999999999773f,0,-2f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.4f,length=3f,rotation=rotation,kind="Chocolate",mantle=true};factory.Invoke(null,new object[]{step,root,8,true});}
            {var top=v(-287.8f,7.6f,-312f);var rotation=Quaternion.LookRotation(v(3.1999999999999886f,0,-2f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.35f,length=2.65f,rotation=rotation,kind="Wafer",mantle=false};factory.Invoke(null,new object[]{step,root,9,true});}
            {var top=v(-283.2f,7.9f,-312f);var rotation=Quaternion.LookRotation(v(4.600000000000023f,0,0f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=1.55f,length=2f,rotation=rotation,kind="Chocolate",mantle=false};factory.Invoke(null,new object[]{step,root,10,true});}
            {var top=v(-279.4f,8.6f,-313.7f);var rotation=Quaternion.LookRotation(v(3.8000000000000114f,0,-1.6999999999999886f));cottage(root,top,2.8f,3f,rotation);}
            {var top=v(-276f,10.15f,-316f);var rotation=Quaternion.LookRotation(v(3.3999999999999773f,0,-2.3000000000000114f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.4f,length=3f,rotation=rotation,kind="Chocolate",mantle=true};factory.Invoke(null,new object[]{step,root,12,true});}
            {var top=v(-272.8f,10.85f,-319.5f);var rotation=Quaternion.LookRotation(v(3.1999999999999886f,0,-3.5f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.35f,length=2.65f,rotation=rotation,kind="Wafer",mantle=false};factory.Invoke(null,new object[]{step,root,13,true});}
            {var top=v(-268.7f,11.15f,-321.1f);var rotation=Quaternion.LookRotation(v(4.100000000000023f,0,-1.6000000000000227f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=1.55f,length=2f,rotation=rotation,kind="Chocolate",mantle=false};factory.Invoke(null,new object[]{step,root,14,true});}
            {var top=v(-266.2f,11.85f,-323.6f);var rotation=Quaternion.LookRotation(v(2.5f,0,-2.5f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.35f,length=2.35f,rotation=rotation,kind="Cookie",mantle=false};factory.Invoke(null,new object[]{step,root,15,true});}
            {var top=v(-264.1f,13.4f,-327f);var rotation=Quaternion.LookRotation(v(2.099999999999966f,0,-3.3999999999999773f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.4f,length=3f,rotation=rotation,kind="Chocolate",mantle=true};factory.Invoke(null,new object[]{step,root,16,true});}
            {var top=v(-260.2f,14.35f,-329f);var rotation=Quaternion.LookRotation(v(3.900000000000034f,0,-2f));var step=new GirlsFall.SweetsAthletic.Editor.SweetsAthleticPilot.Step{top=top,width=2.35f,length=2.65f,rotation=rotation,kind="Chocolate",mantle=false};factory.Invoke(null,new object[]{step,root,17,true});}
            var placard=group("Risk route trail marker",root);placard.position=v(-316.55f,.95f,-298.15f);
            var marker=box(placard,"Chocolate sign",v(-316.55f,.95f,-298.15f),v(2.12f,.53f,.16f),trim);UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
            var stick=box(placard,"Wafer sign post",v(-316.55f,.35f,-298.15f),v(.16f,.72f,.16f),cookie);UnityEngine.Object.DestroyImmediate(stick.GetComponent<Collider>());
            var label=group("RISK to M0",placard);label.position=v(-316.55f,.97f,-298.245f);
            var textMesh=label.gameObject.AddComponent<TextMesh>();textMesh.text="RISK  /  M0";textMesh.anchor=TextAnchor.MiddleCenter;textMesh.alignment=TextAlignment.Center;textMesh.fontSize=64;textMesh.characterSize=.065f;textMesh.color=new Color(1,.87f,.64f);placard.rotation=Quaternion.Euler(0,68,0);
            save();
        }

        private static void PlaceAtM0() {
            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath) return;
            var motor = Object.FindFirstObjectByType<PrototypePlayerMotor>();
            if (!motor) return;
            motor.Teleport(new Vector3(-252.73f, 15.15f, -322.42f), Quaternion.identity);
            var camera = Camera.main ? Camera.main.GetComponent<ThirdPersonOrbitCamera>() : null;
            if (!camera) return;
            camera.ApplyLook(new Vector2(Mathf.DeltaAngle(camera.Yaw, 35) / camera.Sensitivity, 0));
            camera.SnapToTarget();
        }
    }
}
