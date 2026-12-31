using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using OnlyUpPrototype;
namespace GirlsFall.GummyBounce.Editor {
public static class GummyPrototypeTests {
 static PrototypePlayerMotor motor;static FallTracker falls;static LikesSystem likes;static ThirdPersonOrbitCamera camera;static Animator animator;static GummyBouncePad pad;static GameObject fixture;static readonly Vector3 origin=new Vector3(1200,100,1200);static List<object> results;
 public const string Output="Captures/GummyBear_20261129";
 static void Check(string name,bool ok,object detail=null){results.Add(new {name,pass=ok,detail});}
 static void Step(Vector2 input,bool jump=false,bool dash=false){motor.Simulate(input,jump,.02f,dash);falls.Sample(motor.IsGrounded,motor.VerticalSpeed);likes.Tick(.02f);animator.Update(.02f);}
 static void Floor(float top,Vector3 offset,float width=25){var g=new GameObject("ValidationSupport");g.transform.SetParent(fixture.transform);g.transform.position=origin+offset+Vector3.up*(top-1f);var c=g.AddComponent<BoxCollider>();c.size=new Vector3(width,2f,width);}
 static void Prepare(bool floor=true){if(fixture)UnityEngine.Object.DestroyImmediate(fixture);fixture=new GameObject("RuntimeOnly_GummyValidation");var asset=AssetDatabase.LoadAssetAtPath<GameObject>(GummyPrototypeSetup.Root+"/Prefabs/GummyBear_Rainbow.prefab");var g=UnityEngine.Object.Instantiate(asset,origin,Quaternion.identity);g.transform.SetParent(fixture.transform);pad=g.GetComponent<GummyBouncePad>();if(floor)Floor(0,Vector3.zero);Physics.SyncTransforms();likes.RestoreBalance(0);}
 static void Place(Vector3 relative){motor.Teleport(origin+relative,Quaternion.identity);falls.ResetTracking();for(int i=0;i<20;i++)Step(Vector2.zero);}
 static bool Drop(float height,out float rise){Place(new Vector3(0,height,0));float launch=0,peak=0;bool bounced=false;for(int i=0;i<500;i++){Step(Vector2.zero);if(!bounced&&pad.LaunchCount>0){bounced=true;launch=peak=motor.transform.position.y;}if(bounced){peak=Mathf.Max(peak,motor.transform.position.y);if(motor.VerticalSpeed<=0)break;}}rise=peak-launch;return bounced;}
 public static object Run(){
  if(!EditorApplication.isPlaying)throw new Exception("Play prototype first");Directory.CreateDirectory(Output);results=new List<object>();motor=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();falls=motor.GetComponent<FallTracker>();likes=motor.GetComponent<LikesSystem>();camera=Camera.main.GetComponent<ThirdPersonOrbitCamera>();animator=motor.GetComponent<Animator>();
  var oldPos=motor.transform.position;var oldRot=motor.transform.rotation;var cameraRot=camera.transform.rotation;bool me=motor.enabled,fe=falls.enabled,le=likes.enabled,ce=camera.enabled;long oldBalance=likes.Balance;
  try{motor.enabled=falls.enabled=camera.enabled=false;likes.enabled=true;camera.transform.rotation=Quaternion.identity;
   Prepare();float measured;bool dropped=Drop(4,out measured);Check("Top landing launches; height matches 5x default",dropped&&Mathf.Abs(measured-6.125f)<.12f,new {measured,setting=6.125f});
   Prepare();bool fast=Drop(100,out measured);Check("100m high-speed fall cannot tunnel through pad",fast,new {rise=measured,launchCount=pad.LaunchCount});
   Prepare();Place(new Vector3(0,.1f,2.8f));camera.transform.rotation=Quaternion.Euler(0,180,0);bool normal=false;for(int i=0;i<100;i++){Step(Vector2.up,i==0);if(pad.LaunchCount>0){normal=true;break;}}Check("Normal jump can land and launch",normal);
   Prepare();Place(new Vector3(0,.1f,4.5f));camera.transform.rotation=Quaternion.Euler(0,180,0);for(int i=0;i<15;i++)Step(Vector2.up,false,true);bool dash=false;for(int i=0;i<100;i++){Step(Vector2.up,i==0,true);if(pad.LaunchCount>0){dash=true;break;}}Check("Dash jump can land and launch",dash);
   Prepare();Place(new Vector3(2.3f,.1f,0));camera.transform.rotation=Quaternion.identity;for(int i=0;i<70;i++)Step(Vector2.left);Check("Side contact does not launch",pad.LaunchCount==0,new {count=pad.LaunchCount});
   Prepare(false);motor.RestoreRuntimeState(origin+new Vector3(0,-2.3f,0),Quaternion.identity,Vector3.zero,18,false);falls.ResetTracking();likes.RestoreBalance(0);for(int i=0;i<30;i++)Step(Vector2.zero);Check("Underside contact does not launch",pad.LaunchCount==0);
   Prepare();Drop(3,out measured);float startX=motor.transform.position.x;for(int i=0;i<40;i++)Step(Vector2.right);Check("Existing WASD air steering remains available",motor.transform.position.x-startX>1,new {horizontal=motor.transform.position.x-startX});
   Prepare();pad.EnableBounce=false;Place(new Vector3(0,3,0));for(int i=0;i<180;i++)Step(Vector2.zero);Check("Disabled gimmick is a solid decoration",pad.LaunchCount==0&&motor.IsGrounded);
   Prepare();pad.RetriggerDelay=0;Drop(3,out measured);for(int i=0;i<180&&pad.LaunchCount<2;i++)Step(Vector2.zero);Check("Re-landing re-arms; fixture cooldown zero for synchronous clock",pad.LaunchCount>=2);
   Prepare();Drop(3,out measured);long balance=likes.Balance;int count=pad.LaunchCount;for(int i=0;i<180;i++)Step(Vector2.zero);Check("Same-contact cooldown; no bonus from boosted height",pad.LaunchCount==count&&likes.Balance==balance,new {launches=pad.LaunchCount,balance=likes.Balance});
   Prepare();pad.RetriggerDelay=100;Drop(3,out measured);for(int i=0;i<180;i++)Step(Vector2.zero);pad.RetriggerDelay=0;for(int i=0;i<30;i++)Step(Vector2.zero);Check("Standing contact does not re-fire when cooldown expires",pad.LaunchCount==1);
   for(int i=0;i<100&&pad.LaunchCount<2;i++)Step(Vector2.zero,i==0);Check("A fresh jump and landing re-arms after blocked cooldown",pad.LaunchCount==2);
   // A grounded launch reference is captured before takeoff. Launch height never becomes the reward reference.
   foreach(float lower in new[]{0f,5f,-2f}){
    Prepare(false);Floor(0,new Vector3(4,0,0),2);Place(new Vector3(4,.1f,0));likes.RestoreBalance(0);likes.Tick(.02f);float reference=motor.transform.position.y;motor.LaunchToHeight(6.125f,.02f);falls.Sample(false,motor.VerticalSpeed);
    foreach(var c in fixture.GetComponentsInChildren<Collider>())c.enabled=false;
    Floor(-lower,Vector3.zero,6);Physics.SyncTransforms();int maxExpected=0;bool landed=false;for(int i=0;i<300;i++){Step(motor.transform.position.x>origin.x+.1f?Vector2.left:Vector2.zero);maxExpected=Math.Max(maxExpected,likes.ExpectedLikes);if(motor.IsGrounded){landed=true;break;}}
    long expected=lower>0?(long)lower:0;Check("Assisted jump reward to "+lower+"m lower",landed&&likes.Balance==expected,new {landed,balance=likes.Balance,expected,maxExpected,reference,end=motor.transform.position.y});
   }
   Prepare(false);Floor(20,new Vector3(4,0,0),2);Place(new Vector3(4,20.1f,0));likes.RestoreBalance(0);likes.Tick(.02f);
   for(int i=0;i<240&&pad.LaunchCount==0;i++)Step(motor.transform.position.x>origin.x+.1f?Vector2.left:Vector2.zero);
   long incoming=likes.Balance;for(int i=0;i<40;i++)Step(Vector2.zero);Check("Incoming genuine fall settles once before bounce",pad.LaunchCount==1&&incoming==19&&likes.Balance==incoming,new {balance=incoming,expected=19,launches=pad.LaunchCount});
   Prepare();var before=pad.GetComponentsInChildren<Collider>().Select(c=>c.bounds.ToString()).ToArray();pad.Animate(0);var compressed=pad.Visual.localScale;pad.Animate(.48f);var after=pad.GetComponentsInChildren<Collider>().Select(c=>c.bounds.ToString()).ToArray();Check("Squash changes visuals, not fixed colliders",compressed.y<1&&before.SequenceEqual(after));
   Check("Particle and replaceable sound are assigned",pad.PopEffect&&pad.PopAudio&&pad.BounceSound);
  }catch(Exception e){Check("Exception",false,e.ToString());}
  finally{if(fixture)UnityEngine.Object.DestroyImmediate(fixture);motor.Teleport(oldPos,oldRot);motor.enabled=me;falls.enabled=fe;falls.ResetTracking();likes.RestoreBalance(oldBalance);likes.enabled=le;camera.transform.rotation=cameraRot;camera.enabled=ce;camera.SnapToTarget();}
  File.WriteAllText(Output+"/PlayTests.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));return results;
 }
 public static void Capture(string name,Vector3 position,Vector3 target){Directory.CreateDirectory(Output);var g=new GameObject("RuntimeOnly_GummyCapture");var c=g.AddComponent<Camera>();c.CopyFrom(Camera.main);c.enabled=false;c.fieldOfView=(name.Contains("Apex")||name.Contains("JumpAndCamera"))?58:42;c.transform.position=position;c.transform.LookAt(target);var old=RenderTexture.active;var rt=RenderTexture.GetTemporary(1280,900,24);var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();File.WriteAllBytes(Output+"/"+name+".png",tex.EncodeToPNG());}finally{c.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(g);}}
}
}
