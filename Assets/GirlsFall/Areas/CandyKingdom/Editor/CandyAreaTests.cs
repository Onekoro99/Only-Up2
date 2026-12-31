
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using OnlyUpPrototype;using CandyKingdom.Motion;
namespace GirlsFall.CandyAreaGraybox.Editor {
[InitializeOnLoad] public static class CandyAreaTests {
 static PrototypePlayerMotor motor;static CandyMotionDriver motion;static ThirdPersonOrbitCamera orbit;static CandyAreaLayout data;static List<string> log;static int passed,failed,steps;
 static CandyAreaTests(){EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=Restore;}
 static void Restore(PlayModeStateChange s){if(s!=PlayModeStateChange.EnteredEditMode||!SessionState.GetBool("CK6.OverrideStart",false))return;string p=SessionState.GetString("CK6.PreviousStart","");EditorApplication.delayCall+=()=>{EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(p)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(p);};SessionState.SetBool("CK6.OverrideStart",false);}
 static void Start(bool tests){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play mode first");if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=CandyAreaBuilder.ScenePath)throw new Exception("Open CandyKingdom_Area01_Graybox first");SessionState.SetString("CK6.PreviousStart",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));SessionState.SetBool("CK6.OverrideStart",true);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(CandyAreaBuilder.ScenePath);SessionState.SetBool("CK6.TestPending",tests);EditorApplication.isPlaying=true;}
 [MenuItem("Tools/Girls Fall/Candy Kingdom Graybox/2 - Validate In Play Mode")] public static void Run(){Start(true);}
 [MenuItem("Tools/Girls Fall/Candy Kingdom Graybox/3 - Play Area")] public static void Play(){Start(false);}
 static void Poll(){if(EditorApplication.isPlaying&&Time.frameCount>1&&SessionState.GetBool("CK6.TestPending",false)){SessionState.SetBool("CK6.TestPending",false);Execute();}}
 static void Check(bool ok,string msg){log.Add((ok?"PASS ":"FAIL ")+msg);if(ok)passed++;else failed++;}
 static float H(Vector3 a,Vector3 b){return new Vector2(a.x-b.x,a.z-b.z).magnitude;}
 static Vector3 Flat(Vector3 v){v.y=0;return v.normalized;}
 static Vector2 InputTo(Vector3 p){var d=p-motor.transform.position;return new Vector2(d.x,d.z).normalized;}
 static void Step(Vector2 v,bool jump=false){motor.Simulate(v,jump,.02f);steps++;}
 static void Settle(Vector3 p){motor.Teleport(p+Vector3.up*.15f,Quaternion.identity);Physics.SyncTransforms();for(int i=0;i<15;i++)Step(Vector2.zero);motion.ResetTracking();}
 static bool Move(Vector3 p,out string why){
  int limit=Mathf.CeilToInt(H(motor.transform.position,p)/3.5f/.02f)*3+150;
  for(int i=0;i<limit;i++){if(H(motor.transform.position,p)<.13f){why="";return true;}if(motor.transform.position.y<p.y-1.45f){why="fell toward "+p.ToString("F2")+" actual "+motor.transform.position.ToString("F2");return false;}Step(InputTo(p));}
  why="blocked toward "+p.ToString("F2")+" actual "+motor.transform.position.ToString("F2");return false;
 }
 static bool Jump(Vector3 p,float width,out string why){
  Step(InputTo(p),true);bool air=!motor.IsGrounded,landed=false;
  for(int i=0;i<115;i++){Step(H(motor.transform.position,p)>.12f?InputTo(p):Vector2.zero);air|=!motor.IsGrounded;if(air&&motor.IsGrounded){landed=true;break;}}
  if(!landed||Mathf.Abs(motor.transform.position.y-p.y)>.48f||H(motor.transform.position,p)>width/2){why="jump to "+p.ToString("F2")+" actual "+motor.transform.position.ToString("F2");return false;}return Move(p,out why);
 }
 static bool Traverse(GrayboxPath p,out string why){
  for(int i=0;i<p.walk.Length;i++){
   if(p.walkJumpStarts!=null&&p.walkJumpStarts.Contains(i)){
    var start=p.walk[i];var target=p.walk[Mathf.Min(i+2,p.walk.Length-1)];var takeoff=start-Flat(target-start)*.18f;
    if(!Move(takeoff,out why)||!Jump(target, p.hard?2:3.6f,out why))return false;i+=2;
   }else if(!Move(p.walk[i],out why))return false;
  }
  if(!Move(p.jumps[0],out why))return false;
  for(int i=0;i<p.jumps.Length-1;i++){
   var next=p.jumps[i+1];var takeoff=p.jumps[i]+Flat(next-p.jumps[i])*(p.widths[i]/2-.55f);
   if(!Move(takeoff,out why)||!Jump(next,p.widths[i+1],out why)){why="core "+i+" "+why;return false;}
  }why="";return true;
 }
 static void Execute(){
  log=new List<string>();passed=failed=steps=0;Directory.CreateDirectory("Library/CandyKingdomGraybox");
  try{
   data=AssetDatabase.LoadAssetAtPath<CandyAreaLayout>(CandyAreaBuilder.LayoutPath);motor=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();motion=motor.GetComponent<CandyMotionDriver>();orbit=Camera.main.GetComponent<ThirdPersonOrbitCamera>();motor.enabled=false;motion.enabled=false;motor.GetComponent<FallTracker>().enabled=false;orbit.enabled=false;orbit.transform.rotation=Quaternion.identity;
   var so=new SerializedObject(motor);Check(Mathf.Approximately(so.FindProperty("moveSpeed").floatValue,3.5f)&&Mathf.Approximately(so.FindProperty("jumpSpeed").floatValue,7)&&Mathf.Approximately(so.FindProperty("gravity").floatValue,-20),"Motor unchanged: speed3.5 jump7 gravity-20");
   var cc=motor.Controller;Check(Mathf.Abs(cc.height-1.889099f)<.001f&&Mathf.Abs(cc.radius-.264473855f)<.001f&&cc.stepOffset==.25f&&cc.slopeLimit==45,"CharacterController unchanged");Check(!motor.GetComponent<Animator>().applyRootMotion,"Root motion disabled");
   Check(UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).All(b=>b.GetType().Name!="AutoSaveController"),"Preview has no autosave");
   var mantle=motor.GetComponent<LedgeClimbController>();
   Check(mantle&&motor.GetComponents<LedgeClimbController>().Length==1&&motor.GetComponents<LedgeClimbPose>().Length==1,"Exactly one mantle controller and pose");
   int changed=data.paths.Sum(p=>p.mantleIndices==null?0:p.mantleIndices.Length);Check(changed==12,"Twelve selected mantle steps");
   foreach(var p in data.paths.Where(p=>p.mantleIndices!=null&&p.mantleIndices.Length>0))foreach(int i in p.mantleIndices){
    var source=p.jumps[i-1];var target=p.jumps[i];var takeoff=source+Flat(target-source)*(p.widths[i-1]/2-.55f);string reason;
    mantle.enabled=false;Settle(source);bool approach=Move(takeoff,out reason);bool ordinary=approach&&Jump(target,p.widths[i],out reason);Check(!ordinary,"Raised step requires mantle "+p.id+" step "+i);
    mantle.enabled=true;Settle(source);approach=Move(takeoff,out reason);int before=mantle.CompletedCount;bool climbed=approach&&Jump(target,p.widths[i],out reason);Check(climbed&&mantle.CompletedCount>before,"Selected step mantle completed "+p.id+" step "+i+" result="+climbed+" detail="+reason+" rejection="+mantle.LastRejection);
   }
   foreach(bool hard in new[]{false,true}){
    Settle(data.spawn);bool full=true;string why="";int begin=steps;
    foreach(var p in data.paths.Where(p=>p.hard==hard&&!p.recovery)){bool ok=Traverse(p,out why);Check(ok,"Continuous "+p.id+(ok?"":" : "+why));if(!ok){full=false;break;}}
    Check(full,(hard?"Risk":"Safe")+" continuous start-to-goal without teleport; simulated movement "+((steps-begin)*.02f/60).ToString("F2")+"min");
    if(full){var goal=UnityEngine.Object.FindFirstObjectByType<PrototypeGoal>();goal.CheckPlayer();Check(goal.IsReached,"Goal recognized after continuous "+(hard?"risk":"safe")+" traversal");}
    if(!full)foreach(var p in data.paths.Where(p=>p.hard==hard&&!p.recovery)){Settle(p.walk[0]);bool ok=Traverse(p,out why);Check(ok,"Isolated "+p.id+(ok?"":" : "+why));}
   }
   foreach(var p in data.paths.Where(p=>!p.recovery)){
    Settle(p.jumps[0]);bool crossed=false;var target=p.jumps[1];for(int i=0;i<125;i++){Step(InputTo(target));if(motor.IsGrounded&&Mathf.Abs(motor.transform.position.y-target.y)<.4f&&H(motor.transform.position,target)<p.widths[1]/2){crossed=true;break;}}
    Check(!crossed,"Space required at "+p.id+" first jump");
   }
   var preview=UnityEngine.Object.FindFirstObjectByType<CandyAreaPreview>();
   for(int i=0;i<data.fallDepartures.Length;i++){
    motor.Teleport(data.fallDepartures[i],Quaternion.identity);Physics.SyncTransforms();bool landed=false;for(int j=0;j<650;j++){Step(Vector2.zero);if(motor.IsGrounded){landed=true;break;}}
    preview.Sample();Check(landed&&preview.CurrentStage==data.fallStages[i],"Cross-stage fall "+(i+1)+" lands in stage "+data.fallStages[i]+"; actual stage "+preview.CurrentStage+" position "+motor.transform.position.ToString("F1"));
    var p=data.paths.First(x=>x.recovery&&x.stage==data.fallStages[i]);string why;bool ok=Traverse(p,out why);Check(ok,"Recovery from lower catch terrace "+p.id+(ok?"":" : "+why));
   }

   foreach(var point in new[]{new Vector3(-450,0,-450),new Vector3(450,0,-450),new Vector3(-450,0,450),new Vector3(450,0,450),new Vector3(0,0,0),new Vector3(-166.667f,0,-420),new Vector3(166.667f,0,-420),new Vector3(-420,0,-166.667f),new Vector3(-420,0,166.667f)}){
    Settle(point);Check(motor.IsGrounded&&Mathf.Abs(motor.transform.position.y)<.3f,"Physical lowest ground and tile seams "+point.ToString("F1"));
   }
   motor.Teleport(new Vector3(-430,480,-430),Quaternion.identity);Physics.SyncTransforms();bool bottomLanded=false;for(int i=0;i<650;i++){Step(Vector2.zero);if(motor.IsGrounded){bottomLanded=true;break;}}Check(bottomLanded&&Mathf.Abs(motor.transform.position.y)<.3f&&H(motor.transform.position,new Vector3(-430,0,-430))<.1f,"480m drop lands on lowest ground without return to start");
   foreach(var edge in new[]{Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){Settle(edge*480);for(int i=0;i<400;i++)Step(new Vector2(edge.x,edge.z));Check(motor.IsGrounded&&Mathf.Abs(motor.transform.position.x)<496&&Mathf.Abs(motor.transform.position.z)<496,"Visible outer cliff prevents walking out "+edge);}
   Settle(new Vector3(-430,0,-300));string floorWhy;bool retry=Move(data.spawn,out floorWhy);Check(retry,"Lowest ground reconnects to stage1 entrance"+(retry?"":" : "+floorWhy));
   bool valid=true;foreach(var clip in motor.GetComponent<Animator>().runtimeAnimatorController.animationClips)foreach(var b in AnimationUtility.GetCurveBindings(clip))if(b.path!=""&&!motor.transform.Find(b.path))valid=false;Check(valid,"Existing animation bone paths valid");
   bool clear=true;foreach(var p in data.paths.Where(p=>!p.hard&&!p.recovery).Where((p,i)=>i%3==0)){Settle(p.walk[p.walk.Length/2]);orbit.SetZoomDistance(3);orbit.SnapToTarget();orbit.Tick(.02f);clear&=!Physics.OverlapSphere(orbit.transform.position,.075f).Any(c=>!c.isTrigger&&c.transform!=motor.transform&&!c.transform.IsChildOf(motor.transform));}
   Check(clear,"Camera sampled at six stage ledges avoids solid terrain");
  }catch(Exception e){Check(false,e.ToString());}
  log.Insert(0,"Actual Unity Play-mode Motor + CharacterController: "+passed+" passed, "+failed+" failed; "+steps+" steps at dt=.02s. Automated traversal is not a human duration test.");
  File.WriteAllLines("Library/CandyKingdomGraybox/PlayModeResults.txt",log);SessionState.SetString("CK6.LastTest",log[0]);Debug.Log(log[0]);EditorApplication.isPlaying=false;
 }
}
}
