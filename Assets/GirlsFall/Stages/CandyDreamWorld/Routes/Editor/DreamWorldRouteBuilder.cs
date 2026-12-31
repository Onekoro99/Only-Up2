
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using OnlyUpPrototype;
namespace GirlsFall.DreamWorldRoutes.Editor {
public static class DreamWorldRouteBuilder {
 public const string Root="Assets/GirlsFall/Stages/CandyDreamWorld/Routes";
 public const string ScenePath=Root+"/Scenes/CandyDreamWorld_RoutePreview.unity";
 public const string DataPath=Root+"/Data/RouteStage.asset";
 const string Connected="Assets/GirlsFall/Stages/CandyDreamWorld/Connected";
 static void StoreMesh(Mesh mesh,string path){var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!old){AssetDatabase.CreateAsset(mesh,path);return;}old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.normals=mesh.normals;old.uv=mesh.uv;old.subMeshCount=mesh.subMeshCount;for(int i=0;i<mesh.subMeshCount;i++)old.SetTriangles(mesh.GetTriangles(i),i);old.RecalculateBounds();old.RecalculateTangents();UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);AssetDatabase.SaveAssetIfDirty(old);}
 static Material Material(string key){var path=Root+"/Materials/"+key+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;var source=AssetDatabase.LoadAssetAtPath<Material>(Connected+"/Materials/"+key+".mat");if(!source)source=AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/Stages/CandyDreamWorld/Materials/"+key+".mat");m=new Material(source);m.name="Route_"+key;m.enableInstancing=true;AssetDatabase.CreateAsset(m,path);return m;}
 static void Import(){
  var path=Root+"/Models/DreamWorldRouteKit.fbx";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);var imp=(ModelImporter)AssetImporter.GetAtPath(path);imp.isReadable=true;imp.importAnimation=false;imp.SaveAndReimport();
  var kit=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
  try{foreach(var mf in kit.GetComponentsInChildren<MeshFilter>()){
   var mesh=UnityEngine.Object.Instantiate(mf.sharedMesh);mesh.name=mf.name;var matrix=Matrix4x4.Scale(new Vector3(-1,1,-1))*mf.transform.localToWorldMatrix;
   mesh.vertices=mesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();mesh.normals=mesh.normals.Select(n=>matrix.inverse.transpose.MultiplyVector(n).normalized).ToArray();for(int s=0;s<mesh.subMeshCount;s++)mesh.SetTriangles(mesh.GetTriangles(s),s);mesh.RecalculateBounds();mesh.RecalculateTangents();
   var target=Root+"/Meshes/"+mf.name+".asset";StoreMesh(mesh,target);mesh=AssetDatabase.LoadAssetAtPath<Mesh>(target);
   var visual=mesh;if(mf.name=="CookieStep"||mf.name=="MacaronStep"){var lifted=UnityEngine.Object.Instantiate(mesh);lifted.name=mf.name+"_Render";lifted.vertices=lifted.vertices.Select(v=>v+Vector3.up*.006f).ToArray();lifted.RecalculateBounds();var visualPath=Root+"/Meshes/"+mf.name+"_Render.asset";StoreMesh(lifted,visualPath);visual=AssetDatabase.LoadAssetAtPath<Mesh>(visualPath);}
   var go=new GameObject(mf.name);go.AddComponent<MeshFilter>().sharedMesh=visual;go.AddComponent<MeshRenderer>().sharedMaterials=mf.GetComponent<Renderer>().sharedMaterials.Select(m=>Material(m.name.Replace("RT_","").Split('.')[0])).ToArray();go.AddComponent<MeshCollider>().sharedMesh=mesh;PrefabUtility.SaveAsPrefabAsset(go,Root+"/Prefabs/"+go.name+".prefab");UnityEngine.Object.DestroyImmediate(go);
  }}finally{UnityEngine.Object.DestroyImmediate(kit);}
 }
 static Transform Group(string name,Transform p){var g=new GameObject(name);g.transform.SetParent(p,false);return g.transform;}
 static GameObject Put(string id,Transform parent){return (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+id+".prefab"),parent);}
 static void Reference(UnityEngine.Object target,string name,UnityEngine.Object value){var s=new SerializedObject(target);s.FindProperty(name).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 static void Label(Transform p,Vector3 point,string text){var g=Group("Label_"+text,p);g.position=point;var t=g.gameObject.AddComponent<TextMesh>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=64;t.characterSize=1.5f;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=new Color(.24f,.055f,.10f);t.text=text;g.GetComponent<Renderer>().sharedMaterial=t.font.material;}
 [MenuItem("Tools/Girls Fall/Dream World Routes/1 - Build Route Preview")]
 public static void Build(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play mode before rebuilding.");
  var active=SceneManager.GetActiveScene();if(active.path!=Connected+"/Scenes/CandyDreamWorld_Connected_Blockout.unity"&&active.path!=ScenePath)throw new Exception("Open the connected blockout or route preview scene.");
  for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Save open scenes before rebuilding.");
  foreach(var dir in new[]{"Data","Meshes","Materials","Prefabs","Scenes"})Directory.CreateDirectory(Root+"/"+dir);
  Import();
  var data=AssetDatabase.LoadAssetAtPath<DreamWorldRouteStageData>(DataPath);bool hadData=data!=null;var savedStart=hadData?data.start:Vector3.zero;var savedGoal=hadData?data.goal:Vector3.zero;if(!data){data=ScriptableObject.CreateInstance<DreamWorldRouteStageData>();AssetDatabase.CreateAsset(data,DataPath);}
  JsonUtility.FromJsonOverwrite(File.ReadAllText("ArtSource/Blender/CandyDreamWorld_Routes/RouteStageMetadata.json"),data);if(hadData){data.start=savedStart;data.goal=savedGoal;}EditorUtility.SetDirty(data);AssetDatabase.SaveAssetIfDirty(data);
  var castle=active.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="Castle_On_Connected_Summit").gameObject;
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
  var world=new GameObject("CandyDreamWorld_RoutePreview");Put("RouteSculptedCandyLand",world.transform);
  var roadRoot=Group("WalkableRidges_And_Detours",world.transform);var jumpRoot=Group("JumpPlatforms_22",world.transform);var bridgeRoot=Group("SuspensionBridges_4",world.transform);
  foreach(var sec in data.sections){
   if(sec.kind=="road")Put(sec.id,roadRoot);
   if(sec.kind=="bridge"){var b=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Connected+"/Prefabs/Suspension_"+sec.id+".prefab"),bridgeRoot);b.name="Suspension_"+sec.id;}
   if(sec.kind=="jump"){var g=Group(sec.id,jumpRoot);for(int i=0;i<sec.points.Length;i++){var p=Put(sec.pad,g);p.name=sec.id+"_"+(i+1).ToString("00");p.transform.position=sec.points[i];float size=sec.width/(sec.pad=="MacaronStep"?2.4f:2.6f);p.transform.localScale=new Vector3(size,1,size);}}
  }
  var stairs=Put("SugarStairs",roadRoot);stairs.transform.position=new Vector3(-70,240,195);
  var keep=UnityEngine.Object.Instantiate(castle,world.transform);keep.name="Castle_On_Connected_Summit";
  var goalPad=Put("CookieStep",world.transform);goalPad.name="CastleCourtyardGoal";goalPad.transform.position=new Vector3(data.goal.x,data.goal.y-.12f,data.goal.z);goalPad.transform.localScale=new Vector3(4/2.6f,1,4/2.6f);
  var spawn=Group("StartPoint",world.transform);spawn.position=data.start;
  var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/RouteTestPlayer.prefab"));player.name="model_chara";player.transform.position=data.start;player.transform.rotation=Quaternion.identity;
  var cameraGo=new GameObject("Main Camera");cameraGo.tag="MainCamera";var camera=cameraGo.AddComponent<Camera>();camera.nearClipPlane=.08f;camera.farClipPlane=data.cameraFarDistance;camera.fieldOfView=60;cameraGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();var orbit=cameraGo.AddComponent<ThirdPersonOrbitCamera>();Reference(orbit,"target",player.transform);Reference(player.GetComponent<PrototypePlayerMotor>(),"movementCamera",camera.transform);
  var respawn=player.GetComponent<StageRespawn>();Reference(respawn,"startPoint",spawn);Reference(respawn,"orbitCamera",orbit);
  var goalObj=Group("CastleGoal",world.transform);goalObj.position=data.goal;var goal=goalObj.gameObject.AddComponent<PrototypeGoal>();Reference(goal,"player",player.transform);var gs=new SerializedObject(goal);gs.FindProperty("halfExtents").vector3Value=new Vector3(1.5f,2,1.5f);gs.ApplyModifiedPropertiesWithoutUndo();
  var labels=Group("EditorOnlyLabels",world.transform);labels.gameObject.tag="EditorOnly";
  foreach(var sec in data.sections)if((sec.kind=="road"&&!sec.branch&&sec.id!="01_Start"&&sec.id!="06_RidgeTerrace"&&sec.id!="03_ToBridge"&&sec.id!="08_ToBridge"&&sec.id!="15_ToFinalBridge")||sec.kind=="bridge")Label(labels,sec.points[sec.points.Length/2]+Vector3.up*8,sec.id.Replace("_"," "));
  labels.gameObject.SetActive(data.showEditorLabels);
  var hud=world.AddComponent<DreamWorldRouteHUD>();Reference(hud,"player",player.GetComponent<PrototypePlayerMotor>());Reference(hud,"goal",goal);Reference(hud,"editorLabels",labels.gameObject);
  var lightGo=new GameObject("Directional Light");var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(35,145,0);light.color=new Color(1,.91f,.83f);light.intensity=1.35f;light.shadows=LightShadows.Soft;
  RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/Stages/CandyDreamWorld/Materials/BlockoutSky.mat");RenderSettings.sun=light;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.76f,.81f,.94f);RenderSettings.ambientEquatorColor=new Color(.7f,.58f,.64f);RenderSettings.ambientGroundColor=new Color(.45f,.34f,.38f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.00028f;RenderSettings.fogColor=new Color(.96f,.83f,.87f);
  camera.transform.position=data.start+new Vector3(0,1.5f,-3);camera.transform.LookAt(data.start+Vector3.up*1.2f);
  if(File.Exists(ScenePath)){Directory.CreateDirectory("Backups/DreamWorldRoutes");File.Copy(ScenePath,"Backups/DreamWorldRoutes/RoutePreview_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity");}
  for(int i=SceneManager.sceneCount-1;i>=0;i--){var s=SceneManager.GetSceneAt(i);if(s!=scene)EditorSceneManager.CloseScene(s,true);}
  if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Failed to save route preview.");Selection.activeObject=data;
 }
 public static void Capture(string name,Vector3 position,Vector3 target,bool top=false,bool labels=false){
  var scene=SceneManager.GetActiveScene();if(scene.path!=ScenePath)throw new Exception("Open route preview scene");var cam=Camera.main;
  var pos=cam.transform.position;var rot=cam.transform.rotation;float fov=cam.fieldOfView;bool ortho=cam.orthographic;float size=cam.orthographicSize;var texts=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TextMesh>(true)).ToArray();var rotations=texts.Select(t=>t.transform.rotation).ToArray();var enabled=texts.Select(t=>t.GetComponent<Renderer>().enabled).ToArray();var rt=new RenderTexture(1800,1200,24);var tex=new Texture2D(1800,1200,TextureFormat.RGB24,false);var old=cam.targetTexture;var active=RenderTexture.active;
  try{cam.transform.position=position;if(top)cam.transform.rotation=Quaternion.Euler(90,0,0);else cam.transform.LookAt(target);cam.fieldOfView=48;cam.orthographic=top;cam.orthographicSize=340;foreach(var t in texts){t.GetComponent<Renderer>().enabled=labels;t.transform.rotation=Quaternion.LookRotation(t.transform.position-cam.transform.position,cam.transform.up);}cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1800,1200),0,0);tex.Apply();Directory.CreateDirectory("Library/DreamWorldRoutes");File.WriteAllBytes("Library/DreamWorldRoutes/"+name+".png",tex.EncodeToPNG());}
  finally{for(int i=0;i<texts.Length;i++){texts[i].transform.rotation=rotations[i];texts[i].GetComponent<Renderer>().enabled=enabled[i];}cam.transform.position=pos;cam.transform.rotation=rot;cam.fieldOfView=fov;cam.orthographic=ortho;cam.orthographicSize=size;cam.targetTexture=old;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
 }
}
}
