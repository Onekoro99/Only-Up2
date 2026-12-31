using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using OnlyUpPrototype;using GirlsFall.CandyAreaGraybox;
namespace GirlsFall.SweetsAthletic.Editor {
public static class GroundAutoReturnSetup {
 [MenuItem("Tools/Girls Fall/Ground Auto Return/Configure Current Pilot")]
 public static void Configure(){
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(EditorApplication.isPlaying||scene.path!=SweetsAthleticPilot.ScenePath)throw new Exception("Stop Play and open sweets pilot scene.");
  var player=UnityEngine.Object.FindFirstObjectByType<PrototypePlayerMotor>();var respawn=player.GetComponent<StageRespawn>();var so=new SerializedObject(respawn);
  var start=so.FindProperty("startPoint").objectReferenceValue as Transform;if(!start)throw new Exception("Existing StartPoint missing.");
  var ground=GameObject.Find("CandyKingdom_Area01_Graybox/LowestCandyGround_Continuous");
  var floors=ground.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger&&c.name.StartsWith("CookieGround_")).ToArray();
  if(floors.Length!=9)throw new Exception("Expected nine ground tiles.");
  var previous=GameObject.Find("GroundAutoReturn_Exclusions");if(previous)Undo.DestroyObjectImmediate(previous);
  var root=new GameObject("GroundAutoReturn_Exclusions");Undo.RegisterCreatedObjectUndo(root,"Configure ground return exclusions");
  var entrances=AssetDatabase.LoadAssetAtPath<GirlsFall.RecoveryPhaseOne.RecoveryPhaseOneLayout>(GirlsFall.RecoveryPhaseOne.Editor.RecoveryPhaseOneBuilder.DataPath);
  var points=new[]{start.position,entrances.courses[0].start,entrances.courses[1].start};
  var boxes=new Collider[points.Length];for(int i=0;i<points.Length;i++){
   var g=new GameObject("Exclusion_Entrance_"+(char)('A'+i));g.transform.SetParent(root.transform,false);g.transform.position=new Vector3(points[i].x,2.5f,points[i].z);
   var box=g.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(120,5,120);boxes[i]=box;
  }
  var auto=player.GetComponent<GroundAutoReturn>();if(!auto)auto=Undo.AddComponent<GroundAutoReturn>(player.gameObject);
  Undo.RecordObject(auto,"Assign ground auto return");auto.ReturnSpawnPoint=start;auto.GroundReturnAreas=floors;auto.ExclusionAreas=boxes;auto.NotificationFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/GirlsFall/Fonts/NotoSansCJKjp-Regular.otf");
  EditorUtility.SetDirty(auto);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 }
}
}