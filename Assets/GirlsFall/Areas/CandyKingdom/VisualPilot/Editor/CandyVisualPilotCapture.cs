using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using OnlyUpPrototype;
namespace GirlsFall.CandyAreaGraybox.Editor {
public static class CandyVisualPilotCapture {
 static string nativePrefix;static int nativeStep;static double nextNative;static Camera nativeCamera;static ThirdPersonOrbitCamera nativeOrbit;static CandyAreaPreview nativeHud;static Vector3 oldPos;static Quaternion oldRot;static bool oldOrbit,oldHud,oldBackground;
 static readonly string[] nativeNames={"Player","Overview","Detail","House"};
 static readonly Vector3[] nativePositions={Vector3.zero,new Vector3(-412,83,-432),new Vector3(-254,19.2f,-338),new Vector3(-326,8.5f,-302)};
 static readonly Vector3[] nativeTargets={Vector3.zero,new Vector3(-287,8,-330),new Vector3(-248.5f,16,-332),new Vector3(-339,8,-315)};
 public static void Native(string prefix){
  if(!EditorApplication.isPlaying||nativePrefix!=null)throw new Exception("Start in Play mode with no capture pending");
  nativeCamera=Camera.main;nativeOrbit=nativeCamera.GetComponent<ThirdPersonOrbitCamera>();nativeHud=UnityEngine.Object.FindFirstObjectByType<CandyAreaPreview>();oldPos=nativeCamera.transform.position;oldRot=nativeCamera.transform.rotation;oldOrbit=nativeOrbit.enabled;oldHud=nativeHud.enabled;oldBackground=Application.runInBackground;nativeOrbit.enabled=false;nativeHud.enabled=false;Application.runInBackground=true;
  var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");var view=Resources.FindObjectsOfTypeAll(type).Cast<EditorWindow>().First();var prop=type.GetProperty("selectedSizeIndex",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
  if(!SessionState.GetBool("VP.SizeOverride",false)){SessionState.SetInt("VP.OldSize",(int)prop.GetValue(view,null));SessionState.SetBool("VP.SizeOverride",true);}prop.SetValue(view,3,null);view.Focus();
  nativePositions[0]=oldPos;nativeTargets[0]=oldPos+nativeCamera.transform.forward*10;nativePrefix=prefix;nativeStep=0;nextNative=EditorApplication.timeSinceStartup+.5;Directory.CreateDirectory("Library/CandyVisualPilot");EditorApplication.update+=NativePoll;
 }
 static void NativePoll(){
  if(nativePrefix==null||EditorApplication.timeSinceStartup<nextNative)return;
  if(!EditorApplication.isPlaying){FinishNative();return;}
  if(nativeStep>=8){SessionState.SetString("VP.NativeDone",nativePrefix);FinishNative();return;}
  int i=nativeStep/2;
  if(nativeStep%2==0){nativeCamera.transform.position=nativePositions[i];nativeCamera.transform.LookAt(nativeTargets[i]);}
  else ScreenCapture.CaptureScreenshot("Library/CandyVisualPilot/"+nativePrefix+"_"+nativeNames[i]+"_Native.png",1);
  nativeStep++;nextNative=EditorApplication.timeSinceStartup+.4;EditorApplication.QueuePlayerLoopUpdate();
 }
 static void FinishNative(){if(nativeCamera)nativeCamera.transform.SetPositionAndRotation(oldPos,oldRot);if(nativeOrbit)nativeOrbit.enabled=oldOrbit;if(nativeHud)nativeHud.enabled=oldHud;Application.runInBackground=oldBackground;nativePrefix=null;EditorApplication.update-=NativePoll;}
 public static void RestoreSize(){if(!SessionState.GetBool("VP.SizeOverride",false))return;var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");var view=Resources.FindObjectsOfTypeAll(type).Cast<EditorWindow>().First();type.GetProperty("selectedSizeIndex",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(view,SessionState.GetInt("VP.OldSize",0),null);SessionState.SetBool("VP.SizeOverride",false);}
 public static void Capture(string prefix){
  if(!EditorApplication.isPlaying)throw new Exception("Capture in Play mode after settling");
  var motor=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();var skins=motor.GetComponentsInChildren<SkinnedMeshRenderer>();var baked=new List<GameObject>();var meshes=new List<Mesh>();
  var cam=Camera.main;var pos=cam.transform.position;var rot=cam.transform.rotation;var old=cam.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(1600,900,24);var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
  string folder="Library/CandyVisualPilot";Directory.CreateDirectory(folder);var report=new List<string>();
  try{
   // Freeze the actual current skin for offscreen stills. Repeated Camera.Render calls can use stale GPU skin/shadow buffers.
   // This is only a still-image capture proxy, never saved to the scene or used during gameplay.
   foreach(var skin in skins){var m=new Mesh();skin.BakeMesh(m);meshes.Add(m);var g=new GameObject("Temporary_Still_Skin");g.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);g.transform.localScale=skin.transform.lossyScale;g.AddComponent<MeshFilter>().sharedMesh=m;var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterials=skin.sharedMaterials;renderer.shadowCastingMode=skin.shadowCastingMode;skin.enabled=false;baked.Add(g);}
   var names=new[]{"Player","Overview","Detail","House"};
   var ats=new[]{pos,new Vector3(-412,83,-432),new Vector3(-254,19.2f,-338),new Vector3(-326,8.5f,-302)};
   var targets=new[]{pos+cam.transform.forward*10,new Vector3(-287,8,-330),new Vector3(-248.5f,16,-332),new Vector3(-339,8,-315)};
   for(int i=0;i<names.Length;i++){
    cam.transform.position=ats[i];cam.transform.LookAt(targets[i]);cam.targetTexture=rt;cam.Render();cam.Render();
    var times=new List<double>();for(int j=0;j<5;j++){var timer=System.Diagnostics.Stopwatch.StartNew();cam.Render();timer.Stop();times.Add(timer.Elapsed.TotalMilliseconds);}times.Sort();
    RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1600,900),0,0);tex.Apply();File.WriteAllBytes(folder+"/"+prefix+"_"+names[i]+".png",tex.EncodeToPNG());
    report.Add(names[i]+": Camera.Render CPU median "+times[2].ToString("F2")+"ms, batches="+UnityStats.batches+", triangles="+UnityStats.triangles+" (editor/offscreen still; not actual gameplay FPS)");
   }
   File.WriteAllLines(folder+"/"+prefix+"_RenderSamples.txt",report);
  }finally{
   foreach(var skin in skins)skin.enabled=true;foreach(var g in baked)UnityEngine.Object.DestroyImmediate(g);foreach(var m in meshes)UnityEngine.Object.DestroyImmediate(m);
   cam.transform.SetPositionAndRotation(pos,rot);cam.targetTexture=old;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);
  }
 }
}
}
