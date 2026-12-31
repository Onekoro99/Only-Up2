using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using OnlyUpPrototype;using GirlsFall.GummyBounce;using Newtonsoft.Json;using Newtonsoft.Json.Linq;
namespace GirlsFall.S4A2 {public static partial class Tests {
 static PrototypePlayerMotor m;static FallTracker f;static LikesSystem likes;static Animator anim;static ThirdPersonOrbitCamera orbit;static float timer;static List<object> frames;static Vector3 oldPos;static Quaternion oldRot,oldCam;static bool oldM,oldF,oldC;static long oldBalance;static JObject plan;
 static Vector3 Flat(Vector3 p){p.y=0;return p;}
 static void Begin(){if(!EditorApplication.isPlaying)throw new Exception("Play first");m=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();f=m.GetComponent<FallTracker>();likes=m.GetComponent<LikesSystem>();anim=m.GetComponent<Animator>();orbit=Camera.main.GetComponent<ThirdPersonOrbitCamera>();oldPos=m.transform.position;oldRot=m.transform.rotation;oldCam=orbit.transform.rotation;oldM=m.enabled;oldF=f.enabled;oldC=orbit.enabled;oldBalance=likes.Balance;m.enabled=f.enabled=orbit.enabled=false;orbit.transform.rotation=Quaternion.identity;timer=0;frames=new List<object>();plan=Builder.Plan();}
 static void End(){m.GetComponent<LedgeClimbController>().Cancel(false);m.Teleport(oldPos,oldRot);f.ResetTracking();likes.RestoreBalance(oldBalance);m.enabled=oldM;f.enabled=oldF;orbit.transform.rotation=oldCam;orbit.enabled=oldC;orbit.SnapToTarget();}
 static void Step(Vector3 d,bool jump=false,bool dash=false){d=Flat(d);if(d.sqrMagnitude>1)d.Normalize();var forward=Flat(Camera.main.transform.forward).normalized;var right=Vector3.Cross(Vector3.up,forward);m.Simulate(new Vector2(Vector3.Dot(d,right),Vector3.Dot(d,forward)),jump,.02f,dash);if(!m.IsLedgeClimbing)f.Sample(m.IsGrounded,m.VerticalSpeed);likes.Tick(.02f);anim.Update(.02f);timer+=.02f;frames.Add(new{t=timer,p=new[]{m.transform.position.x,m.transform.position.y,m.transform.position.z},jump,dash,grounded=m.IsGrounded,climb=m.IsLedgeClimbing,vertical=m.VerticalSpeed,likes=likes.Balance});}
 static void Place(JToken n){m.Teleport(Builder.V(n["top"])+Vector3.up*.13f,Quaternion.identity);f.ResetTracking();for(int k=0;k<15;k++)Step(Vector3.zero);}
 static string Support(){return string.Join(",",Physics.RaycastAll(m.transform.position+Vector3.up*.12f,Vector3.down,.6f,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(m.transform)).Select(h=>h.collider.transform.parent?h.collider.transform.parent.name:h.collider.name).Take(3).ToArray());}
 static JObject One(JToken prev,JToken next,bool dash){Vector3 a=Builder.V(prev["top"]),b=Builder.V(next["top"]);var delta=Flat(b-a);var dir=delta.normalized;string prevKind=(string)prev["kind"],nextKind=(string)next["kind"];var target=Builder.Node((string)next["id"]);var pad=target?target.GetComponentInChildren<GummyBouncePad>():null;int initial=pad?pad.LaunchCount:0,climbs=m.GetComponent<LedgeClimbController>().CompletedCount;float began=timer;bool jumped=false,air=!m.IsGrounded,passed=false;string reason="timeout";
 if(prevKind!="gummy"&&prevKind!="marshmallow"){
  // Align on the actual source surface, then run to a measured inboard takeoff point.
  var setup=dash?a-dir*.9f:a;
  for(int k=0;k<100;k++){var to=Flat(setup-m.transform.position);if(to.magnitude<.10f)break;Step(to.normalized,false,false);if(m.transform.position.y<a.y-.7f)break;}
  for(int k=0;k<8;k++)Step(Vector3.zero);
  float half=prevKind=="existing"?1.05f:(float)prev["width"]*(prevKind=="wafer"?.5f:.44f);float offset=Mathf.Max(.1f,half-.45f);Vector3 mark=a+dir*offset;
  for(int k=0;k<130;k++){if(Vector3.Dot(Flat(mark-m.transform.position),dir)<.04f)break;Step(dir,false,dash);if(m.transform.position.y<a.y-.6f)break;}
  Step(dir,true,dash);jumped=true;air=true;
 }
 for(int k=0;k<260;k++){
  if(pad&&pad.LaunchCount>initial){passed=true;reason="bounce_contact";break;}
  float dist=Flat(m.transform.position-b).magnitude;float foot=m.transform.position.y+m.Controller.center.y-m.Controller.height*.5f;
  if(!pad&&air&&m.IsGrounded&&Mathf.Abs(foot-b.y)<.32f&&dist<Mathf.Max(1.05f,(float)next["width"]*.44f)) {passed=true;reason="landed";break;}
  var to=Flat(b-m.transform.position);var input=to.magnitude>.08f?to.normalized:Vector3.zero;float toward=to.sqrMagnitude>.001f?Vector3.Dot(m.HorizontalVelocity,to.normalized):0;float stopping=Mathf.Max(0,toward)*Mathf.Max(0,toward)/42f;if(!pad&&to.magnitude<Mathf.Max(.08f,stopping+.02f))input=Vector3.zero;
  Step(input,false,dash);air|=!m.IsGrounded;
  if(m.transform.position.y<Mathf.Min(a.y,b.y)-2.5f){reason="fell";break;}
 }
 return JObject.FromObject(new{id=(string)next["id"],from=(string)prev["id"],dash,passed,reason,jumped,seconds=timer-began,end=new[]{m.transform.position.x,m.transform.position.y,m.transform.position.z},target=new[]{b.x,b.y,b.z},support=Support(),vertical=m.VerticalSpeed,climbed=m.GetComponent<LedgeClimbController>().CompletedCount>climbs,rejection=m.GetComponent<LedgeClimbController>().LastRejection,likes=likes.Balance});
 }
 public static object Course(string route="SAFE",int start=0,int count=10000,bool forceNoDash=false){Begin();var by=plan["nodes"].ToDictionary(n=>(string)n["id"]);var ids=plan["paths"].First(r=>(string)r["id"]==route)["ids"].Select(x=>(string)x).ToArray();var log=new List<JObject>();bool ok=true;try{Place(by[ids[start]]);for(int k=start+1;k<Math.Min(ids.Length,start+count+1);k++){bool dash=!forceNoDash&&ids[k]=="RISK_DASH_GATE";var result=One(by[ids[k-1]],by[ids[k]],dash);log.Add(result);if(!(bool)result["passed"]){ok=false;break;}}}finally{End();}var resultData=new{route,start,forceNoDash,expected=Math.Min(count,ids.Length-1-start),completed=log.Count(x=>(bool)x["passed"]),ok,seconds=timer,steps=log};File.WriteAllText(Builder.Output+"/Tests/"+route+"_"+start+(forceNoDash?"_NoDash":"")+".json",JsonConvert.SerializeObject(resultData,Formatting.Indented));File.WriteAllText(Builder.Output+"/Tests/LatestTrajectory.json",JsonConvert.SerializeObject(frames));return new{ok,completed=log.Count(x=>(bool)x["passed"]),seconds=timer,last=log.LastOrDefault()};}
 public static object Segment(string from,string to,bool dash){Begin();JObject result;try{var a=plan["nodes"].First(n=>(string)n["id"]==from);var b=plan["nodes"].First(n=>(string)n["id"]==to);Place(a);result=One(a,b,dash);}finally{End();}return result;}
}}
