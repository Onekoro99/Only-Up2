using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;
namespace GirlsFall.CandyAreaGraybox.Editor {
public static class GrayboxMantleHeights {
 public static void Profile(GrayboxPath p,CandyAreaDefinition d){
  if(p.originalJumpHeights!=null&&p.originalJumpHeights.Length==p.jumps.Length)for(int j=0;j<p.jumps.Length;j++){var v=p.jumps[j];v.y=p.originalJumpHeights[j];p.jumps[j]=v;}
  p.mantleIndices=new int[0];
  if(!d.enableMantleSteps||p.recovery||p.fork!=1+(p.stage-1)%3||p.jumps.Length<7)return;
  if(p.originalJumpHeights==null||p.originalJumpHeights.Length!=p.jumps.Length)p.originalJumpHeights=p.jumps.Select(v=>v.y).ToArray();
  int i=p.stage==1?3:Mathf.Clamp(p.jumps.Length/2,3,p.jumps.Length-4);
  var point=p.jumps[i];point.y=p.jumps[i-1].y+(p.hard?d.riskMantleRise:d.safeMantleRise);p.jumps[i]=point;p.mantleIndices=new[]{i};
 }
 [MenuItem("Tools/Girls Fall/Candy Kingdom Graybox/4 - Apply Mantle Step Heights")]
 public static void Apply(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");
  if(SceneManager.GetActiveScene().path!=CandyAreaBuilder.ScenePath||SceneManager.GetActiveScene().isDirty)throw new Exception("Open and save Candy Kingdom Graybox first");
  var layout=AssetDatabase.LoadAssetAtPath<CandyAreaLayout>(CandyAreaBuilder.LayoutPath);var d=layout.definition;
  string backup="Backups/GrayboxMantleApply_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);
  foreach(var file in new[]{CandyAreaBuilder.ScenePath,CandyAreaBuilder.LayoutPath,CandyAreaBuilder.DefinitionPath})File.Copy(file,backup+"/"+Path.GetFileName(file));
  var all=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
  var updates=new List<Action>();var report=new List<string>();
  foreach(var p in layout.paths){
   var old=p.jumps.ToArray();Profile(p,d);var parent=all.Single(t=>t.name==p.id);
   for(int i=1;i<p.jumps.Length-1;i++){
    float delta=p.jumps[i].y-old[i].y;if(Mathf.Abs(delta)<.0001f)continue;
    string[] names={"Macaron_Island_"+i,"Cookie_Crag_"+i,"Roof_Awning_"+i,"Castle_WindowLedge_"+i,"Chocolate_CakeShelf_"+i};
    var foot=parent.Cast<Transform>().Single(t=>names.Contains(t.name));
    var attached=parent.Cast<Transform>().Where(t=>new Vector2(t.position.x-old[i].x,t.position.z-old[i].z).magnitude<.02f&&t.position.y<=old[i].y+.05f&&t.position.y>old[i].y-13).ToArray();
    if(!attached.Contains(foot))throw new Exception("Missing foot "+p.id+" "+i);
    foreach(var t in attached){var item=t;updates.Add(()=>item.position+=Vector3.up*delta);}
    report.Add(p.id+" step "+i+": "+old[i].y.ToString("F3")+" -> "+p.jumps[i].y.ToString("F3")+"m; rise "+(p.jumps[i].y-p.jumps[i-1].y).ToString("F2")+"m; parts="+attached.Length);
   }
  }
  foreach(var move in updates)move();
  var player=UnityEngine.Object.FindFirstObjectByType<OnlyUpPrototype.PrototypePlayerMotor>();
  if(player.GetComponents<OnlyUpPrototype.LedgeClimbController>().Length!=1||player.GetComponents<OnlyUpPrototype.LedgeClimbPose>().Length!=1)throw new Exception("Expected one ledge controller and pose on player");
  // Keep the original player spawn/camera and all route endpoints intact.
  EditorUtility.SetDirty(layout);AssetDatabase.SaveAssetIfDirty(layout);EditorUtility.SetDirty(d);AssetDatabase.SaveAssetIfDirty(d);
  Physics.SyncTransforms();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
  Directory.CreateDirectory("Library/CandyKingdomGraybox");File.WriteAllLines("Library/CandyKingdomGraybox/MantleHeightChanges.txt",report);Debug.Log("Mantle heights applied: "+report.Count+" steps; XZ, widths, gaps, junctions and walk geometry preserved");
 }
}
}
