using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using OnlyUpPrototype;

namespace GirlsFall.MysteryTower.Editor {
// Editor-only generator. No gameplay controller or shared layout is modified.
public static class MysteryTowerGraybox {
 public const string Folder="Assets/GirlsFall/Areas/CandyKingdom/MysteryTower";
 public const string ScenePath=Folder+"/Scenes/CandyKingdom_MysteryTower_M0_M7.unity";
 public const string RootName="MysteryTower_M0_M7";
 public sealed class Step {
  public Vector3 top; public float width=3.2f,length=2.6f; public Quaternion rotation=Quaternion.identity;
  public string name; public bool mantle; public string kind="Cookie";
 }
 public sealed class Course {public string id;public List<Step> steps=new List<Step>();}
 static Vector3 V(float x,float y,float z){return new Vector3(x,y,z);}
 public static Vector3 M0=V(-252.729507f,15,-322.423492f),M1=V(-244,18,-296),M2=V(-245,20,-280),M3=V(-270,24,-263),M4=V(-241,30,-248),M5=V(-222,27,-240),M6=V(-190,32,-252),M7=V(-241,38,-235),Receiver=V(-172,35,-230);
 public static Vector3 Flat(Vector3 p){return Vector3.ProjectOnPlane(p,Vector3.up);}
 static Course Chain(string id,Vector3[] nodes,bool narrow=false,bool mantles=true){
  var c=new Course{id=id};c.steps.Add(new Step{top=nodes[0],name=id+"_000_Entry",width=narrow?2:4.2f,length=narrow?2.6f:3.2f});
  for(int seg=1;seg<nodes.Length;seg++){
   Vector3 a=nodes[seg-1],b=nodes[seg],dir=Flat(b-a).normalized;float rise=b.y-a.y;
   int n=Mathf.Max(2,Mathf.CeilToInt(Flat(b-a).magnitude/3.35f));
   var climb=new HashSet<int>();
   if(mantles&&rise>=2.5f)climb.Add(Mathf.Max(2,n/2));
   if(narrow&&rise>3){climb.Clear();int count=Mathf.Min(n-1,Mathf.FloorToInt(rise/1.55f));for(int i=1;i<=count;i++)climb.Add(i);}
   float ordinary=(rise-climb.Count*1.55f)/(n-climb.Count);float y=a.y;
   for(int j=1;j<=n;j++){
    y+=climb.Contains(j)?1.55f:ordinary;Vector3 p=Vector3.Lerp(a,b,(float)j/n);p.y=j==n?b.y:y;
    var st=new Step{top=p,name=id+"_"+c.steps.Count.ToString("000")+(j==n?"_Room":""),rotation=Quaternion.LookRotation(dir),width=narrow?1.5f:3.2f,length=narrow?2.45f:2.6f,mantle=climb.Contains(j),kind=climb.Contains(j)?"Chocolate":j%3==0?"Wafer":"Cookie"};
    if(j==n){st.width=narrow?3:4.2f;st.length=3.2f;}
    if(st.mantle){st.width=narrow?1.65f:3.5f;st.length=3;}
    c.steps.Add(st);
   }
  }return c;
 }
 public static List<Course> Plan(){
  var normal=Chain("01_Normal",new[]{M0,V(-240,16,-320),V(-233,17,-307),M1,M2,M3,M4,M5,M6,V(-190,34,-236),V(-205,35.5f,-222),M7});
  var hard=Chain("02_Hard",new[]{M3,V(-262,32,-244),M7},true);
  hard.steps[hard.steps.Count-2].top.y=M7.y;
  var hidden=Chain("04_Hidden",new[]{M3,V(-274,27,-245),V(-270,30,-229),V(-255,33,-219),V(-238,36,-219),M7});
  var dead=Chain("03_Lookout",new[]{M4,V(-237,30.35f,-253),V(-234,31,-258)},false,false);
  var recovery=Chain("05_ReceiverReturn",new[]{Receiver,V(-182,35,-230),V(-190,35,-222),V(-205,35.5f,-222)},false,false);
  return new List<Course>{normal,hard,dead,hidden,recovery};
 }
 static Material Mat(string n,Color c,float smooth=.25f){
  string p=Folder+"/Materials/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m)return m;
  m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);AssetDatabase.CreateAsset(m,p);return m;
 }
 static Material chocolate,cream,biscuit,pink,mint,blue,gold;
 static GameObject Box(string name,Vector3 pos,Vector3 size,Transform par,Material mat,bool collision=true,Quaternion? rot=null){
  var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(par,false);g.transform.position=pos;g.transform.localScale=size;if(rot.HasValue)g.transform.rotation=rot.Value;g.GetComponent<Renderer>().sharedMaterial=mat;
  if(!collision)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
 }
 static Transform Group(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
 static void Platform(Step s,Transform par){
  var g=Group(s.name+(s.mantle?"_Mantle155":""),par);g.position=s.top;g.rotation=s.rotation;
  Box("Walkable_"+s.kind,s.top-Vector3.up*.35f,new Vector3(s.width,.7f,s.length),g,s.kind=="Chocolate"?chocolate:biscuit,true,s.rotation);
  // Icing only at the rim: no invisible collider fills the jump gaps.
  foreach(float sign in new[]{-1f,1f})Box("Icing_edge",s.top+s.rotation*new Vector3(sign*(s.width/2-.09f),-.025f,0),new Vector3(.14f,.08f,s.length-.1f),g,cream,false,s.rotation);
  if(s.kind=="Chocolate")for(int x=0;x<3;x++)for(int z=0;z<2;z++)Box("Chocolate_tile",s.top+s.rotation*new Vector3((x-1)*s.width/3,.025f,(z-.5f)*s.length/2),new Vector3(s.width/3-.08f,.06f,s.length/2-.08f),g,chocolate,false,s.rotation);
  if(s.kind=="Cookie")for(int i=0;i<4;i++)Box("Chocolate_chip",s.top+s.rotation*new Vector3((i%2-.5f)*s.width*.5f,.025f,(i/2-.5f)*s.length*.5f),new Vector3(.18f,.035f,.18f),g,chocolate,false,s.rotation);
 }
 static bool RouteClear(Vector3 p,Vector3 size,List<Course> courses){
  // Remove facade cells within walking/head clearance of ANY candidate route.
  Bounds box=new Bounds(p,size+Vector3.one*.1f);
  foreach(var c in courses)for(int i=0;i<c.steps.Count;i++){
   var s=c.steps[i];var clearance=new Bounds(s.top+Vector3.up*1.65f,new Vector3(Mathf.Max(4,s.width+.6f),3.7f,Mathf.Max(4,s.length+.6f)));
   if(box.Intersects(clearance))return true;
   if(i>0)for(int j=1;j<6;j++){var q=Vector3.Lerp(c.steps[i-1].top,s.top,j/6f);if(box.Intersects(new Bounds(q+Vector3.up*1.7f,new Vector3(3.8f,3.8f,3.8f))))return true;}
  }return false;
 }
 static void Facade(string name,float x,float z,float w,float depth,float height,Transform par,List<Course> courses){
  var group=Group(name,par);float bottom=0;
  // Chocolate masonry: openings are actually absent, not covered by a box collider.
  for(int side=0;side<4;side++){
   bool alongX=side<2;float span=alongX?w:depth;int count=Mathf.CeilToInt(span/3f);float stride=span/count;
   for(int i=0;i<count;i++)for(float y=bottom+1;y<height;y+=2){
    var p=V(alongX?x-span/2+(i+.5f)*stride:x+(side==2?-w/2:w/2),y,alongX?z+(side==0?-depth/2:depth/2):z-span/2+(i+.5f)*stride);
    var size=alongX?V(stride-.045f,1.96f,.55f):V(.55f,1.96f,stride-.045f);
    if(RouteClear(p,size,courses))continue;
    Box("Chocolate_wall_"+side+"_"+i+"_"+y,p,size,group,chocolate);
   }
  }
  // Small icing caps along parapets; do not create a full safety roof.
  for(int i=0;i<Mathf.CeilToInt(w/3);i++)Box("Cream_roof_rim",V(x-w/2+1.5f+i*3,height+.12f,z+depth/2),V(2.9f,.25f,.85f),group,cream);
 }
 static void Bay(string name,Vector3 center,Transform parent,List<Course> courses,bool indoor){
  var group=Group(name,parent);
  if(indoor){
   // Offset screens and a raised ceiling make a room rather than a decorated path.
   for(int side=0;side<2;side++){
    var p=center+new Vector3(side==0?-4.8f:4.8f,3.5f,0);var size=V(.55f,7,10);
    if(!RouteClear(p,size,courses))Box("Side_screen",p,size,group,chocolate);
   }
   if(name=="M4_Atrium")foreach(float sign in new[]{-1f,1f})Box("Atrium_roof_edge",center+V(sign*4.4f,7,0),V(1.2f,.5f,10),group,cream);
   else Box("Ceiling",center+V(0,7,0),V(10,.5f,10),group,cream);
  }
  // A fixed offset viewpoint helps discover the next window; no arrows.
  Box("Window_sill_hint",center+V(-2.5f,.06f,-1.7f),V(.6f,.08f,.6f),group,gold,false);
 }
 static void OptimizeFacade(Transform group){
  Physics.SyncTransforms();
  var boxes=group.GetComponentsInChildren<BoxCollider>();
  var columns=boxes.GroupBy(c=>c.bounds.center.x.ToString("F3")+","+c.bounds.center.z.ToString("F3")+","+c.bounds.size.x.ToString("F3")+","+c.bounds.size.z.ToString("F3"));
  var ranges=new List<Bounds>();
  foreach(var column in columns){Bounds run=new Bounds();bool started=false;foreach(var c in column.OrderBy(c=>c.bounds.min.y)){var b=c.bounds;if(started&&b.min.y<=run.max.y+.06f){run.Encapsulate(b);}else{if(started)ranges.Add(run);run=b;started=true;}}if(started)ranges.Add(run);}
  foreach(var c in boxes)UnityEngine.Object.DestroyImmediate(c);
  foreach(var b in ranges){var g=Group("Merged_wall_collision",group);g.position=b.center;g.gameObject.AddComponent<BoxCollider>().size=b.size;}
  BakeVisuals(group);
 }
 static void BakeVisuals(Transform group){
  System.IO.Directory.CreateDirectory(Folder+"/GeneratedMeshes");
  foreach(var batch in group.GetComponentsInChildren<MeshRenderer>().GroupBy(r=>r.sharedMaterial).ToArray()){
   var filters=batch.Select(r=>r.GetComponent<MeshFilter>()).ToArray();var combines=filters.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=group.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray();
   var mesh=new Mesh();mesh.name=group.name+"_"+batch.Key.name;mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.CombineMeshes(combines);
   string path=Folder+"/GeneratedMeshes/"+mesh.name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved){EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);mesh=saved;}else AssetDatabase.CreateAsset(mesh,path);
   var output=Group("Batched_"+batch.Key.name,group);output.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;output.gameObject.AddComponent<MeshRenderer>().sharedMaterial=batch.Key;
   foreach(var f in filters){if(f.GetComponent<Collider>()){UnityEngine.Object.DestroyImmediate(f.GetComponent<MeshRenderer>());UnityEngine.Object.DestroyImmediate(f);}else UnityEngine.Object.DestroyImmediate(f.gameObject);}
  }
 }
 static void Guard(){if(EditorApplication.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Stop Play and open only the MysteryTower M0_M7 test scene.");}
 static void DisableOld(){
  string stage="CandyKingdom_Area01_Graybox/Stage_1_お菓子の街/";
  foreach(string p in new[]{"S1_Fork1_RISK","S1_Fork2_SAFE","S1_Fork2_RISK","S1_Fork3_SAFE","S1_Fork3_RISK","Recovery_To_S1"}){var g=GameObject.Find(stage+p);if(g)g.SetActive(false);}
  // Preserve Fork1 replacement and B/C as the playable approach to M0.
  var trial=GameObject.Find("SweetsAthletic_Pilot_S1_Fork2");if(trial)trial.SetActive(false);
  var first=GameObject.Find(stage+"S1_Fork1_SAFE");if(first)first.SetActive(false);
 }
 [MenuItem("Tools/Girls Fall/Mystery Tower/1 - Rebuild M0-M7 Test Scene")]
 public static void Build(){
  Guard();var old=GameObject.Find(RootName);if(old)UnityEngine.Object.DestroyImmediate(old);
  DisableOld();
  chocolate=Mat("Chocolate",new Color(.27f,.135f,.10f));cream=Mat("Cream",new Color(1,.91f,.76f));biscuit=Mat("Biscuit",new Color(.78f,.48f,.25f));pink=Mat("Strawberry",new Color(.88f,.48f,.62f));mint=Mat("Mint",new Color(.43f,.72f,.66f));blue=Mat("Sky",new Color(.42f,.62f,.82f));gold=Mat("Clue",new Color(1,.73f,.27f));
  var root=Group(RootName,null);root.gameObject.AddComponent<GirlsFall.CandyAreaGraybox.GrayboxStageSurface>().stage=1;var courses=Plan();
  foreach(var c in courses){var g=Group(c.id,root);for(int i=0;i<c.steps.Count;i++)if(!(c.id=="05_ReceiverReturn"&&c.steps[i].top.x>=-180&&c.steps[i].top.z>=-238))Platform(c.steps[i],g);BakeVisuals(g);}
  var clearance=new List<Course>(courses);
  var approach=new Course{id="Existing_A_Clearance"};foreach(var p in GirlsFall.SweetsAthletic.Editor.SweetsAthleticForkOne.Plan())approach.steps.Add(new Step{top=p.top,width=p.width,length=p.length});clearance.Add(approach);
  var entrances=AssetDatabase.LoadAssetAtPath<GirlsFall.RecoveryPhaseOne.RecoveryPhaseOneLayout>(GirlsFall.RecoveryPhaseOne.Editor.RecoveryPhaseOneBuilder.DataPath);
  foreach(var entrance in entrances.courses){var c=new Course{id="Existing_"+entrance.letter+"_Clearance"};for(int i=0;i<entrance.points.Length;i++)c.steps.Add(new Step{top=entrance.points[i],width=entrance.widths[i],length=entrance.widths[i]});clearance.Add(c);}
  var shell=Group("Architecture_Openings_AreReal",root);
  Facade("South_CookieWorkshop",-250,-311,23,25,22,shell,clearance);
  Facade("West_Workshop",-280,-267,19,28,30,shell,clearance);
  Facade("Central_ChocolateTower",-242,-246,40,42,42,shell,clearance);
  Facade("East_CakeAnnex",-186,-254,22,20,32,shell,clearance);
  foreach(Transform facade in shell)OptimizeFacade(facade);
  Bay("M1_Interior",M1,shell,courses,true);Bay("M4_Atrium",M4,shell,courses,true);Bay("M6_Exterior",M6,shell,courses,false);Bay("M7_UpperWindow",M7,shell,courses,true);
  // Icing entrance screens: carve genuine openings, do not obstruct the hidden route.
  var h=V(-272,25,-253);if(!RouteClear(h,V(.4f,5,4),courses))Box("Hidden_cream_screen",h,V(.4f,5,4),shell,cream);
  // Blocking wall at lookout makes the end legible; it is not a climbable upper shortcut.
  Box("Lookout_dead_end_wall",V(-230,36,-261),V(.7f,12,5),shell,chocolate);
  // Small architectural bulkheads hide upper paths from ground-level forward view.
  Box("M0_Sightline_Bulkhead",V(-260,22,-309),V(9,14,.7f),shell,pink);
  Box("UpperWindow_GoldenLintel",M7+V(0,2.8f,-2),V(3.4f,.16f,.2f),shell,gold,false);
  // Guard the pause boundary with a wall, not a route to M8 or S2.
  // No blocking stop wall: it would intersect the hidden route into the upper window.
  // All other old stage geometry is retained in the copied scene, unchanged.
  Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(root.gameObject.scene);EditorSceneManager.SaveScene(root.gameObject.scene);AssetDatabase.SaveAssets();
  Selection.activeGameObject=root.gameObject;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(V(-239,24,-268),Quaternion.Euler(27,30,0),100);
 }
 [MenuItem("Tools/Girls Fall/Mystery Tower/2 - Open M0-M7 Test Scene")]
 public static void Open(){if(EditorApplication.isPlaying)throw new Exception("Stop Play first");if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;EditorSceneManager.OpenScene(ScenePath);}
 [MenuItem("Tools/Girls Fall/Mystery Tower/3 - Play from M0")]
 public static void PlayM0(){Guard();BeginPlay(M0);}
 [MenuItem("Tools/Girls Fall/Mystery Tower/4 - Play from Original Start A")]
 public static void PlayA(){Guard();BeginPlay(V(-320,.13f,-300));}
 static void BeginPlay(Vector3 p){
  if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save the test scene before Play");
  SessionState.SetString("MysteryTower.RestorePlayStart",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));SessionState.SetString("MysteryTower.PlayPosition",JsonUtility.ToJson(p));
  SessionState.SetBool("MysteryTower.LaunchPending",true);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);EditorApplication.isPlaying=true;
 }
 [InitializeOnLoadMethod]static void Register(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
 static void Changed(PlayModeStateChange state){
  if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("MysteryTower.LaunchPending",false)){
   EditorApplication.delayCall+=()=>{if(!EditorApplication.isPlaying)return;var m=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();if(m){m.Teleport(JsonUtility.FromJson<Vector3>(SessionState.GetString("MysteryTower.PlayPosition","{}"))+Vector3.up*.2f,Quaternion.identity);var c=Camera.main?Camera.main.GetComponent<ThirdPersonOrbitCamera>():null;if(c)c.SnapToTarget();}};
  }
  if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool("MysteryTower.LaunchPending",false)){
   string p=SessionState.GetString("MysteryTower.RestorePlayStart","");EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(p)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(p);SessionState.SetBool("MysteryTower.LaunchPending",false);
  }
 }
}
}

