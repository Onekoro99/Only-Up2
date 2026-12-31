using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.Media;using OnlyUpPrototype;using GirlsFall.GummyBounce;using Newtonsoft.Json;using Newtonsoft.Json.Linq;
namespace GirlsFall.S4A2 {public static partial class Tests {
 struct Command{public Vector3 direction;public bool jump,dash;public Command(Vector3 d,bool j=false,bool s=false){direction=d;jump=j;dash=s;}}
 static IEnumerator<Command> routine;static List<JObject> liveLog;static bool livePassed,recording;static int frameNumber,lastFrame=-1,budget;static string liveName;static double nextTick;static float oldCapture;static MediaEncoder encoder;static RenderTexture videoRT;static Texture2D videoTexture;static Camera videoCamera;
 public static bool Running{get{return routine!=null;}}
 public static object LiveStatus(){return new{running=Running,route=liveName,seconds=timer,completed=liveLog==null?0:liveLog.Count(x=>(bool)x["passed"]),last=liveLog==null?null:liveLog.LastOrDefault(),position=m?m.transform.position.ToString():null};}
 public static object StartLive(string route="SAFE",bool video=true){if(Running)throw new Exception("Already running");Begin();liveName=route;liveLog=new List<JObject>();livePassed=true;frameNumber=0;budget=route=="MALLOW_LOOP"?1:5;oldCapture=Time.captureDeltaTime;Time.captureDeltaTime=.02f;recording=video;videoCamera=Camera.main;
 if(video){var attr=new VideoTrackAttributes{frameRate=new MediaRational(10),width=960,height=540,includeAlpha=false};encoder=new MediaEncoder(Builder.Output+"/Video/"+route+"_AutoController.mp4",attr);videoRT=new RenderTexture(960,540,24);videoTexture=new Texture2D(960,540,TextureFormat.RGBA32,false);}
 routine=CourseLive(route).GetEnumerator();EditorApplication.update+=Drive;return new{route,recording,budget};}
 static void Film(){if(!recording||encoder==null)return;var oldRT=videoCamera.targetTexture;var oldActive=RenderTexture.active;try{videoCamera.targetTexture=videoRT;videoCamera.Render();RenderTexture.active=videoRT;videoTexture.ReadPixels(new Rect(0,0,960,540),0,0);videoTexture.Apply();if(!encoder.AddFrame(videoTexture))throw new Exception("MediaEncoder rejected frame");}finally{videoCamera.targetTexture=oldRT;RenderTexture.active=oldActive;}}
 static void FinishLive(string error=null){EditorApplication.update-=Drive;routine=null;Time.captureDeltaTime=oldCapture;if(encoder!=null){encoder.Dispose();encoder=null;}if(videoRT)UnityEngine.Object.DestroyImmediate(videoRT);if(videoTexture)UnityEngine.Object.DestroyImmediate(videoTexture);recording=false;var output=new{route=liveName,ok=livePassed&&error==null,error,seconds=timer,completed=liveLog.Count(x=>(bool)x["passed"]),steps=liveLog,method="Editor Play Mode existing Motor/CC fixed-dt auto-input; only initial placement, no inter-platform teleport. MainCamera render, silent video; not human play."};File.WriteAllText(Builder.Output+"/Tests/Live_"+liveName+".json",JsonConvert.SerializeObject(output,Formatting.Indented));File.WriteAllText(Builder.Output+"/Tests/Live_"+liveName+"_Trajectory.json",JsonConvert.SerializeObject(frames));End();}
 static void Drive(){if(!EditorApplication.isPlaying){FinishLive("Play stopped");return;}if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;try{for(int i=0;i<budget;i++){if(!routine.MoveNext()){FinishLive();return;}var c=routine.Current;Step(c.direction,c.jump,c.dash);orbit.Tick(.02f);frameNumber++;if(frameNumber%5==0)Film();}}catch(Exception ex){livePassed=false;FinishLive(ex.ToString());}}
 static IEnumerable<Command> CourseLive(string route){var by=plan["nodes"].ToDictionary(n=>(string)n["id"]);var ids=plan["paths"].First(r=>(string)r["id"]==route)["ids"].Select(x=>(string)x).ToArray();m.Teleport(Builder.V(by[ids[0]]["top"])+Vector3.up*.13f,Quaternion.identity);f.ResetTracking();for(int i=0;i<15;i++)yield return new Command(Vector3.zero);
 for(int i=1;i<ids.Length;i++){foreach(var c in MoveLive(by[ids[i-1]],by[ids[i]],ids[i]=="RISK_DASH_GATE"))yield return c;if(!livePassed)yield break;}}
 static IEnumerable<Command> MoveLive(JToken prev,JToken next,bool dash){var a=Builder.V(prev["top"]);var b=Builder.V(next["top"]);var dir=Flat(b-a).normalized;float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;orbit.ApplyLook(new Vector2(Mathf.DeltaAngle(orbit.Yaw,yaw)/orbit.Sensitivity,(orbit.Pitch-20)/orbit.Sensitivity));string pk=(string)prev["kind"];var go=Builder.Node((string)next["id"]);var pad=go?go.GetComponentInChildren<GummyBouncePad>():null;int launches=pad?pad.LaunchCount:0,climbs=m.GetComponent<LedgeClimbController>().CompletedCount;float began=timer;bool air=!m.IsGrounded,ok=false;string reason="timeout";
 if(pk!="gummy"&&pk!="marshmallow"){
  var setup=dash?a-dir*.9f:a;for(int i=0;i<100;i++){var d=Flat(setup-m.transform.position);if(d.magnitude<.1f)break;yield return new Command(d.normalized);}
  for(int i=0;i<8;i++)yield return new Command(Vector3.zero);
  float half=pk=="existing"?1.05f:(float)prev["width"]*(pk=="wafer"?.5f:.44f);var mark=a+dir*Mathf.Max(.1f,half-.45f);
  for(int i=0;i<130;i++){if(Vector3.Dot(Flat(mark-m.transform.position),dir)<.04f)break;yield return new Command(dir,false,dash);if(m.transform.position.y<a.y-.6f)break;}
  yield return new Command(dir,true,dash);air=true;
 }
 for(int i=0;i<400;i++){
  if(pad&&pad.LaunchCount>launches){ok=true;reason="bounce_contact";break;}
  var to=Flat(b-m.transform.position);float foot=m.transform.position.y+m.Controller.center.y-m.Controller.height*.5f;
  if(!pad&&air&&m.IsGrounded&&Mathf.Abs(foot-b.y)<.32f&&to.magnitude<Mathf.Max(1.05f,(float)next["width"]*.44f)){ok=true;reason="landed";break;}
  var input=to.magnitude>.08f?to.normalized:Vector3.zero;float toward=to.sqrMagnitude>.001f?Vector3.Dot(m.HorizontalVelocity,to.normalized):0;float stop=Mathf.Max(0,toward)*Mathf.Max(0,toward)/42f;if(!pad&&to.magnitude<Mathf.Max(.08f,stop+.02f))input=Vector3.zero;
  yield return new Command(input,false,dash);air|=!m.IsGrounded;if(m.transform.position.y<Mathf.Min(a.y,b.y)-2.5f){reason="fell";break;}
 }
 liveLog.Add(JObject.FromObject(new{id=(string)next["id"],from=(string)prev["id"],passed=ok,dash,reason,seconds=timer-began,climbed=m.GetComponent<LedgeClimbController>().CompletedCount>climbs,likes=likes.Balance,p=m.transform.position.ToString("F3"),cameraDistance=orbit.CurrentDistance,cameraObstructed=orbit.IsObstructed}));livePassed=ok;
 }
}}
