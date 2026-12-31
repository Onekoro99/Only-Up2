using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using OnlyUpPrototype;using GirlsFall.CandyAreaGraybox;
namespace GirlsFall.SweetsAthletic.Editor {
public static class SweetsAthleticPilot {
 public const string Root="Assets/GirlsFall/Areas/CandyKingdom/SweetsAthleticPilot";
 public const string ScenePath=Root+"/Scenes/CandyKingdom_SweetsAthletic_Pilot.unity";
 public const string CourseId="S1_Fork2_SAFE";
 public const string PilotRoot="SweetsAthletic_Pilot_S1_Fork2";
 public const string OldPath="CandyKingdom_Area01_Graybox/Stage_1_お菓子の街/S1_Fork2_SAFE/Continuous_Roof_Ledge_Bridge";
 public class Step {public Vector3 top;public float width,length;public string kind;public bool mantle;public Quaternion rotation;}
 public static Vector3 Flat(Vector3 p){return Vector3.ProjectOnPlane(p,Vector3.up).normalized;}
 public static GrayboxPath Source(){return AssetDatabase.LoadAssetAtPath<CandyAreaLayout>(GirlsFall.CandyAreaGraybox.Editor.CandyAreaBuilder.LayoutPath).paths.First(p=>p.id==CourseId);}
 public static List<Step> Plan(){
  var src=Source();var result=new List<Step>();
  for(int i=0;i<src.walk.Length;i++){var p=src.walk[i];bool mantle=i==16;if(mantle)p.y=src.walk[i-1].y+1.55f;
   string kind=i%8==1||i%8==2?"Candy":i%8==3||i%8==4?"Cookie":i%8==5?"Wafer":"Chocolate";
   if(i==0||i==src.walk.Length-1)kind="Cookie";if(mantle)kind="Chocolate";
   float width=kind=="Candy"?1.8f:2.8f;float length=kind=="Wafer"?3.15f:2.65f;
   if(kind=="Cookie")length=width;if(mantle||i==15){width=3.2f;length=3.2f;}
   var f=Flat(src.walk[Mathf.Min(i+1,src.walk.Length-1)]-src.walk[Mathf.Max(0,i-1)]);
   result.Add(new Step{top=p,width=width,length=length,kind=kind,mantle=mantle,rotation=Quaternion.LookRotation(f)});
  }return result;
 }
 public static List<Step> RiskPlan(){
  var p=Plan();var start=p[21].top;var end=p[29].top;var side=Vector3.Cross(Vector3.up,Flat(end-start));var list=new List<Step>();
  list.Add(p[21]);for(int i=1;i<5;i++){float t=i/5f;var pt=Vector3.Lerp(start,end,t)+side*7.5f*Mathf.Sin(t*Mathf.PI);list.Add(new Step{top=pt,width=1.2f,length=4.5f,kind="Candy",rotation=Quaternion.LookRotation(Flat(pt-list[list.Count-1].top))});}list.Add(p[29]);return list;
 }
 static Material Mat(string name){return AssetDatabase.LoadAssetAtPath<Material>("Assets/CandyKingdom/ArtUpgrade/Materials/"+name+".mat");}
 static GameObject Group(string name,Transform p){var g=new GameObject(name);if(p)g.transform.SetParent(p,false);return g;}
 static GameObject Box(string name,Transform parent,Vector3 center,Vector3 size,Material m,bool collide=false){
  var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=center;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;
  if(!collide)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
 }
 static GameObject Round(string name,Transform parent,Vector3 pos,Vector3 size,Material m){
  var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
 }
 static void FitExisting(string path,Transform parent,Vector3 size,float topOffset){
  var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!asset)throw new Exception("Required prefab missing: "+path);
  var g=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);g.name="ExistingVisual_"+asset.name;
  foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
  g.transform.rotation=Quaternion.identity;var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
  var localCenter=g.transform.InverseTransformPoint(b.center);g.transform.localRotation=Quaternion.identity;g.transform.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
  g.transform.localPosition=-Vector3.Scale(localCenter,g.transform.localScale)+Vector3.up*(topOffset-size.y/2);
 }
 static GameObject Platform(Step s,Transform parent,int index,bool hard=false){
  var g=Group((hard?"RISK_":"SAFE_")+index.ToString("D2")+"_"+(s.mantle?"MantleChocolate":s.kind),parent);
  g.transform.position=s.top;g.transform.rotation=s.rotation;g.AddComponent<GrayboxStageSurface>().stage=1;
  float w=s.width,l=s.length;
  if(s.kind=="Cookie"){
   FitExisting("Assets/GirlsFall/Areas/CandyKingdom/VisualPilot/Prefabs/Cookie.prefab",g.transform,new Vector3(w,.5f,w),0);
   var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);disc.name="Cookie_SolidCollider";disc.transform.SetParent(g.transform,false);disc.transform.localPosition=Vector3.down*.25f;disc.transform.localScale=new Vector3(w,.25f,w);
   UnityEngine.Object.DestroyImmediate(disc.GetComponent<Collider>());UnityEngine.Object.DestroyImmediate(disc.GetComponent<Renderer>());disc.AddComponent<MeshCollider>().sharedMesh=disc.GetComponent<MeshFilter>().sharedMesh;
  }else if(s.kind=="Wafer"){
   FitExisting("Assets/GirlsFall/Stages/CandyDreamWorld/Prefabs/WaferSpan.prefab",g.transform,new Vector3(w,.65f,l),0);
   var c=g.AddComponent<BoxCollider>();c.center=Vector3.down*.325f;c.size=new Vector3(w,.65f,l);
  }else if(s.kind=="Chocolate"){
   Box("Chocolate_body",g.transform,Vector3.down*.37f,new Vector3(w,.74f,l),Mat("SmoothChocolate"));
   // Visible squares share a flush plane; grooves are shallow and do not catch the controller.
   for(int x=0;x<3;x++)for(int z=0;z<3;z++)Box("Chocolate_square",g.transform,new Vector3((x-1)*w/3,.013f,(z-1)*l/3),new Vector3(w/3-.045f,.026f,l/3-.045f),Mat("SmoothChocolate"));
   Box("Cream_filling",g.transform,Vector3.down*.48f,new Vector3(w+.014f,.12f,l+.014f),Mat("WhippedVanilla"));
   var c=g.AddComponent<BoxCollider>();c.center=Vector3.down*.357f;c.size=new Vector3(w,.766f,l);
  }else{
   var candy=Mat(hard?"SkyBlueSugar":index%2==0?"StrawberryPastel":"MintCandy");
   Box("Candy_flat_top",g.transform,Vector3.down*.19f,new Vector3(w,.38f,l-.35f),candy);
   Round("Rounded_end_A",g.transform,new Vector3(0,-.2f,(l-.35f)/2),new Vector3(w,.4f,.38f),candy);
   Round("Rounded_end_B",g.transform,new Vector3(0,-.2f,-(l-.35f)/2),new Vector3(w,.4f,.38f),candy);
   for(int k=0;k<4;k++){var band=Box("Sugar_stripe",g.transform,new Vector3(0,.008f,(k-1.5f)*(l-.5f)/4),new Vector3(w*.99f,.016f,.15f),Mat("WhippedVanilla"));band.transform.localRotation=Quaternion.Euler(0,12,0);}
   var c=g.AddComponent<BoxCollider>();c.center=Vector3.down*.19f;c.size=new Vector3(w,.38f,l-.16f);
  }
  return g;
 }
 static void Sign(Transform parent,Vector3 pos,string message,Color color){
  var g=Group("Route_sign",parent);g.transform.position=pos;var t=g.AddComponent<TextMesh>();t.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/GirlsFall/Fonts/NotoSansCJKjp-Regular.otf");t.fontSize=60;t.characterSize=.035f;t.anchor=TextAnchor.MiddleCenter;t.color=color;t.text=message;g.GetComponent<Renderer>().sharedMaterial=t.font.material;
 }
 [MenuItem("Tools/Girls Fall/Sweets Athletic Pilot/1 - Build or Regenerate (pilot scene only)")]
 public static void Build(){
  if(EditorApplication.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Open pilot scene and stop Play first.");
  var old=GameObject.Find(OldPath);if(!old){var all=Resources.FindObjectsOfTypeAll<Transform>();old=all.First(t=>t.gameObject.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene()&&t.name=="Continuous_Roof_Ledge_Bridge"&&t.parent.name==CourseId).gameObject;}
  var previous=Resources.FindObjectsOfTypeAll<Transform>().Where(t=>t.name==PilotRoot&&t.gameObject.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene()).Select(t=>t.gameObject).FirstOrDefault();if(previous)Undo.DestroyObjectImmediate(previous);
  var root=Group(PilotRoot,null);Undo.RegisterCreatedObjectUndo(root,"Build one sweets athletic pilot");var safe=Group("Safe_CandyChocolateCookieWafer",root.transform);var risk=Group("Optional_NarrowCandyShortcut",root.transform);
  var plan=Plan();for(int i=0;i<plan.Count;i++)Platform(plan[i],safe.transform,i);
  var hard=RiskPlan();for(int i=1;i<hard.Count-1;i++)Platform(hard[i],risk.transform,i,true);
  Sign(root.transform,plan[0].top+Vector3.up*2.8f,"SWEETS ATHLETIC\nジャンプで進む お菓子の足場",new Color(.24f,.12f,.15f));
  Sign(root.transform,plan[21].top+Vector3.up*2.6f,"水色：ダッシュ近道（細い足場）",new Color(.1f,.35f,.48f));
  Physics.SyncTransforms();
  // Keep the original enabled until tests finish; Activate explicitly switches only this instance.
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
 }
 [MenuItem("Tools/Girls Fall/Sweets Athletic Pilot/2 - Activate Tested Replacement")]
 public static void Activate(){if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Pilot scene only");var old=Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.gameObject.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene()&&t.name=="Continuous_Roof_Ledge_Bridge"&&t.parent.name==CourseId);var replacement=Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.name==PilotRoot&&t.gameObject.scene==old.gameObject.scene);Undo.RecordObject(replacement.gameObject,"Enable sweets pilot");replacement.gameObject.SetActive(true);Undo.RecordObject(old.gameObject,"Disable original pilot ledge");old.gameObject.SetActive(false);EditorSceneManager.MarkSceneDirty(old.gameObject.scene);EditorSceneManager.SaveScene(old.gameObject.scene);}
 [MenuItem("Tools/Girls Fall/Sweets Athletic Pilot/Restore Original Ledge")]
 public static void Restore(){if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Pilot scene only");var old=Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.gameObject.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene()&&t.name=="Continuous_Roof_Ledge_Bridge"&&t.parent.name==CourseId);old.gameObject.SetActive(true);var root=GameObject.Find(PilotRoot);if(root)root.SetActive(false);EditorSceneManager.MarkSceneDirty(old.gameObject.scene);EditorSceneManager.SaveScene(old.gameObject.scene);}
public static void Play()
 {
  if(EditorApplication.isPlaying){
   SessionState.SetBool("SweetsPilot.RestartRequested",true);
   EditorApplication.isPlaying=false;
   return;
  }
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling){
   Debug.Log("Play Modeの切り替え中です。完了してからもう一度お試しください。");
   return;
  }
  var target=AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
  if(!target){Debug.LogError("試作Sceneが見つかりません: "+ScenePath);return;}
  string backup="";
  for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++){
   var scene=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
   if(!scene.isLoaded||!scene.isDirty)continue;
   if(string.IsNullOrEmpty(backup)){backup="Backups/SweetsPlay_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);}
   if(!EditorSceneManager.SaveScene(scene,backup+"/Scene_"+i+".unity",true)){
    Debug.LogWarning("未保存Sceneのバックアップに失敗したため、再生を中止しました。編集内容は破棄していません。");
    return;
   }
  }
  SessionState.SetString("SweetsPilot.LastLaunchBackup",backup);
  SessionState.SetBool("SweetsPilot.RestartRequested",false);
  SessionState.SetString("SweetsPilot.OldPlay",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
  // A null start scene plays the current in-memory scene, including unsaved edits.
  EditorSceneManager.playModeStartScene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path==ScenePath?null:target;
  SessionState.SetInt("SweetsPilot.LaunchCount",SessionState.GetInt("SweetsPilot.LaunchCount",0)+1);
  EditorApplication.isPlaying=true;
 }
 [MenuItem("Tools/Girls Fall/Sweets Athletic Pilot/3 - Play from Prototype Entry")]
 public static void PlayFromEntry(){SessionState.SetBool("SweetsPilot.PositionStartA",false);SessionState.SetBool("SweetsPilot.PositionPlayer",true);Play();}
 [InitializeOnLoadMethod]
 static void Initialize()
 {
  EditorApplication.playModeStateChanged-=OnPilotPlayModeChanged;
  EditorApplication.playModeStateChanged+=OnPilotPlayModeChanged;
  if(SessionState.GetBool("SweetsPilot.RestartRequested",false)){EditorApplication.update-=RestartWhenReady;EditorApplication.update+=RestartWhenReady;}
 }
 static void RestartWhenReady()
 {
  if(!SessionState.GetBool("SweetsPilot.RestartRequested",false)){EditorApplication.update-=RestartWhenReady;return;}
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
  EditorApplication.update-=RestartWhenReady;
  SessionState.SetBool("SweetsPilot.RestartRequested",false);
  Play();
 }
 static void OnPilotPlayModeChanged(PlayModeStateChange state)
 {
  if(state==PlayModeStateChange.EnteredEditMode){
   var old=SessionState.GetString("SweetsPilot.OldPlay","#");
   if(old!="#"){
    EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(old)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(old);
    SessionState.EraseString("SweetsPilot.OldPlay");
   }
   if(SessionState.GetBool("SweetsPilot.RestartRequested",false)){
    EditorApplication.update-=RestartWhenReady;
    EditorApplication.update+=RestartWhenReady;
   }
   return;
  }
  if(state!=PlayModeStateChange.EnteredPlayMode)return;
  SessionState.SetInt("SweetsPilot.ObservedLaunch",SessionState.GetInt("SweetsPilot.LaunchCount",0));
  bool startA=SessionState.GetBool("SweetsPilot.PositionStartA",false);
  bool entry=SessionState.GetBool("SweetsPilot.PositionPlayer",false);
  SessionState.SetBool("SweetsPilot.PositionStartA",false);
  SessionState.SetBool("SweetsPilot.PositionPlayer",false);
  if(!startA&&!entry)return;
  EditorApplication.delayCall+=()=>{
   if(!EditorApplication.isPlaying)return;
   var motor=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();
   if(!motor){Debug.LogError("試作Sceneのプレイヤーが見つかりません。");return;}
   var points=startA?SweetsAthleticForkOne.Plan():Plan();
   var forward=Flat(points[1].top-points[0].top);
   motor.Teleport(points[0].top+Vector3.up*.15f,Quaternion.LookRotation(forward));
   if(Camera.main){
    var orbit=Camera.main.GetComponent<ThirdPersonOrbitCamera>();
    if(orbit){
     var settings=new SerializedObject(orbit);
     settings.FindProperty("yaw").floatValue=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
     settings.ApplyModifiedPropertiesWithoutUndo();
     orbit.SnapToTarget();
    }
   }
  };
 }
}
}