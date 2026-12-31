using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using OnlyUpPrototype;

namespace GirlsFall.MysteryTower.Editor {
    [InitializeOnLoad]
    public static class MysteryTowerS1S2 {
        private const string ScenePath = "Assets/GirlsFall/Areas/CandyKingdom/MysteryTower/ExplorationV2/CandyKingdom_MysteryTower_S1_S2.unity";
        private const string Pending = "MysteryTowerS1S2.Pending";
        private const string Previous = "MysteryTowerS1S2.Previous";
        private const string GroundStart = "MysteryTowerS1S2.Ground";

        static MysteryTowerS1S2() {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Tools/Girls Fall/Mystery Tower S1-S2/1 - Open Test Scene")]
        public static void Open() {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path == ScenePath) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Tools/Girls Fall/Mystery Tower S1-S2/2 - Play from M0")]
        public static void PlayM0() => Launch(false);

        [MenuItem("Tools/Girls Fall/Mystery Tower S1-S2/3 - Play from Start A")]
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

        [MenuItem("Tools/Girls Fall/Mystery Tower S1-S2/4 - Rebuild Roof and S2 Link")]
        public static void Rebuild() {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            const string dir="Assets/GirlsFall/Areas/CandyKingdom/MysteryTower/ExplorationV2";
            if(scene.path!=dir+"/CandyKingdom_MysteryTower_S1_S2.unity"||EditorApplication.isPlayingOrWillChangePlaymode)throw new System.Exception("Open V2 in Edit Mode");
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
            System.Action save=()=>{Physics.SyncTransforms();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");AssetDatabase.SaveAssets();};var original=GameObject.Find("MysteryTower_Exploration_V2").transform;
            var old=GameObject.Find("MysteryTower_S1_Upper_Connection");if(old)UnityEngine.Object.DestroyImmediate(old);
            var root=group("MysteryTower_S1_Upper_Connection",null);
            root.gameObject.AddComponent<GirlsFall.CandyAreaGraybox.GrayboxStageSurface>().stage=1;
            var wing=original.Find("Recovery_and_roof_completion/Roof and elevations/Cooling complete side roofs and open M6 deck");
            wing.gameObject.SetActive(false);
            var cooling=group("Cooling roof structural completion",root);
            System.Action<Transform,string,float,float,float,float> gable=(p,n,x,y,z,w)=>{
             float h=w*.5f*Mathf.Tan(24*Mathf.Deg2Rad);
             var mesh=new Mesh();mesh.name=n;
             mesh.vertices=new[]{v(-w*.5f,0,-.25f),v(w*.5f,0,-.25f),v(0,h,-.25f),v(-w*.5f,0,.25f),v(w*.5f,0,.25f),v(0,h,.25f)};
             mesh.triangles=new[]{0,2,1,3,4,5,0,1,4,0,4,3,1,2,5,1,5,4,2,0,3,2,3,5};mesh.RecalculateNormals();mesh.RecalculateBounds();
             string path=dir+"/"+n+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
             if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);}else{saved=mesh;AssetDatabase.CreateAsset(saved,path);}
             var g=group(n,p);g.position=v(x,y,z);g.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=cocoa;g.gameObject.AddComponent<MeshCollider>().sharedMesh=saved;
            };
            System.Action<Transform,string,float,float,float,float,float> cap=(p,n,x,y,z0,z1,w)=>{
             roof(p,x,y,(z0+z1)/2,w,z1-z0+.54f);
             gable(p,n+"_South",x,y,z0,w);gable(p,n+"_North",x,y,z1,w);
            };
            cap(cooling,"Cooling_Continuous_Gable",-195.5f,37.5f,-270,-248,23);
            wall(cooling,"Cooling west eave closure",false,-207,-270,-248,33.75f,37.5f);
            wall(cooling,"Cooling south-side wall infill",false,-207,-270,-263.2f,31,33.75f);
            wall(cooling,"Cooling divider wall infill",false,-207,-258.8f,-254.85f,31,33.75f);
            wall(cooling,"Cooling north-side wall infill",false,-207,-249.15f,-248,31,33.75f);
            wall(cooling,"Cooling maintenance lintel",false,-207,-263.2f,-258.8f,33.26f,33.75f);
            wall(cooling,"Cooling east eave closure",false,-184,-270,-248,30,37.5f);
            wall(cooling,"Cooling south upper closure",true,-270,-207,-184,32,37.5f);
            wall(cooling,"Cooling north clerestory above the roof terrace",true,-248,-207,-184,35.8f,37.5f);
            box(cooling,"Wafer beam across the outdoor terrace threshold",v(-195.5f,35.7f,-248),v(23,.35f,.72f),cream);
            box(cooling,"East terrace parapet",v(-184,31.25f,-243),v(.5f,2.5f,10),cocoa);
            box(cooling,"Icing parapet",v(-184,32.58f,-243),v(.75f,.17f,10),cream);
            System.Action<Transform,string,Vector3,float,float,Material> pad=(p,n,c,w,d,m)=>deck(p,n,c.x,c.y,c.z,w,d,m);
            System.Action<Transform,string,Vector3[]> flight=(p,n,ps)=>{var g=group(n,p);for(int i=1;i<ps.Length;i++){stairs(g,n,ps[i-1],ps[i],3.4f);if(i<ps.Length-1)pad(g,"Turning wafer landing",ps[i],4,4,cookie);}};
            var m8=group("M8_Biscuit_Gallery",root);
            var m9=group("M9_Chocolate_Roof_Tower",root);
            var m10=group("M10_Cookie_Gatehouse",root);
            flight(m8,"M7 eave and inside stair",new[]{v(-240,38,-225.2f),v(-240,39.1f,-217),v(-240,41,-208),v(-246,42,-205),v(-246,43.6f,-199),v(-241,45,-192)});
            pad(m8,"M8 open cookie roof",v(-241,45,-190.2f),7,5,cookie);
            wall(m8,"Gallery west wall",false,-249,-216,-191,34,47);
            wall(m8,"Gallery east wall",false,-232,-216,-191,34,47);
            window(m8,true,-216,-249,-232,34,48,-240,39.1f,6);
            window(m8,true,-191,-249,-232,36,49,-241,44.8f,6);
            cap(m8,"Biscuit_Gallery_Gable",-240.5f,49,-216,-191,17);
            wall(m8,"Gallery west upper eave",false,-249,-216,-191,47,49);
            wall(m8,"Gallery east upper eave",false,-232,-216,-191,47,49);
            foreach(float x in new[]{-248f,-233f})foreach(float z in new[]{-214f,-195f})box(m8,"Open ground wafer support",v(x,17,z),v(2,34,2),trim);
            pad(m9,"M9 first receiving roof",v(-241,45,-182.9f),5,5.5f,cookie);
            flight(m9,"Tower chocolate beam turns",new[]{v(-241,45,-182.9f),v(-247,46.4f,-177),v(-253,47.7f,-174),v(-253,49.3f,-167),v(-248,50.4f,-162),v(-248,52,-155)});
            pad(m9,"M9 north roof",v(-248,52,-153.2f),6.5f,5.6f,cookie);
            wall(m9,"Chocolate tower west",false,-258,-184,-154,37,54.5f);
            wall(m9,"Chocolate tower east",false,-237,-183,-153,37,54.5f);
            window(m9,true,-182,-258,-237,38,54.5f,-242,44.75f,8.6f);
            window(m9,true,-154,-258,-237,40,54.5f,-248,51.8f,7);
            cap(m9,"Chocolate_Tower_Gable",-247.5f,54.5f,-182,-154,21);
            foreach(float x in new[]{-257f,-238f})foreach(float z in new[]{-179f,-158f})box(m9,"Open ground chocolate pier",v(x,18.5f,z),v(2,37,2),trim);
            pad(m10,"Gatehouse cookie arrival",v(-248,52,-146.3f),5.7f,5.4f,cookie);
            flight(m10,"Gatehouse interior to S2 overlook",new[]{v(-248,52,-146.3f),v(-248,53.4f,-139),v(-254,54.5f,-135),v(-262,55.6f,-135),v(-268,57,-129),v(-268,58.1f,-121),v(-270,59.3f,-115.3f)});
            pad(m10,"S1 last cookie sill",v(-270,59.3f,-115.3f),5,4.6f,cookie);
            wall(m10,"Gatehouse west wall",false,-274,-145,-120,43,62.5f);
            wall(m10,"Gatehouse east wall",false,-244,-145,-120,43,62.5f);
            window(m10,true,-145,-274,-244,44,62.5f,-248,51.8f,6);
            window(m10,true,-120,-274,-244,45,62.5f,-268.3f,57.85f,6.2f);
            cap(m10,"Gatehouse_Gable",-259,62.5f,-145,-120,30);
            foreach(float x in new[]{-272f,-246f})foreach(float z in new[]{-142f,-122f})box(m10,"Gatehouse cookie column",v(x,21.5f,z),v(2.1f,43,2.1f),trim);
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
