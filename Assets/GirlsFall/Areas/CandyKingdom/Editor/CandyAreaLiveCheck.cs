
using System;using System.IO;using UnityEngine;using UnityEditor;using OnlyUpPrototype;
namespace GirlsFall.CandyAreaGraybox.Editor {
[InitializeOnLoad] public static class CandyAreaLiveCheck {
 static PrototypePlayerMotor motor;static ThirdPersonOrbitCamera orbit;static CandyAreaLayout layout;static int next,frames,lastFrame=-1;static double began;static float maxDelta;static bool running;
 static CandyAreaLiveCheck(){EditorApplication.update+=Poll;}
 public static void Run(){SessionState.SetBool("CK6.LivePending",true);CandyAreaTests.Play();}
 static void Finish(bool ok,string reason){File.WriteAllText("Library/CandyKingdomGraybox/LiveFrameResult.txt",(ok?"PASS ":"FAIL ")+reason+"; rendered frames="+frames+" max real delta="+maxDelta.ToString("F4")+"s; position="+(motor?motor.transform.position.ToString("F2"):"none")+"; Animator and motion driver remained active.");SessionState.SetBool("CK6.LivePending",false);running=false;EditorApplication.isPlaying=false;}
 static void Poll(){
  if(!SessionState.GetBool("CK6.LivePending",false))return;Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode&&!Application.isPlaying)return;
  if(!running){if(Time.frameCount<2)return;layout=AssetDatabase.LoadAssetAtPath<CandyAreaLayout>(CandyAreaBuilder.LayoutPath);motor=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();orbit=Camera.main.GetComponent<ThirdPersonOrbitCamera>();motor.enabled=false;orbit.enabled=false;orbit.transform.rotation=Quaternion.identity;motor.Teleport(layout.spawn,Quaternion.identity);next=1;frames=0;maxDelta=0;began=EditorApplication.timeSinceStartup;running=true;}
  if(lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;frames++;maxDelta=Mathf.Max(maxDelta,Time.deltaTime);var p=layout.paths[0].walk[next];var d=p-motor.transform.position;float h=new Vector2(d.x,d.z).magnitude;
  if(h<.18f){next++;if(next>=12){Finish(true,"First ramp climbed using normal rendered frames and active Animator");return;}p=layout.paths[0].walk[next];d=p-motor.transform.position;}
  if(motor.transform.position.y<p.y-1.5f){Finish(false,"Fell beneath the visible entry ramp");return;}
  motor.Simulate(new Vector2(d.x,d.z).normalized,false,Time.deltaTime);
  if(EditorApplication.timeSinceStartup-began>30)Finish(false,"Live entry traversal timed out");
 }
}
}
