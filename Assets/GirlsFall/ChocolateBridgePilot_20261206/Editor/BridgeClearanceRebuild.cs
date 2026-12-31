using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using GirlsFall.ChocolateBridge;
namespace GirlsFall.BridgeClearance.Editor {
[Serializable] public class Route { public string id;public Vector3[] points;public float width; }
[Serializable] public class Plan { public Route[] routes; }
public static class BridgeClearanceRebuild {
 public const string Output="Captures/BridgeClearanceRebuild_20261213",Root="Assets/GirlsFall/ChocolateBridgePilot_20261206",Group="Rebuilt_Separated_Connections";
 static Vector3 Flat(Vector3 v){v.y=0;return v;}
 static Route Approach(){
  var control=new[]{new Vector3(-325.105072f,78,-40.2002335f),new Vector3(-342,80,-48),new Vector3(-359,83,-34),new Vector3(-356,84,-22),new Vector3(-345,85,-15)};
  var p=new List<Vector3>{control[0]};for(int i=1;i<control.Length;i++){int n=Mathf.CeilToInt(Flat(control[i]-control[i-1]).magnitude/3.3f);for(int j=1;j<=n;j++)p.Add(Vector3.Lerp(control[i-1],control[i],j/(float)n));}
  return new Route{id="Approach",points=p.ToArray(),width=2.75f};
 }
 static GameObject Model(string asset,Transform parent,string name,Vector3 p,Quaternion q,Vector3 scale){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+asset+".prefab");var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);g.name=name;g.transform.SetPositionAndRotation(p,q);g.transform.localScale=scale;return g;}
 static void Platform(Transform parent,Route route,int i){
  var p=route.points[i];var d=Flat(route.points[Math.Min(i+1,route.points.Length-1)]-route.points[Math.Max(0,i-1)]).normalized;var q=Quaternion.LookRotation(d);
  var g=Model("DeckSlab",parent,route.id+"_ChocolateRoof_"+i,p,q,new Vector3(route.width/3.63f,.65f,route.width/.99f));
  var c=g.AddComponent<BoxCollider>();c.center=g.GetComponent<MeshFilter>().sharedMesh.bounds.center;c.size=g.GetComponent<MeshFilter>().sharedMesh.bounds.size;
  var surface=g.AddComponent<GirlsFall.CandyAreaGraybox.GrayboxStageSurface>();surface.stage=2;
  if(i%4==2){var r=g.GetComponent<MeshRenderer>();var white=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/CB_Dark.mat");r.sharedMaterials=Enumerable.Repeat(white,r.sharedMaterials.Length).ToArray();}
  if(i%5==0)Model("WhippedCream",g.transform,"Roof_Cream_Marker",p+q*new Vector3(route.width*.35f,0,-route.width*.35f),q,Vector3.one*.6f);
 }
 public static object Build(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play first");var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!=GirlsFall.ChocolateBridge.Editor.ChocolateBridgeBuilder.ScenePath)throw new Exception("Latest prototype only");
  var cfg=UnityEngine.Object.FindFirstObjectByType<ChocolateBridgeSettings>();var stage=cfg.transform.parent.parent;if(stage.Find(Group))throw new Exception("Already rebuilt");
  var layout=AssetDatabase.LoadAssetAtPath<GirlsFall.CandyAreaGraybox.CandyAreaLayout>("Assets/GirlsFall/Areas/CandyKingdom/Data/CandyArea01_Layout.asset");
  var safe=layout.paths.First(p=>p.id=="S2_Fork2_SAFE").jumps.ToArray();var risk=layout.paths.First(p=>p.id=="S2_Fork2_RISK").jumps.ToArray();
  // Separate the two onward branches without changing their junctions or height profile.
  for(int i=1;i<safe.Length-1;i++)safe[i]+=Vector3.right*(4*Mathf.Sin(Mathf.PI*i/(safe.Length-1)));
  for(int i=1;i<risk.Length-1;i++)risk[i]+=Vector3.forward*(4*Mathf.Sin(Mathf.PI*i/(risk.Length-1)));
  var plan=new Plan{routes=new[]{Approach(),new Route{id="SAFE",points=safe,width=2.65f},new Route{id="RISK",points=risk,width=1.7f}}};
  var remove=new List<GameObject>();
  foreach(string branch in new[]{"S2_Fork1_SAFE","S2_Fork1_RISK","S2_Fork2_SAFE","S2_Fork2_RISK"}){
   foreach(Transform t in stage.Find(branch)){
    bool legacy=t.name.StartsWith("Cookie_Crag")||t.name.StartsWith("Chocolate_CakeShelf")||t.name=="LandingInset"||t.name=="Mountain_Cliff_Mass"||t.name=="Roof_Return_Ramp"||t.name=="Cream_Section_Identifier"||t.name=="Solid_Frosting_Band"||t.name=="Branch_Direction_Marker";
    if(branch=="S2_Fork1_SAFE"&&t.name=="Continuous_Roof_Ledge_Bridge")legacy=true;
    if(legacy)remove.Add(t.gameObject);
   }
  }
  var approved=cfg.transform.Find("Approved_Pilot_Visuals");if(approved)remove.Add(approved.gameObject);
  var rest=cfg.transform.root.Find("CandyWorld_SolidDecoration/SweetRest_S2_Fork2");if(rest)remove.Add(rest.gameObject);
  var objects=remove.SelectMany(g=>g.GetComponentsInChildren<Component>(true).Cast<UnityEngine.Object>().Concat(g.GetComponentsInChildren<Transform>(true).Select(t=>(UnityEngine.Object)t.gameObject))).ToHashSet();
  var refs=new List<string>();foreach(var m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None)){if(!m||objects.Contains(m))continue;var it=new SerializedObject(m).GetIterator();while(it.NextVisible(true))if(it.propertyType==SerializedPropertyType.ObjectReference&&it.objectReferenceValue&&objects.Contains(it.objectReferenceValue))refs.Add(m.GetType().Name+"."+it.propertyPath);}
  if(refs.Count>0)throw new Exception("Referenced deletion candidates: "+string.Join(",",refs));
  Directory.CreateDirectory(Output);var removed=remove.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Select(t=>new{path=AnimationUtility.CalculateTransformPath(t,null),position=t.position.ToString(),colliders=t.GetComponents<Collider>().Length,renderers=t.GetComponents<Renderer>().Length}).ToArray();
  File.WriteAllText(Output+"/RemovedObjects.json",Newtonsoft.Json.JsonConvert.SerializeObject(removed,Newtonsoft.Json.Formatting.Indented));
  foreach(var g in remove)UnityEngine.Object.DestroyImmediate(g);
  var root=new GameObject(Group).transform;root.SetParent(stage);
  foreach(var route in plan.routes){var parent=new GameObject(route.id).transform;parent.SetParent(root);for(int i=1;i<route.points.Length-1;i++)Platform(parent,route,i);}
  CompleteAbutments();
  File.WriteAllText(Output+"/Plan.json",JsonUtility.ToJson(plan,true));
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Physics.SyncTransforms();return new{removedRoots=remove.Count,removedObjects=removed.Length,platforms=plan.routes.Sum(r=>r.points.Length-2),approach=plan.routes[0].points.Length};
 }
 public static object CompleteAbutments(){
  if(EditorApplication.isPlaying)throw new Exception("Edit scene required");
  var cfg=UnityEngine.Object.FindFirstObjectByType<ChocolateBridgeSettings>();var parent=cfg.transform.parent.Find("Bridge_Architectural_Supports");var source=cfg.transform.parent.Find("Waffle_Bridge_Support_1");int count=0;
  foreach(int i in new[]{0,86}){
   string name=i==0?"Entry_Waffle_Abutment":"Exit_Waffle_Abutment";if(parent.Find(name))continue;
   var d=Flat(cfg.Path[Math.Min(86,i+1)]-cfg.Path[Math.Max(0,i-1)]).normalized;var q=Quaternion.LookRotation(d);var center=cfg.Path[i]+d*(i==0?3:-2);float length=i==0?12:8;
   var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));g.transform.SetParent(parent);g.transform.SetPositionAndRotation(center-Vector3.up*7.7f,q);g.transform.localScale=new Vector3(7,14,length);
   var mesh=source.GetComponent<MeshFilter>().sharedMesh;g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterials=source.GetComponent<MeshRenderer>().sharedMaterials;g.GetComponent<BoxCollider>().center=mesh.bounds.center;g.GetComponent<BoxCollider>().size=mesh.bounds.size;
   var cap=Model("DeckSlab",parent,name+"_Chocolate_Coping",center-Vector3.up*.65f,q,new Vector3(7.5f/3.63f,.65f,(length+.5f)/.99f));var box=cap.AddComponent<BoxCollider>();box.center=cap.GetComponent<MeshFilter>().sharedMesh.bounds.center;box.size=cap.GetComponent<MeshFilter>().sharedMesh.bounds.size;
   for(int sign=-1;sign<=1;sign+=2)foreach(float z in new[]{-length*.4f,length*.4f})Model("WhippedCream",parent,name+"_Cream",center+q*new Vector3(sign*3.1f,-.65f,z),q,Vector3.one*1.6f);
   count++;
  }
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());return count;
 }
}
}
