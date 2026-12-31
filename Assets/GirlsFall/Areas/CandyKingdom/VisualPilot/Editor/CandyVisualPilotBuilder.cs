using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using OnlyUpPrototype;
namespace GirlsFall.CandyAreaGraybox.Editor {
[InitializeOnLoad] public static class CandyVisualPilotBuilder {
 public const string Root="Assets/GirlsFall/Areas/CandyKingdom/VisualPilot";
 public const string ScenePath=Root+"/Scenes/CandyKingdom_Stage1_VisualPilot.unity";
 static CandyVisualPilotSettings settings;static CandyAreaLayout layout;static Dictionary<string,GameObject> kit=new Dictionary<string,GameObject>();static Dictionary<string,Material> materials=new Dictionary<string,Material>();
 static Transform visuals;static int changedFoot;
 static CandyVisualPilotBuilder(){EditorApplication.playModeStateChanged+=OnPlay;}
 static void OnPlay(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool("VP.Override",false))return;string old=SessionState.GetString("VP.PreviousStart","");EditorApplication.delayCall+=()=>EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(old)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(old);SessionState.SetBool("VP.Override",false);}
 static Transform Group(string name,Transform parent){var g=new GameObject(name);if(parent)g.transform.SetParent(parent,false);return g.transform;}
 static string PathOf(Transform t){return t.parent?PathOf(t.parent)+"/"+t.name:t.name;}
 static string ColliderSignature(Collider c){
  string s=PathOf(c.transform)+"|"+c.GetType().Name+"|"+c.enabled+"|"+c.isTrigger+"|"+c.gameObject.layer+"|"+c.transform.localToWorldMatrix.ToString("F5");
  var box=c as BoxCollider;if(box)s+="|"+box.center.ToString("F5")+"|"+box.size.ToString("F5");
  var mesh=c as MeshCollider;if(mesh)s+="|"+AssetDatabase.GetAssetPath(mesh.sharedMesh)+"|"+(mesh.sharedMesh?mesh.sharedMesh.name:"")+"|"+mesh.convex;
  var capsule=c as CapsuleCollider;if(capsule)s+="|"+capsule.center.ToString("F5")+"|"+capsule.height+"|"+capsule.radius+"|"+capsule.direction;
  var cc=c as CharacterController;if(cc)s+="|"+cc.center.ToString("F5")+"|"+cc.height+"|"+cc.radius+"|"+cc.stepOffset+"|"+cc.slopeLimit;
  return s;
 }
 static IEnumerable<Transform> All(){return SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true));}
 static string[] ExistingColliders(){return All().Where(t=>!t.GetComponentsInParent<Transform>(true).Any(p=>p.name=="Stage1_VisualPilot_Art")).SelectMany(t=>t.GetComponents<Collider>()).Select(ColliderSignature).OrderBy(x=>x,StringComparer.Ordinal).ToArray();}
 static Material Mat(string name,Color col,float smooth=.25f,string texture=null){
  string path=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(AssetDatabase.LoadAssetAtPath<Material>(CandyAreaBuilder.Root+"/Materials/Cream.mat"));m.name=name;AssetDatabase.CreateAsset(m,path);}
  m.color=col;m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);m.enableInstancing=true;
  m.SetTexture("_BaseMap",texture==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+texture+".png"));m.mainTextureScale=Vector2.one;
  EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);materials[name]=m;return m;
 }
 static void Prepare(){
  var sp=Root+"/Data/Stage1VisualSettings.asset";settings=AssetDatabase.LoadAssetAtPath<CandyVisualPilotSettings>(sp);if(!settings){settings=ScriptableObject.CreateInstance<CandyVisualPilotSettings>();AssetDatabase.CreateAsset(settings,sp);}
  foreach(var name in new[]{"SpongeSurface_512","BiscuitSurface_512"}){string p=Root+"/Textures/"+name+".png";var ti=(TextureImporter)AssetImporter.GetAtPath(p);ti.maxTextureSize=512;ti.textureType=TextureImporterType.Default;ti.wrapMode=TextureWrapMode.Repeat;ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.anisoLevel=4;ti.SaveAndReimport();}
  materials.Clear();kit.Clear();Mat("Sponge",settings.sponge,.18f,"SpongeSurface_512");Mat("Biscuit",new Color(.78f,.51f,.27f),.14f,"BiscuitSurface_512");Mat("Cream",settings.cream,.35f);Mat("Pink",settings.pink,.35f);Mat("Chocolate",new Color(.29f,.125f,.07f),.5f);Mat("Mint",new Color(.53f,.81f,.69f),.38f);Mat("Lavender",new Color(.73f,.59f,.88f),.38f);Mat("Blue",new Color(.52f,.77f,.94f),.45f);Mat("Berry",new Color(.88f,.19f,.30f),.35f);Mat("Leaf",new Color(.31f,.57f,.34f),.25f);Mat("Gold",new Color(1,.77f,.34f),.4f);
  Mat("RiskIcing",new Color(1f,.66f,.40f),.35f);Mat("Ground",new Color(.84f,.65f,.41f),.13f,"BiscuitSurface_512");Mat("WaferPath",new Color(.73f,.46f,.24f),.18f,"BiscuitSurface_512");
  foreach(var name in new[]{"SpongeSurface_512","BiscuitSurface_512"}){string p=Root+"/Textures/"+name+"_Normal.png";var ti=(TextureImporter)AssetImporter.GetAtPath(p);ti.textureType=TextureImporterType.NormalMap;ti.maxTextureSize=512;ti.wrapMode=TextureWrapMode.Repeat;ti.SaveAndReimport();foreach(var mat in materials.Values.Where(m=>m.mainTexture&&m.mainTexture.name==name)){mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(p));mat.SetFloat("_BumpScale",.28f);mat.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(mat);AssetDatabase.SaveAssetIfDirty(mat);}}
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/CandyVisualPilotKit.fbx");
  foreach(var f in model.GetComponentsInChildren<MeshFilter>()){
   string name=f.name,mp=Root+"/Models/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(mp);
   {var mesh=UnityEngine.Object.Instantiate(f.sharedMesh);mesh.name=name;var matrix=f.transform.localToWorldMatrix;mesh.vertices=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var nm=matrix.inverse.transpose;mesh.normals=mesh.normals.Select(v=>nm.MultiplyVector(v).normalized).ToArray();if(matrix.determinant<0)for(int k=0;k<mesh.subMeshCount;k++){var ts=mesh.GetTriangles(k);for(int j=0;j<ts.Length;j+=3){int x=ts[j];ts[j]=ts[j+2];ts[j+2]=x;}mesh.SetTriangles(ts,k);}mesh.RecalculateBounds();mesh.RecalculateTangents();if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);AssetDatabase.SaveAssetIfDirty(old);}else{AssetDatabase.CreateAsset(mesh,mp);old=mesh;}} 
   var g=new GameObject(name);g.AddComponent<MeshFilter>().sharedMesh=old;g.AddComponent<MeshRenderer>().sharedMaterials=f.GetComponent<MeshRenderer>().sharedMaterials.Select(m=>materials[m.name.Replace("GFV_","")]).ToArray();
   kit[name]=PrefabUtility.SaveAsPrefabAsset(g,Root+"/Prefabs/"+name+".prefab");UnityEngine.Object.DestroyImmediate(g);
  }
 }
 static GameObject Place(string kind,string name,Vector3 position,Vector3 size,Quaternion rotation,Transform parent=null){
  var g=(GameObject)PrefabUtility.InstantiatePrefab(kit[kind],parent?parent:visuals);g.name=name;var b=g.GetComponent<MeshFilter>().sharedMesh.bounds;g.transform.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);g.transform.rotation=rotation;g.transform.position=position-rotation*Vector3.Scale(b.center,g.transform.localScale);PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);return g;
 }
 static void ColorVariant(GameObject g,Material replacement){var r=g.GetComponent<MeshRenderer>();var slots=r.sharedMaterials;for(int i=0;i<slots.Length;i++)if(slots[i].name=="Pink")slots[i]=replacement;r.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
 static Vector3 Flat(Vector3 v){v.y=0;return v.normalized;}
 static bool Clear(Vector3 at,float radius,float height){return !layout.paths.SelectMany(p=>p.walk.Concat(p.jumps)).Any(p=>new Vector2(p.x-at.x,p.z-at.z).magnitude<radius&&p.y>at.y-2.5f&&p.y<at.y+height+2.5f);}
 static void Curtains(Transform foot,float depth){
  var size=foot.lossyScale;float x=size.x,z=size.z;var up=foot.up;var top=foot.position+up*size.y*.5f;float drop=Mathf.Min(depth,size.y*.38f);
  foreach(int side in new[]{-1,1}){
   var pos=top+foot.forward*side*(z/2+.012f)-up*drop*.5f;
   Place("IcingCurtain","Icing_Edge",pos,new Vector3(x*.94f,drop,.035f),foot.rotation*Quaternion.Euler(0,side==1?0:180,0));
  }
 }
 static void SkinRoutes(){
  var paths=layout.paths.Where(p=>p.stage==1&&p.fork==1&&!p.recovery).ToArray();
  foreach(var path in paths){
   var parent=All().First(t=>t.name==path.id);foreach(var inset in parent.Cast<Transform>().Where(t=>t.name=="LandingInset"))inset.GetComponent<Renderer>().sharedMaterial=materials[path.hard?"RiskIcing":"Blue"];var ribbon=parent.Find("Continuous_Roof_Ledge_Bridge");if(ribbon)ribbon.GetComponent<Renderer>().sharedMaterial=materials["WaferPath"];
   foreach(var foot in parent.Cast<Transform>().Where(t=>t.name.StartsWith("Roof_Awning_")).ToArray()){
    int index=int.Parse(foot.name.Substring("Roof_Awning_".Length));string kind=index%3==1?"BiscuitBlock":"LayeredCake";
    Place(kind,"S1_"+path.id+"_"+foot.name,foot.position,foot.lossyScale,foot.rotation);foot.GetComponent<Renderer>().enabled=false;Curtains(foot,.7f);changedFoot++;
   }
   foreach(var mass in parent.Cast<Transform>().Where(t=>t.name=="Cake_House_Mass").ToArray()){
    Place("LayeredCake","Sponge_Cliff_Section",mass.position,mass.lossyScale,mass.rotation);mass.GetComponent<Renderer>().enabled=false;Curtains(mass,2.7f);
    var top=mass.GetComponent<Collider>().bounds.max.y;var side=mass.right;var center=mass.position;center.y=top;
    // Piped details are on the outer part of the broad catch roof, away from route and return ramp.
    for(int i=0;i<3;i++){var at=center+side*(i-1)*7-mass.forward*5;if(Clear(at,3.5f,4)){Place("WhippedCream","Cliff_Whip",at+Vector3.up*1.2f,new Vector3(3,2.4f,3),Quaternion.Euler(0,i*75,0));Place("Strawberry","Cliff_Berry",at+Vector3.up*3.1f,new Vector3(1.4f,1.8f,1.4f),Quaternion.Euler(0,i*100,0));}}
   }
  }
  // Add a cream edge below the walk surface, preserving every original vertex and collider.
  var walk=paths.First(p=>!p.hard).walk;
  for(int i=0;i<walk.Length-1;i+=2){if(walk[i].y<2.5f)continue;int end=Mathf.Min(i+2,walk.Length-1);var delta=walk[end]-walk[i];var f=Flat(delta);var side=Vector3.Cross(Vector3.up,f);var center=(walk[i]+walk[end])/2;float length=delta.magnitude;foreach(int sign in new[]{-1,1})Place("IcingCurtain","Wafer_Cream_Edge",center+side*sign*1.81f-Vector3.up*.25f,new Vector3(length,.5f,.025f),Quaternion.LookRotation(side*sign));}
 }
 static void GroundAndTown(){
  var ground=new GameObject("Biscuit_Ground_Surface");ground.transform.SetParent(visuals,false);ground.transform.position=new Vector3(-300,.004f,-330);ground.transform.localScale=new Vector3(180,1,150);
  var mesh=new Mesh{name="GroundSurface"};mesh.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f)};mesh.triangles=new[]{0,2,1,1,2,3};mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};mesh.RecalculateNormals();string gp=Root+"/Models/GroundPatch.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(gp);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);}else AssetDatabase.CreateAsset(mesh,gp);ground.AddComponent<MeshFilter>().sharedMesh=mesh;var gr=ground.AddComponent<MeshRenderer>();var gm=materials["Ground"];gm.shader=Shader.Find("GirlsFall/VisualPilot/BiscuitGround");gm.SetColor("_OriginalColor",AssetDatabase.LoadAssetAtPath<Material>(CandyAreaBuilder.Root+"/Materials/BakedWafer.mat").color);gm.mainTextureScale=new Vector2(180/settings.groundPatternMeters,150/settings.groundPatternMeters);EditorUtility.SetDirty(gm);AssetDatabase.SaveAssetIfDirty(gm);gr.sharedMaterial=gm;
  // Replace two nearby existing visual cottages with the Blender facade while preserving their original colliders.
  foreach(var house in All().Where(t=>t.name.StartsWith("Decor_")&&(t.name.Contains("Cottage"))&&Vector3.Distance(t.position,new Vector3(-320,0,-300))<75).ToArray()){
   if(house.GetComponentsInParent<Transform>().Any(t=>t==visuals))continue;var rs=house.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
   Place("CupcakeCottage","Updated_"+house.name,b.center,b.size,house.rotation);foreach(var r in rs)r.enabled=false;
  }
  var houses=new[]{new Vector3(-339,0,-315),new Vector3(-300,0,-307),new Vector3(-341,0,-340),new Vector3(-287,0,-352)};
  for(int i=0;i<houses.Length;i++){
   var at=houses[i];if(!Clear(at,10,20))continue;var g=Place("CupcakeCottage","Landmark_Cupcake_House",at+Vector3.up*8,new Vector3(13,16,13),Quaternion.LookRotation(Flat(layout.spawn-at)));ColorVariant(g,materials[i%2==0?"Pink":"Blue"]);
   var c=g.AddComponent<CapsuleCollider>();var b=g.GetComponent<MeshFilter>().sharedMesh.bounds;c.direction=1;c.center=b.center;c.height=b.size.y*.86f;c.radius=Mathf.Min(b.size.x,b.size.z)*.44f;
   Place("WhippedCream","House_Cream_Bank",at+new Vector3(7,.8f,0),new Vector3(5,1.6f,4),Quaternion.Euler(0,i*80,0));
  }
  // Broad cake silhouettes flank the first route; no geometry occupies the approach corridor.
  var cakes=new[]{new Vector3(-358,7,-327),new Vector3(-288,10,-375),new Vector3(-222,8,-355)};
  for(int i=0;i<cakes.Length;i++){
   var p=cakes[i];if(!Clear(new Vector3(p.x,0,p.z),16,26))continue;
   var hero=Place("RoundLayerCake","Giant_Layered_Cake",p,new Vector3(24,14+i*3,24),Quaternion.Euler(0,15+i*32,0));hero.AddComponent<MeshCollider>().sharedMesh=hero.GetComponent<MeshFilter>().sharedMesh;
   float top=p.y+(14+i*3)/2;Place("WhippedCream","Giant_Cake_Whip",new Vector3(p.x,top+3,p.z),new Vector3(10,6,10),Quaternion.identity);Place("Strawberry","Giant_Cake_Strawberry",new Vector3(p.x+4,top+6,p.z+2),new Vector3(4,5,4),Quaternion.Euler(0,35,0));
  }
  var rng=new System.Random(settings.seed);int count=Mathf.RoundToInt(settings.sprinkleDensity*180);
  var parts=new Dictionary<Material,List<CombineInstance>>();var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
  for(int i=0;i<count;i++){var p=new Vector3(-356+(float)rng.NextDouble()*115,.025f,-382+(float)rng.NextDouble()*95);if(!Clear(p,3.5f,.3f))continue;var mat=materials[new[]{"Pink","Mint","Lavender","Blue","Gold"}[i%5]];if(!parts.ContainsKey(mat))parts[mat]=new List<CombineInstance>();parts[mat].Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(p,Quaternion.Euler(0,(float)rng.NextDouble()*360,0),new Vector3(.18f,.045f,.055f))});}
  foreach(var pair in parts){var m=new Mesh{name="BatchedSugar"};m.CombineMeshes(pair.Value.ToArray());string p=Root+"/Models/Sugar_"+pair.Key.name+".asset";var previous=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(previous){EditorUtility.CopySerialized(m,previous);UnityEngine.Object.DestroyImmediate(m);m=previous;EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);}else AssetDatabase.CreateAsset(m,p);var g=Group("Batched_Sugar_"+pair.Key.name,visuals);g.gameObject.AddComponent<MeshFilter>().sharedMesh=m;g.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;}
 }
 static void SkyAndDistance(){
  string p=Root+"/Materials/PastelSky.mat";var sky=AssetDatabase.LoadAssetAtPath<Material>(p);if(!sky){sky=new Material(Shader.Find("GirlsFall/VisualPilot/PastelSky"));AssetDatabase.CreateAsset(sky,p);}sky.SetColor("_Sky",new Color(.10f,.36f,.78f));sky.SetColor("_Horizon",new Color(.80f,.87f,.96f));EditorUtility.SetDirty(sky);AssetDatabase.SaveAssetIfDirty(sky);RenderSettings.skybox=sky;
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.72f,.84f,1);RenderSettings.ambientEquatorColor=new Color(.88f,.78f,.78f);RenderSettings.ambientGroundColor=new Color(.43f,.35f,.28f);RenderSettings.fog=true;RenderSettings.fogDensity=.00055f;RenderSettings.fogColor=new Color(.86f,.88f,.96f);
  var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);sun.intensity=settings.sunlight;sun.color=new Color(1,.94f,.86f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(42,145,0);
  var distant=Group("Distant_Visual_Only",visuals);
  for(int i=0;i<7;i++){
   float a=(i/7f)*Mathf.PI*1.4f+Mathf.PI*.55f;var at=new Vector3(-300+Mathf.Cos(a)*450,60+i%3*30,-320+Mathf.Sin(a)*450);
   // Outside the ground's perimeter, silhouettes cannot be mistaken for adjacent route steps.
   if(Mathf.Abs(at.x)<510&&Mathf.Abs(at.z)<510)at.z=-570-i*30;
   Place("CloudBank","Distant_Cloud",at,new Vector3(100,32,65),Quaternion.Euler(0,i*37,0),distant);
   var cake=Place("RoundLayerCake","Distant_Cake_Island",at+Vector3.up*35,new Vector3(48,26,40),Quaternion.Euler(0,i*31,0),distant);ColorVariant(cake,materials[i%2==0?"Lavender":"Mint"]);
   Place("WhippedCream","Distant_Cake_Crown",at+Vector3.up*55,new Vector3(22,16,22),Quaternion.Euler(0,i*70,0),distant);
  }
 }
 [MenuItem("Tools/Girls Fall/Candy Kingdom Visual Pilot/1 - Build Stage 1 Preview")]
 public static void Build(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new Exception("Stop Play and save scene before building preview");
  foreach(var d in new[]{"Models","Textures","Materials","Prefabs","Data","Scenes"})Directory.CreateDirectory(Root+"/"+d);
  Prepare();layout=AssetDatabase.LoadAssetAtPath<CandyAreaLayout>(CandyAreaBuilder.LayoutPath);
  if(File.Exists(ScenePath)){string backup="Backups/VisualPilotRebuild_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity";File.Copy(ScenePath,backup);}
  // Rebuild the preview from the unchanged original; never accumulate extra art on repeat runs.
  EditorSceneManager.OpenScene(CandyAreaBuilder.ScenePath);EditorSceneManager.SaveScene(SceneManager.GetActiveScene(),ScenePath,true);EditorSceneManager.OpenScene(ScenePath);
  var baseline=ExistingColliders();visuals=Group("Stage1_VisualPilot_Art",null);changedFoot=0;SkinRoutes();GroundAndTown();SkyAndDistance();foreach(var r in visuals.GetComponentsInChildren<Renderer>()){if(r.name.Contains("Icing_Edge")||r.name.Contains("Wafer_Cream_Edge")||r.name.Contains("Batched_Sugar")||r.GetComponentsInParent<Transform>().Any(t=>t.name=="Distant_Visual_Only"))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}Physics.SyncTransforms();
  var after=ExistingColliders();if(!baseline.SequenceEqual(after))throw new Exception("Existing colliders changed; refuse to save preview");
  EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
  Directory.CreateDirectory("Library/CandyVisualPilot");File.WriteAllLines("Library/CandyVisualPilot/ColliderBaseline.txt",baseline);File.WriteAllText("Library/CandyVisualPilot/BuildResult.txt","Existing colliders unchanged: "+baseline.Length+"; reskinned jump platforms: "+changedFoot+"; source layout and original scene unchanged");Debug.Log("Visual pilot created: "+changedFoot+" jump platforms; existing colliders preserved");
 }
 [MenuItem("Tools/Girls Fall/Candy Kingdom Visual Pilot/2 - Play Stage 1 Preview")]
 public static void Play(){Launch(false);}
 [MenuItem("Tools/Girls Fall/Candy Kingdom Visual Pilot/3 - Validate Preview Routes")]
 public static void Test(){Launch(true);}
 static void Launch(bool tests){if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new Exception("Stop Play and save first");if(SceneManager.GetActiveScene().path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);SessionState.SetString("VP.PreviousStart",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));SessionState.SetBool("VP.Override",true);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);SessionState.SetBool("CK6.TestPending",tests);EditorApplication.isPlaying=true;}
}
}
