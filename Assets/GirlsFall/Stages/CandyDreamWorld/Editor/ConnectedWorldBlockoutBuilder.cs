
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;
namespace GirlsFall.DreamWorld.Editor {
public static class ConnectedWorldBlockoutBuilder{
public const string Root="Assets/GirlsFall/Stages/CandyDreamWorld/Connected";
public const string ScenePath=Root+"/Scenes/CandyDreamWorld_Connected_Blockout.unity";
const string SourceScene="Assets/GirlsFall/Stages/CandyDreamWorld/Scenes/CandyDreamWorld_Blockout.unity";
[Serializable] public class Metadata{public Bridge[] bridges;public float[] start;public float[] castle;}
[Serializable] public class Bridge{public string id;public float[] center;public float[] direction;public float length;public float depth;public float width;public float center_height;public float[][] endpoints;}
static Material Mat(string key){
 string path=Root+"/Materials/"+key+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
 var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/Stages/CandyDreamWorld/Materials/"+key+".mat");
 m=new Material(source);m.name="Connected_"+key;AssetDatabase.CreateAsset(m,path);return m;
}
static void SaveMesh(Mesh mesh,string path){var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){old.Clear();old.indexFormat=mesh.indexFormat;old.vertices=mesh.vertices;old.normals=mesh.normals;old.uv=mesh.uv;old.subMeshCount=mesh.subMeshCount;for(int i=0;i<mesh.subMeshCount;i++)old.SetTriangles(mesh.GetTriangles(i),i);old.RecalculateBounds();old.RecalculateTangents();UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);AssetDatabase.SaveAssetIfDirty(old);}else AssetDatabase.CreateAsset(mesh,path);}
static void Import(){
 string path=Root+"/Models/ConnectedCandyLand_LandRevision.fbx";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);var imp=(ModelImporter)AssetImporter.GetAtPath(path);imp.importAnimation=false;imp.isReadable=true;imp.SaveAndReimport();
 var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);var kit=(GameObject)PrefabUtility.InstantiatePrefab(source);
 try{foreach(var mf in kit.GetComponentsInChildren<MeshFilter>()){
 var mesh=UnityEngine.Object.Instantiate(mf.sharedMesh);mesh.name=mf.name;var matrix=Matrix4x4.Scale(new Vector3(-1,1,-1))*mf.transform.localToWorldMatrix;mesh.vertices=mesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();mesh.normals=mesh.normals.Select(n=>matrix.inverse.transpose.MultiplyVector(n).normalized).ToArray();
 for(int i=0;i<mesh.subMeshCount;i++)mesh.SetTriangles(mesh.GetTriangles(i),i);mesh.RecalculateBounds();mesh.RecalculateTangents();
 string target=Root+"/Meshes/"+mf.name+".asset";SaveMesh(mesh,target);mesh=AssetDatabase.LoadAssetAtPath<Mesh>(target);
 var go=new GameObject(mf.name);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=mf.GetComponent<Renderer>().sharedMaterials.Select(m=>Mat(m.name.Replace("CL_","").Split('.')[0])).ToArray();go.AddComponent<MeshCollider>().sharedMesh=mesh;
 PrefabUtility.SaveAsPrefabAsset(go,Root+"/Prefabs/"+go.name+".prefab");UnityEngine.Object.DestroyImmediate(go);
 }}finally{UnityEngine.Object.DestroyImmediate(kit);}
}
static GameObject Put(string name,Transform p){var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+name+".prefab"),p);return go;}
static Transform Group(string name,Transform p){var go=new GameObject(name);go.transform.SetParent(p,false);return go.transform;}
static void Label(Transform parent,Vector3 pos,string text){var t=Group("LayoutLabel",parent);t.position=pos;var tm=t.gameObject.AddComponent<TextMesh>();tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tm.fontSize=64;tm.characterSize=2.2f;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=new Color(.28f,.07f,.13f);tm.text=text;t.GetComponent<Renderer>().sharedMaterial=tm.font.material;}
static float Height(MeshCollider land,float x,float z){RaycastHit hit;if(land.Raycast(new Ray(new Vector3(x,600,z),Vector3.down),out hit,1000))return hit.point.y;throw new Exception("Missing continuous terrain at "+x+","+z);}
static void Line(Transform p,string name,List<Vector3> pts,Color color,float width){
 var t=Group(name,p);var l=t.gameObject.AddComponent<LineRenderer>();l.positionCount=pts.Count;l.SetPositions(pts.ToArray());l.widthMultiplier=width;l.numCornerVertices=3;l.numCapVertices=3;
 var path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.color=color;AssetDatabase.CreateAsset(mat,path);}l.sharedMaterial=mat;
}
[MenuItem("Tools/Girls Fall/Dream World Blockout/3 - Build Connected Land Revision")]
public static void Build(){
 foreach(var f in new[]{"Scenes","Meshes","Materials","Prefabs"})Directory.CreateDirectory(Root+"/"+f);
 Import();

 var current=SceneManager.GetActiveScene();if(current.isDirty)throw new Exception("Save the open scene before regeneration.");
 var roots=Enumerable.Range(0,SceneManager.sceneCount).SelectMany(i=>SceneManager.GetSceneAt(i).GetRootGameObjects()).ToArray();
 var figure=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.name=="ScaleReference_model_chara_NoGameplay");
 if(!figure)throw new Exception("Open a blockout scene containing the static scale reference first.");
 if(File.Exists(ScenePath)){Directory.CreateDirectory("Backups/DreamWorldConnected");File.Copy(ScenePath,"Backups/DreamWorldConnected/Connected_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity");}
 var metadata=JsonUtility.FromJson<Metadata>(File.ReadAllText("ArtSource/Blender/CandyDreamWorld_Connected/LayoutMetadata.json"));
 var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
 var world=new GameObject("CandyDreamWorld_Connected_Blockout");var land=Put("ConnectedCandyLand",world.transform).GetComponent<MeshCollider>();var bridgeRoot=Group("SuspensionBridges_4_Blockout",world.transform);
 foreach(var bridge in metadata.bridges)Put("Suspension_"+bridge.id,bridgeRoot);
 var scale=UnityEngine.Object.Instantiate(figure.gameObject,world.transform);scale.name="ScaleReference_model_chara_NoGameplay";scale.transform.position=new Vector3(-240,Height(land,-240,-240)+.1f,-240);
 var castleRoot=Group("Castle_On_Connected_Summit",world.transform);var castle=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/Stages/CandyCliff/Prefabs/SugarCastle.prefab");
 for(int i=-1;i<=1;i++){var go=(GameObject)PrefabUtility.InstantiatePrefab(castle,castleRoot);float x=-70+i*29;float z=225+(i==0?0:10);go.transform.position=new Vector3(x,Height(land,x,z),z);go.transform.localScale=Vector3.one*(i==0?4.5f:2.8f);}
 var labels=Group("EditorLayoutLabels",world.transform);
 var places=new[]{new Vector3(-230,20,-230),new Vector3(-185,80,-50),new Vector3(-80,115,135),new Vector3(95,140,95),new Vector3(155,160,-75),new Vector3(245,185,-15),new Vector3(230,215,125),new Vector3(100,240,225),new Vector3(-70,300,225)};
 var names=new[]{"START","COOKIE CLIFF","CAKE RIDGE A","CAKE RIDGE B","CREAM RIDGE","EAST RIDGE","HIGH PASS","SUMMIT RIDGE","CASTLE / GOAL"};
 for(int i=0;i<places.Length;i++)Label(labels,places[i]+Vector3.up*12,names[i]);
 foreach(var b in metadata.bridges)Label(labels,new Vector3(b.center[0],b.center_height+10,b.center[1]),b.id+" SUSPENSION");
 var routeRoot=Group("RouteConcept_NotFinalWalkability",world.transform);
 var route=new[]{new Vector2(-240,-240),new Vector2(-250,-185),new Vector2(-228,-137),new Vector2(-182,-133),new Vector2(-185,-50),new Vector2(-145,30),new Vector2(-80,135),new Vector2(-20,121),new Vector2(30,109),new Vector2(95,95),new Vector2(122,38),new Vector2(138,-8),new Vector2(155,-75),new Vector2(245,-15),new Vector2(230,125),new Vector2(100,225),new Vector2(45,225),new Vector2(-5,225),new Vector2(-70,225)};
 var pts=new List<Vector3>();
 for(int k=0;k<route.Length-1;k++){var a=route[k];var b=route[k+1];int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/3);for(int j=0;j<steps;j++){var p=Vector2.Lerp(a,b,j/(float)steps);float y=Height(land,p.x,p.y);foreach(var br in metadata.bridges){var d=new Vector2(br.direction[0],br.direction[1]);var rel=p-new Vector2(br.center[0],br.center[1]);float u=Vector2.Dot(rel,d);float side=Mathf.Abs(rel.x*d.y-rel.y*d.x);if(Mathf.Abs(u)<=br.length/2&&side<3){float t=(u+br.length/2)/br.length;var c=new Vector2(br.center[0],br.center[1]);var aa=c-d*br.length/2;var bb=c+d*br.length/2;y=Mathf.Lerp(Height(land,aa.x,aa.y),Height(land,bb.x,bb.y),t)+.65f-12*t*(1-t);}}pts.Add(new Vector3(p.x,y+1.1f,p.y));}}
 Line(routeRoot,"MainRoute",pts,new Color(1,.23f,.5f),1.1f);
 var camGo=new GameObject("Main Camera");camGo.tag="MainCamera";var cam=camGo.AddComponent<Camera>();cam.nearClipPlane=.08f;cam.farClipPlane=1500;cam.fieldOfView=65;camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();cam.transform.position=new Vector3(-246,24,-249);cam.transform.LookAt(new Vector3(-120,95,80));
 var lightGo=new GameObject("Directional Light");var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(35,145,0);light.color=new Color(1,.91f,.83f);light.intensity=1.35f;light.shadows=LightShadows.Soft;
 RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/Stages/CandyDreamWorld/Materials/BlockoutSky.mat");RenderSettings.sun=light;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.76f,.81f,.94f);RenderSettings.ambientEquatorColor=new Color(.7f,.58f,.64f);RenderSettings.ambientGroundColor=new Color(.45f,.34f,.38f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.00028f;RenderSettings.fogColor=new Color(.96f,.83f,.87f);
 for(int i=SceneManager.sceneCount-1;i>=0;i--){var other=SceneManager.GetSceneAt(i);if(other!=scene)EditorSceneManager.CloseScene(other,true);}
 if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Save failed");Selection.activeGameObject=world;
}
public static void Capture(string name,Vector3 position,Vector3 target,bool top=false,bool labels=true){
 var scene=SceneManager.GetActiveScene();if(scene.path!=ScenePath)throw new Exception("Open connected scene");
 var cam=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>()).Single();var pos=cam.transform.position;var rot=cam.transform.rotation;var fov=cam.fieldOfView;var orth=cam.orthographic;var size=cam.orthographicSize;
 var renderers=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>()).Where(r=>r.GetComponent<TextMesh>()||r.GetComponent<LineRenderer>()).ToArray();var enabled=renderers.Select(r=>r.enabled).ToArray();var rotations=renderers.Select(r=>r.transform.rotation).ToArray();
 var rt=new RenderTexture(1800,1200,24);var tex=new Texture2D(1800,1200,TextureFormat.RGB24,false);var old=cam.targetTexture;var active=RenderTexture.active;
 try{cam.transform.position=position;if(top)cam.transform.rotation=Quaternion.Euler(90,0,0);else cam.transform.LookAt(target);cam.fieldOfView=48;cam.orthographic=top;cam.orthographicSize=350;foreach(var r in renderers){r.enabled=labels;if(r.GetComponent<TextMesh>())r.transform.rotation=Quaternion.LookRotation(r.transform.position-cam.transform.position,cam.transform.up);}cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1800,1200),0,0);tex.Apply();Directory.CreateDirectory("Library/DreamWorldConnected");File.WriteAllBytes("Library/DreamWorldConnected/"+name+".png",tex.EncodeToPNG());}
 finally{for(int i=0;i<renderers.Length;i++){renderers[i].enabled=enabled[i];renderers[i].transform.rotation=rotations[i];}cam.transform.position=pos;cam.transform.rotation=rot;cam.fieldOfView=fov;cam.orthographic=orth;cam.orthographicSize=size;cam.targetTexture=old;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
}
}
}
