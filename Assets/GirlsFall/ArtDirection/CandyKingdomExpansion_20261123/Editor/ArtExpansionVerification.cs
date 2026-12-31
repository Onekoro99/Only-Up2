using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Unity.Profiling;
using OnlyUpPrototype;
using GirlsFall.CandyAreaGraybox;
namespace GirlsFall.ArtExpansion.Editor {
// Editor-only finite verification driver. Adds no scene component or gameplay update.
public static class ArtExpansionVerification {
 static PrototypePlayerMotor motor; static ThirdPersonOrbitCamera orbit;
 static Vector3 oldPosition;static Quaternion oldRotation;static bool oldMotor,oldCamera;
 static int stage,frames,lastFrame;static bool active;static double begun;
 static readonly List<object> results=new List<object>();static readonly List<double> dt=new List<double>();
 static readonly Dictionary<string,ProfilerRecorder> recorders=new Dictionary<string,ProfilerRecorder>();
 static readonly Dictionary<string,List<double>> samples=new Dictionary<string,List<double>>();
 static object movement;static Vector3 entry;static string output="Captures/ArtExpansion/FinalVerification";
 public static string Status(){return "active="+active+" stage="+(stage+1)+" frames="+frames+" results="+results.Count;}
 public static void Begin(){
  if(active||!EditorApplication.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=CandyKingdomArtExpansion.ScenePath)throw new Exception("Need expanded scene in Play Mode");
  Directory.CreateDirectory(output);motor=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();orbit=UnityEngine.Object.FindFirstObjectByType<ThirdPersonOrbitCamera>();
  oldPosition=motor.transform.position;oldRotation=motor.transform.rotation;oldMotor=motor.enabled;oldCamera=orbit.enabled;motor.enabled=false;orbit.enabled=false;
  results.Clear();stage=0;active=true;
  Add("Main Thread",ProfilerCategory.Internal);Add("Draw Calls Count",ProfilerCategory.Render);Add("Batches Count",ProfilerCategory.Render);Add("SetPass Calls Count",ProfilerCategory.Render);Add("Triangles Count",ProfilerCategory.Render);Add("Total Used Memory",ProfilerCategory.Memory);
  EditorApplication.update+=Tick;Prepare();
 }
 static void Add(string name,ProfilerCategory cat){recorders[name]=ProfilerRecorder.StartNew(cat,name,1);samples[name]=new List<double>();}
 static long Value(ProfilerRecorder r){return r.Valid&&r.Count>0?r.GetSample(0).Value:0;}
 static void Prepare(){
  var layout=UnityEngine.Object.FindFirstObjectByType<CandyAreaPreview>().layout;entry=stage==0?oldPosition:layout.stageEntries[stage]+Vector3.up*.18f;
  motor.Teleport(entry,Quaternion.identity);for(int i=0;i<40;i++)motor.Simulate(Vector2.zero,false,.02f);
  var settled=motor.transform.position;bool grounded=motor.IsGrounded;float peak=settled.y;bool airborne=false,landed=false;
  for(int i=0;i<100;i++){motor.Simulate(Vector2.zero,i==0,.02f);peak=Mathf.Max(peak,motor.transform.position.y);airborne|=!motor.IsGrounded;if(airborne&&motor.IsGrounded)landed=true;}
  motor.Teleport(settled,Quaternion.identity);for(int i=0;i<5;i++)motor.Simulate(Vector2.zero,false,.02f);float walk=0,dash=0;
  for(int i=0;i<10;i++){motor.Simulate(Vector2.up,false,.02f);walk=Mathf.Max(walk,motor.HorizontalVelocity.magnitude);}
  motor.Teleport(settled,Quaternion.identity);for(int i=0;i<5;i++)motor.Simulate(Vector2.zero,false,.02f);
  for(int i=0;i<12;i++){motor.Simulate(Vector2.up,false,.02f,true);dash=Mathf.Max(dash,motor.HorizontalVelocity.magnitude);}
  motor.Teleport(settled,Quaternion.identity);for(int i=0;i<5;i++)motor.Simulate(Vector2.zero,false,.02f);
  movement=new {grounded,jumpAirborne=airborne,jumpLanded=landed,jumpRise=peak-settled.y,walkSpeed=walk,dashSpeed=dash,position=settled.ToString("F4")};
  var next=stage<5?layout.stageEntries[stage+1]:layout.goal;var heading=next-motor.transform.position;float yaw=Mathf.Atan2(heading.x,heading.z)*Mathf.Rad2Deg;orbit.ApplyLook(new Vector2(Mathf.DeltaAngle(orbit.Yaw,yaw)/orbit.Sensitivity,(orbit.Pitch-12f)/orbit.Sensitivity));orbit.SnapToTarget();orbit.Tick(.02f);frames=0;lastFrame=-1;dt.Clear();foreach(var v in samples.Values)v.Clear();begun=EditorApplication.timeSinceStartup;
 }
 static void Tick(){
  if(!active)return;if(!EditorApplication.isPlaying){End();return;}if(EditorApplication.timeSinceStartup-begun>50){End();return;}
  if(lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;frames++;orbit.Tick(Time.unscaledDeltaTime);
  if(frames<=30)return;
  dt.Add(Time.unscaledDeltaTime);foreach(var p in recorders)samples[p.Key].Add(Value(p.Value));
  FrameTimingManager.CaptureFrameTimings();
  if(frames<120)return;
  var counters=new Dictionary<string,object>();foreach(var p in recorders){var values=samples[p.Key].Where(x=>x>0).ToArray();counters[p.Key]=new {valid=p.Value.Valid,positiveSamples=values.Length,mean=values.Length>0?values.Average():0};}
  var timings=new FrameTiming[1];uint timingCount=FrameTimingManager.GetLatestTimings(1,timings);
  var camera=Camera.main;string file=output+"/S"+(stage+1)+"_PlayerCamera.png";Capture(camera,file);
  results.Add(new {stage=stage+1,frames=dt.Count,fps=1.0/dt.Average(),frameMs=dt.Average()*1000,counters,gpuMs=timingCount>0?timings[0].gpuFrameTime:0,cpuFrameMs=timingCount>0?timings[0].cpuFrameTime:0,memoryAllocated=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(),movement,cameraDistance=orbit.CurrentDistance,cameraObstructed=orbit.IsObstructed,resolution=Screen.width+"x"+Screen.height,screenshot=file});
  File.WriteAllText(output+"/Results.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));stage++;
  if(stage>=6)End();else Prepare();
 }
 static void Capture(Camera c,string path){var old=c.targetTexture;var activeRT=RenderTexture.active;var rt=RenderTexture.GetTemporary(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}finally{c.targetTexture=old;RenderTexture.active=activeRT;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);}}
 public static void End(){EditorApplication.update-=Tick;active=false;foreach(var p in recorders)p.Value.Dispose();recorders.Clear();if(motor){motor.Teleport(oldPosition,oldRotation);motor.enabled=oldMotor;}if(orbit){orbit.enabled=oldCamera;orbit.SnapToTarget();}Debug.Log("Art expansion verification ended; stages="+results.Count);}
}
}


