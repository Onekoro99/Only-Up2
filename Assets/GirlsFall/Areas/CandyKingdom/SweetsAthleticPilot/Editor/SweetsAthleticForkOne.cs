using System;using System.Linq;using System.Collections.Generic;using System.Reflection;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using GirlsFall.CandyAreaGraybox;
namespace GirlsFall.SweetsAthletic.Editor {
public static class SweetsAthleticForkOne {
 public const string RootName="SweetsAthletic_S1_Fork1";
 public const string OldPath="CandyKingdom_Area01_Graybox/Stage_1_お菓子の街/S1_Fork1_SAFE/Continuous_Roof_Ledge_Bridge";
 public static GrayboxPath Source(){return AssetDatabase.LoadAssetAtPath<CandyAreaLayout>(GirlsFall.CandyAreaGraybox.Editor.CandyAreaBuilder.LayoutPath).paths.First(p=>p.id=="S1_Fork1_SAFE");}
 public static List<SweetsAthleticPilot.Step> Plan(){
  var src=Source();var list=new List<SweetsAthleticPilot.Step>();
  for(int i=0;i<src.walk.Length;i++){
   var top=src.walk[i];bool mantle=i==16;if(mantle)top.y=src.walk[i-1].y+1.55f;
   string kind=i<10?"Candy":i<22?"Chocolate":i<34?"Cookie":i%3==0?"Chocolate":"Wafer";
   float w=kind=="Candy"?2.2f:3f;float l=kind=="Candy"?2.15f:kind=="Wafer"?2.6f:2.65f;
   if(kind=="Cookie"){w=2.8f;l=w;}
   if(i==0||i==src.walk.Length-1){kind="Cookie";w=l=4;}
   if(i==15||i==16){kind="Chocolate";w=l=3.2f;}
   // Entrance B lands near point 31 and merges at point 30. Preserve both heights.
   if(i==30||i==31){kind="Wafer";w=4;l=3.6f;}
   var f=SweetsAthleticPilot.Flat(src.walk[Mathf.Min(i+1,src.walk.Length-1)]-src.walk[Mathf.Max(0,i-1)]);
   list.Add(new SweetsAthleticPilot.Step{top=top,width=w,length=l,kind=kind,mantle=mantle,rotation=Quaternion.LookRotation(f)});
  }return list;
 }
 static GameObject Old(){return Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.gameObject.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene()&&t.name=="Continuous_Roof_Ledge_Bridge"&&t.parent.name=="S1_Fork1_SAFE").gameObject;}
 static void Guard(){if(EditorApplication.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=SweetsAthleticPilot.ScenePath)throw new Exception("Stop Play and open CandyKingdom_SweetsAthletic_Pilot scene.");}
 [MenuItem("Tools/Girls Fall/Sweets Athletic Fork1/1 - Build Replacement")]
 public static void Build(){
  Guard();var old=Old();var factory=typeof(SweetsAthleticPilot).GetMethod("Platform",BindingFlags.Static|BindingFlags.NonPublic);
  if(factory==null)throw new Exception("Existing sweets factory is missing.");
  var previous=Resources.FindObjectsOfTypeAll<Transform>().FirstOrDefault(t=>t.name==RootName&&t.gameObject.scene==old.scene);
  if(previous)Undo.DestroyObjectImmediate(previous.gameObject);
  var root=new GameObject(RootName);Undo.RegisterCreatedObjectUndo(root,"Create Fork1 sweets athletic");
  var plan=Plan();for(int i=0;i<plan.Count;i++)factory.Invoke(null,new object[]{plan[i],root.transform,i,false});
  Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(old.scene);EditorSceneManager.SaveScene(old.scene);
 }
 [MenuItem("Tools/Girls Fall/Sweets Athletic Fork1/2 - Activate Replacement")]
 public static void Activate(){
  Guard();var old=Old();var root=Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.name==RootName&&t.gameObject.scene==old.scene);
  Undo.RecordObjects(new UnityEngine.Object[]{old.GetComponent<MeshRenderer>(),old.GetComponent<MeshCollider>(),root.gameObject},"Activate Fork1 sweets");
  root.gameObject.SetActive(true);old.GetComponent<MeshRenderer>().enabled=false;old.GetComponent<MeshCollider>().enabled=false;
  EditorSceneManager.MarkSceneDirty(old.scene);EditorSceneManager.SaveScene(old.scene);
 }
 [MenuItem("Tools/Girls Fall/Sweets Athletic Fork1/Restore Original Fork1")]
 public static void Restore(){
  Guard();var old=Old();var root=Resources.FindObjectsOfTypeAll<Transform>().First(t=>t.name==RootName&&t.gameObject.scene==old.scene);
  root.gameObject.SetActive(false);old.GetComponent<MeshRenderer>().enabled=true;old.GetComponent<MeshCollider>().enabled=true;
  EditorSceneManager.MarkSceneDirty(old.scene);EditorSceneManager.SaveScene(old.scene);
 }
 [MenuItem("Tools/Girls Fall/Sweets Athletic Fork1/3 - Play from Start A")]
 public static void Play(){SessionState.SetBool("SweetsPilot.PositionPlayer",false);SessionState.SetBool("SweetsPilot.PositionStartA",true);SweetsAthleticPilot.Play();}
}
}