using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace GirlsFall.ChocolateBridge.Editor {
public static class BridgeAreaRecompose {
 public const string Output="Captures/BridgeRecompose_20261213";
 const string Group="Bridge_Architectural_Supports";
 static Transform root; static ChocolateBridgeSettings cfg;
 static GameObject Model(string asset,string name,Vector3 p,Quaternion q,Vector3 scale){
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(ChocolateBridgeBuilder.Root+"/Prefabs/"+asset+".prefab");
  var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);g.name=name;g.transform.SetPositionAndRotation(p,q);g.transform.localScale=scale;return g;
 }
 static void BoxColliderFor(GameObject g){var f=g.GetComponent<MeshFilter>();var c=g.AddComponent<BoxCollider>();c.center=f.sharedMesh.bounds.center;c.size=f.sharedMesh.bounds.size;}
 static void Rope(Vector3 a,Vector3 b){var d=b-a;Model("BraidedRope","Anchored_Chocolate_Cable",a,Quaternion.LookRotation(d),new Vector3(1.7f,1.7f,d.magnitude));}
 static void Portal(Vector3 p,Vector3 direction,bool middle){
  var q=Quaternion.LookRotation(direction);var side=q*Vector3.right;float half=middle?4.0f:3.15f;
  for(int sign=-1;sign<=1;sign+=2){
   var foot=p+side*(sign*half)-Vector3.up*.8f;
   var post=Model("MajorPost",middle?"Tower_Cream_Pylon":"Gateway_Chocolate_Pylon",foot,q,new Vector3(1.8f,1.35f,1.8f));BoxColliderFor(post);
   Model("WhippedCream","Pylon_Whipped_Crown",foot+Vector3.up*6.25f,q,Vector3.one*2.2f);
   Model("Cherry","Pylon_Cherry",foot+Vector3.up*7.4f,q,Vector3.one*2);
   Model("CandyLantern","Gateway_Lantern",p+side*(sign*(half-.85f))+Vector3.up*3.8f,q,Vector3.one*1.1f);
   Model("ConnectionShoe","Deck_Anchor_Shoe",p+side*(sign*2.3f)-Vector3.up*.55f,q,Vector3.one*2);
   // Short anchored diagonal cables stay outside the 3.6 m walking corridor.
   Rope(foot+Vector3.up*5.9f,p+side*(sign*2.3f)+direction*4+Vector3.up*3.6f);
   Rope(foot+Vector3.up*5.9f,p+side*(sign*2.3f)-direction*4+Vector3.up*3.6f);
  }
  Model("DeckSlab","Chocolate_Gateway_Lintel",p+Vector3.up*5.9f,q,new Vector3((half*2+1.8f)/3.63f,1.4f,1.2f));
  Model("HeartCandy","Gateway_Heart_Crest",p+Vector3.up*6.45f,q,Vector3.one*1.6f);
 }
 [MenuItem("Tools/Girls Fall/Chocolate Suspension Pilot/7 - Recompose Bridge Surroundings")]
 public static object Build(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!=ChocolateBridgeBuilder.ScenePath)throw new Exception("Latest prototype scene required");
  cfg=UnityEngine.Object.FindFirstObjectByType<ChocolateBridgeSettings>();var parent=cfg.transform.parent;
  if(parent.Find(Group))throw new Exception("Already recomposed: avoid duplicate generation");
  Directory.CreateDirectory(Output);var changes=new List<object>();
  foreach(var t in parent.Cast<Transform>().Where(t=>t.name=="Roof_Return_Ramp"||t.name=="Cream_Section_Identifier").ToArray()){
   changes.Add(new{action="disable obsolete object and all child colliders",name=t.name,position=t.position.ToString(),colliders=t.GetComponentsInChildren<Collider>(true).Length});foreach(var c in t.GetComponentsInChildren<Collider>(true))c.enabled=false;t.gameObject.SetActive(false);
  }
  var masses=parent.Cast<Transform>().Where(t=>t.name=="Mountain_Cliff_Mass").OrderBy(t=>t.position.x).ToArray();
  for(int k=0;k<masses.Length;k++){
   int index=k==0?42:62;var t=masses[k];var p=cfg.Path[index];var d=Vector3.ProjectOnPlane(cfg.Path[index+1]-cfg.Path[index-1],Vector3.up).normalized;
   changes.Add(new{action="resize/reorient support tower including its collider",name=t.name,oldPosition=t.position.ToString(),oldScale=t.localScale.ToString(),newTop=(p.y-.9f)});
   t.name="Waffle_Bridge_Support_"+(k+1);t.position=p-Vector3.up*16.9f;t.rotation=Quaternion.LookRotation(d);t.localScale=new Vector3(10,32,9);
  }
  var rest=GameObject.Find("CandyKingdom_Area01_Graybox/CandyWorld_SolidDecoration/SweetRest_S2_Fork2");
  if(rest){changes.Add(new{action="disable obsolete cookie overlook and access wafer",name=rest.name,colliders=rest.GetComponentsInChildren<Collider>(true).Length});foreach(var c in rest.GetComponentsInChildren<Collider>(true))c.enabled=false;rest.SetActive(false);}
  // Regenerate the same approved bridge after removing obsolete ramp clearance detours.
  // Path, bridge width, heights, walking collider and authored kit remain unchanged.
  ChocolateBridgeBuilder.Expand();
  root=new GameObject(Group).transform;root.SetParent(parent);
  foreach(int index in new[]{42,62}){
   var p=cfg.Path[index];var d=Vector3.ProjectOnPlane(cfg.Path[index+1]-cfg.Path[index-1],Vector3.up).normalized;var q=Quaternion.LookRotation(d);
   var cap=Model("DeckSlab","Tower_Chocolate_Coping",p-Vector3.up*.65f,q,new Vector3(2.95f,.65f,9.6f));BoxColliderFor(cap);
   for(int sign=-1;sign<=1;sign+=2){
    Model("WhippedCream","Tower_Cream_Corner",p+q*new Vector3(sign*4.35f,-.7f,3.7f),q,Vector3.one*2);
    Model("WhippedCream","Tower_Cream_Corner",p+q*new Vector3(sign*4.35f,-.7f,-3.7f),q,Vector3.one*2);
   }
   Portal(p,d,true);
  }
  foreach(int index in new[]{0,86}){
   var p=cfg.Path[index];var d=Vector3.ProjectOnPlane(cfg.Path[Math.Min(86,index+1)]-cfg.Path[Math.Max(0,index-1)],Vector3.up).normalized;var q=Quaternion.LookRotation(d);
   var foot=Model("DeckSlab","Chocolate_Abutment_Fascia",p-Vector3.up*.55f,q,new Vector3(2,.75f,4));BoxColliderFor(foot);
   Portal(p+d*(index==86?-6f:6f),d,false);
  }
  // Existing exit stepping stones are the real onward route, so retain their colliders.
  // Remove only the obsolete orange ground stripe, replaced by readable direction signs.
  foreach(var t in parent.Cast<Transform>().Where(t=>t.name=="Branch_Direction_Marker").ToArray()) {foreach(var c in t.GetComponentsInChildren<Collider>(true))c.enabled=false;t.gameObject.SetActive(false);changes.Add(new{action="disable obsolete direction stripe",name=t.name,position=t.position.ToString()});}
  FinishJunctions();
  File.WriteAllText(Output+"/Changes.json",Newtonsoft.Json.JsonConvert.SerializeObject(changes,Newtonsoft.Json.Formatting.Indented));
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  return new{changes=changes.Count,newColliders=root.GetComponentsInChildren<Collider>().Length};
 }
 public static object FinishJunctions(){
  if(EditorApplication.isPlaying)throw new Exception("Edit scene required");
  cfg=UnityEngine.Object.FindFirstObjectByType<ChocolateBridgeSettings>();root=cfg.transform.parent.Find(Group);
  int count=0;foreach(int i in new[]{0,86}){
   string name="Chocolate_Junction_Landing_"+i;if(root.Find(name))continue;
   var junction=cfg.transform.parent.parent.Cast<Transform>().Single(t=>t.name=="Junction_S2"&&Vector3.Distance(t.position,cfg.Path[i]-Vector3.up*.5f)<.1f);
   var old=junction.GetComponent<MeshRenderer>();old.enabled=false;
   var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(root);
   g.transform.SetPositionAndRotation(junction.position-Vector3.up*.025f,junction.rotation);g.transform.localScale=junction.lossyScale;
   g.GetComponent<MeshFilter>().sharedMesh=junction.GetComponent<MeshFilter>().sharedMesh;
   var material=AssetDatabase.LoadAssetAtPath<Material>(ChocolateBridgeBuilder.Root+"/Materials/CB_Milk.mat");
   g.GetComponent<MeshRenderer>().sharedMaterials=Enumerable.Repeat(material,g.GetComponent<MeshFilter>().sharedMesh.subMeshCount).ToArray();count++;
  }
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return count;
 }
 public static object Audit(){
  cfg=UnityEngine.Object.FindFirstObjectByType<ChocolateBridgeSettings>();var parent=cfg.transform.parent;Physics.SyncTransforms();
  var hits=new List<object>();for(int i=1;i<cfg.Path.Length-1;i++){
   var dir=Vector3.ProjectOnPlane(cfg.Path[i+1]-cfg.Path[i-1],Vector3.up).normalized;
   foreach(var c in Physics.OverlapBox(cfg.Path[i]+Vector3.up*1.1f,new Vector3(1.55f,.95f,.55f),Quaternion.LookRotation(dir),~0,QueryTriggerInteraction.Ignore)){
    if(c.transform==cfg.OriginalBridge||c.GetComponentInParent<OnlyUpPrototype.PrototypePlayerMotor>())continue;
    hits.Add(new{index=i,name=c.name,path=AnimationUtility.CalculateTransformPath(c.transform,null)});
   }
  }
  var inactive=parent.Cast<Transform>().Where(t=>!t.gameObject.activeSelf).Select(t=>new{t.name,activeColliders=t.GetComponentsInChildren<Collider>(true).Count(c=>c.enabled&&c.gameObject.activeInHierarchy)}).ToArray();
  var result=new{walkingObstructions=hits,inactive,bridgeCollider=cfg.OriginalBridge.GetComponent<Collider>().enabled};
  File.WriteAllText(Output+"/Clearance.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
 }
}
}
