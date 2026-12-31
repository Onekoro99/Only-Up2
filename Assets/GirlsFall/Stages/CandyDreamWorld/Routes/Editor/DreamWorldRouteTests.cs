
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using OnlyUpPrototype;using CandyKingdom.Motion;
namespace GirlsFall.DreamWorldRoutes.Editor {
[InitializeOnLoad] public static class DreamWorldRouteTests{
 static PrototypePlayerMotor motor;static CandyMotionDriver motion;static ThirdPersonOrbitCamera camera;static DreamWorldRouteStageData data;static List<string> log;static int passed,failed,steps;
 static DreamWorldRouteTests(){EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=RestorePlayStart;}
 static void RestorePlayStart(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool("DWRoutes.OverrideStart",false))return;var previous=SessionState.GetString("DWRoutes.PreviousPlayStart","");UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(previous)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);SessionState.SetBool("DWRoutes.OverrideStart",false);}
 static void StartPreview(bool test){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play mode first");if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=DreamWorldRouteBuilder.ScenePath)throw new Exception("Open route preview");SessionState.SetString("DWRoutes.PreviousPlayStart",AssetDatabase.GetAssetPath(UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene));SessionState.SetBool("DWRoutes.OverrideStart",true);UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(DreamWorldRouteBuilder.ScenePath);SessionState.SetBool("DWRoutes.TestPending",test);EditorApplication.isPlaying=true;}
 [MenuItem("Tools/Girls Fall/Dream World Routes/3 - Play Route Preview")]
 public static void PlayPreview(){StartPreview(false);}
 [MenuItem("Tools/Girls Fall/Dream World Routes/2 - Validate Routes In Play Mode")]
 public static void Run(){StartPreview(true);}
 static void Poll(){if(EditorApplication.isPlaying&&Time.frameCount>1&&SessionState.GetBool("DWRoutes.TestPending",false)){SessionState.SetBool("DWRoutes.TestPending",false);Execute();}}
 static void Check(bool success,string message){log.Add((success?"PASS ":"FAIL ")+message);if(success)passed++;else failed++;}
 static void Step(Vector2 input,bool jump=false){motor.Simulate(input,jump,.02f);steps++;}
 static Vector2 InputToward(Vector3 p){var d=p-motor.transform.position;return new Vector2(d.x,d.z).normalized;}
 static float Horizontal(Vector3 a,Vector3 b){return new Vector2(a.x-b.x,a.z-b.z).magnitude;}
 static bool MoveTo(Vector3 point,out string why){
  int limit=Mathf.CeilToInt(Horizontal(motor.transform.position,point)/3.5f/.02f)*3+150;
  for(int i=0;i<limit;i++){
   if(Horizontal(motor.transform.position,point)<.13f){why="";return true;}
   if(motor.transform.position.y<point.y-1.45f){why="fell below route at "+point.ToString("F2")+" actual "+motor.transform.position.ToString("F2");return false;}
   Step(InputToward(point));
  }why="blocked at "+motor.transform.position.ToString("F2")+" toward "+point.ToString("F2");return false;
 }
 static void Settle(Vector3 point){motor.Teleport(point+Vector3.up*.15f,Quaternion.identity);Physics.SyncTransforms();for(int i=0;i<15;i++)Step(Vector2.zero);motion.ResetTracking();}
 static bool Traverse(RouteSection sec,out string why){
  if(sec.kind=="jump"){
   if(!MoveTo(sec.points[0],out why))return false;
   for(int i=0;i<sec.points.Length-1;i++){
    var d=(sec.points[i+1]-sec.points[i]).normalized;d.y=0;var takeoff=sec.points[i]+d*(sec.width/2-.35f);
    if(!MoveTo(takeoff,out why))return false;
    Step(InputToward(sec.points[i+1]),true);bool airborne=!motor.IsGrounded;bool landed=false;
    for(int j=0;j<90;j++){var input=Horizontal(motor.transform.position,sec.points[i+1])>.12f?InputToward(sec.points[i+1]):Vector2.zero;Step(input);airborne|=!motor.IsGrounded;if(airborne&&motor.IsGrounded){landed=true;break;}}
    if(!landed||Mathf.Abs(motor.transform.position.y-sec.points[i+1].y)>.45f||Horizontal(motor.transform.position,sec.points[i+1])>sec.width/2){why="jump "+(i+1)+" failed at "+motor.transform.position.ToString("F2");return false;}
    if(!MoveTo(sec.points[i+1],out why))return false;
   }why="";return true;
  }
  foreach(var p in sec.points)if(!MoveTo(p,out why))return false;
  if(Mathf.Abs(motor.transform.position.y-sec.points.Last().y)>.6f){why="end height mismatch "+motor.transform.position.ToString("F2");return false;}why="";return true;
 }
 static void Execute(){
  log=new List<string>();passed=failed=steps=0;Directory.CreateDirectory("Library/DreamWorldRoutes");
  try{
   data=AssetDatabase.LoadAssetAtPath<DreamWorldRouteStageData>(DreamWorldRouteBuilder.DataPath);motor=GameObject.Find("model_chara").GetComponent<PrototypePlayerMotor>();motion=motor.GetComponent<CandyMotionDriver>();camera=Camera.main.GetComponent<ThirdPersonOrbitCamera>();
   motor.enabled=false;motion.enabled=false;motor.GetComponent<FallTracker>().enabled=false;camera.enabled=false;camera.transform.rotation=Quaternion.identity;
   var so=new SerializedObject(motor);Check(Mathf.Approximately(so.FindProperty("moveSpeed").floatValue,3.5f)&&Mathf.Approximately(so.FindProperty("jumpSpeed").floatValue,7)&&Mathf.Approximately(so.FindProperty("gravity").floatValue,-20),"Existing motor 3.5m/s, jump 7m/s, gravity -20 preserved");
   var cc=motor.Controller;Check(Mathf.Abs(cc.height-1.889099f)<.001f&&Mathf.Abs(cc.radius-.264473855f)<.001f&&Mathf.Approximately(cc.slopeLimit,45)&&Mathf.Approximately(cc.stepOffset,.25f),"Existing CharacterController dimensions and limits preserved");
   Check(!motor.GetComponent<Animator>().applyRootMotion,"Root motion remains disabled");
   Check(UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).All(b=>b.GetType().Name!="AutoSaveController"),"Preview scene has no progress autosave");
   Settle(data.start);bool full=true;string why="";
   foreach(var sec in data.sections.Where(s=>!s.branch)){
    bool ok=Traverse(sec,out why);Check(ok,"Continuous main route "+sec.id+(ok?"":" : "+why));if(!ok){full=false;break;}
   }
   Check(full,"Start-to-castle continuous traversal without teleport");if(full){var continuousGoal=UnityEngine.Object.FindFirstObjectByType<PrototypeGoal>();continuousGoal.CheckPlayer();Check(continuousGoal.IsReached,"Castle goal reached directly by continuous traversal");}
   if(!full){
    foreach(var sec in data.sections.Where(s=>!s.branch)){Settle(sec.points[0]);bool ok=Traverse(sec,out why);Check(ok,"Isolated section "+sec.id+(ok?"":" : "+why));}
   }
   foreach(var sec in data.sections.Where(s=>s.branch)){Settle(sec.points[0]);bool ok=Traverse(sec,out why);Check(ok,"Walkable detour "+sec.id+(ok?"":" : "+why));}
   foreach(var sec in data.sections.Where(s=>s.kind=="bridge")){
    var mid=sec.points[sec.points.Length/2];var forward=(sec.points.Last()-sec.points.First()).normalized;var side=Vector3.Cross(Vector3.up,forward).normalized;var departure=mid+side*(sec.width/2+1.5f);
    motor.Teleport(departure+Vector3.up*.15f,Quaternion.identity);Physics.SyncTransforms();bool airborne=false,landed=false;for(int i=0;i<250;i++){Step(Vector2.zero);airborne|=!motor.IsGrounded;if(airborne&&motor.IsGrounded){landed=true;break;}}
    float drop=departure.y-motor.transform.position.y;Check(landed&&drop>5&&motor.transform.position.y>0&&Horizontal(motor.transform.position,departure)<.5f,"Fall beside "+sec.id+" lands below without returning to start; drop "+drop.ToString("F1")+"m");var recovery=data.sections.First(s=>s.id=="Recovery_"+sec.id);bool returned=landed&&Traverse(recovery,out why);Check(returned,"Return from "+sec.id+" valley floor to bridge bank without teleport"+(returned?"":" : "+why));
   }
   bool cameraClear=true;foreach(var sec in data.sections.Where(s=>s.kind=="road"&&!s.branch).Where((s,i)=>i%2==0)){
    Settle(sec.points[sec.points.Length/2]);camera.SetZoomDistance(3);camera.SnapToTarget();camera.Tick(.02f);var inside=Physics.OverlapSphere(camera.transform.position,.075f).Any(c=>!c.isTrigger&&c.transform!=motor.transform&&!c.transform.IsChildOf(motor.transform));cameraClear&=!inside;
   }Check(cameraClear,"Camera position avoids solid terrain at sampled ridge viewpoints");
   bool pathsValid=true;foreach(var clip in motor.GetComponent<Animator>().runtimeAnimatorController.animationClips)foreach(var binding in AnimationUtility.GetCurveBindings(clip))if(binding.path!=""&&!motor.transform.Find(binding.path))pathsValid=false;
   Check(pathsValid,"Existing animation curve paths match model hierarchy");
   Settle(data.goal);var goal=UnityEngine.Object.FindFirstObjectByType<PrototypeGoal>();goal.CheckPlayer();Check(goal.IsReached,"Existing PrototypeGoal recognizes castle courtyard");
   motion.Tick(.02f);motor.GetComponent<Animator>().Update(.1f);
   DreamWorldRouteBuilder.Capture("PlayModeCastle",new Vector3(-58,245,180),motor.transform.position+Vector3.up*.8f);
  }catch(Exception e){Check(false,e.ToString());}
  log.Insert(0,"Actual Unity Play-mode Motor + CharacterController: "+passed+" passed, "+failed+" failed; "+steps+" steps at dt=0.02s");
  File.WriteAllLines("Library/DreamWorldRoutes/PlayModeResults.txt",log);SessionState.SetString("DWRoutes.LastTest",passed+" passed, "+failed+" failed");Debug.Log(log[0]);EditorApplication.isPlaying=false;
 }
}
}
