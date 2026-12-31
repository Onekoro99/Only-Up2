using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using OnlyUpPrototype;using GirlsFall.GummyBounce;
namespace GirlsFall.Marshmallow.Editor {
public static class MarshmallowDemo {
 static PrototypePlayerMotor motor;static FallTracker falls;static LikesSystem likes;static ThirdPersonOrbitCamera camera;static GummyBouncePad pad;static bool active,me,fe;static Vector3 oldPosition;static Quaternion oldRotation;static long balance;static int frame,startCount;static bool shot;static float elapsed,launch,peak;static double begun;static int particles;
 public static string Status(){return "active="+active+" seconds="+elapsed+" bounces="+(pad?pad.LaunchCount-startCount:0);}
 public static void Begin(){
  if(!EditorApplication.isPlaying||active)throw new Exception("Need Play Mode");Directory.CreateDirectory(MarshmallowTests.Output);motor=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();falls=motor.GetComponent<FallTracker>();likes=motor.GetComponent<LikesSystem>();camera=Camera.main.GetComponent<ThirdPersonOrbitCamera>();pad=GameObject.Find("Marshmallow_Single").GetComponent<GummyBouncePad>();oldPosition=motor.transform.position;oldRotation=motor.transform.rotation;balance=likes.Balance;me=motor.enabled;fe=falls.enabled;motor.enabled=falls.enabled=false;
  motor.Teleport(pad.transform.position+new Vector3(-1.5f,.1f,0),Quaternion.identity);for(int i=0;i<20;i++)motor.Simulate(Vector2.zero,false,.02f);motor.GetComponent<Animator>().Update(.02f);MarshmallowTests.Capture("Unity_SizeComparison",pad.transform.position+new Vector3(-3.1f,2.8f,3.8f),pad.transform.position+Vector3.up*.9f);
  var route=MarshmallowSetup.Route;var center=(route[0]+route[route.Length-1])*.5f;MarshmallowTests.Capture("Route_Overview",center+new Vector3(-8,8,-8),center+Vector3.up*.5f);
  MarshmallowTests.Capture("Route_Close",route[1]+new Vector3(-2.8f,2.2f,-3.5f),route[2]+Vector3.up*.45f);
  motor.Teleport(pad.transform.position+Vector3.up*1.5f,Quaternion.identity);startCount=pad.LaunchCount;shot=false;elapsed=0;peak=launch=0;particles=0;frame=-1;begun=EditorApplication.timeSinceStartup;active=true;EditorApplication.update+=Tick;
 }
 static void Tick(){
  if(!active)return;if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup-begun>10){End();return;}if(frame==Time.frameCount)return;frame=Time.frameCount;float dt=Mathf.Clamp(Time.unscaledDeltaTime,.001f,.04f);elapsed+=dt;motor.Simulate(Vector2.zero,false,dt);falls.Sample(motor.IsGrounded,motor.VerticalSpeed);likes.Tick(dt);particles=Math.Max(particles,pad.PopEffect?pad.PopEffect.particleCount:0);
  if(launch==0&&pad.LaunchCount>startCount){launch=peak=motor.transform.position.y;MarshmallowTests.Capture("Unity_Compression",pad.transform.position+new Vector3(2.6f,2.1f,3.5f),pad.transform.position+Vector3.up*.7f);}
  if(launch!=0){peak=Mathf.Max(peak,motor.transform.position.y);if(!shot&&motor.VerticalSpeed<=0){MarshmallowTests.Capture("Unity_SmallBounce",pad.transform.position+new Vector3(3.6f,3.1f,4.5f),pad.transform.position+Vector3.up*1.3f);ScreenCapture.CaptureScreenshot(MarshmallowTests.Output+"/GameView_Bounce.png");shot=true;}}
  if(pad.LaunchCount-startCount>=5){File.WriteAllText(MarshmallowTests.Output+"/RealtimeRepeat.json",Newtonsoft.Json.JsonConvert.SerializeObject(new {count=pad.LaunchCount-startCount,seconds=elapsed,height=peak-launch,balanceChange=likes.Balance-balance,expectedLikes=likes.ExpectedLikes,counterVisible=likes.IsFallCounterVisible,particles,cameraDistance=camera.CurrentDistance,obstructed=camera.IsObstructed,cooldown=pad.RetriggerDelay},Newtonsoft.Json.Formatting.Indented));End();}
 }
 public static void End(){EditorApplication.update-=Tick;active=false;if(motor){motor.Teleport(oldPosition,oldRotation);motor.enabled=me;}if(falls){falls.enabled=fe;falls.ResetTracking();}if(likes)likes.RestoreBalance(balance);if(camera)camera.SnapToTarget();}
}
}
