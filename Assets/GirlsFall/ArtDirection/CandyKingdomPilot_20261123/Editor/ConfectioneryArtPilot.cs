using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace GirlsFall.ArtPilot.Editor {
[InitializeOnLoad] public static class ConfectioneryArtPilot {
 public const string Root="Assets/GirlsFall/ArtDirection/CandyKingdomPilot_20261123";
 public const string ScenePath=Root+"/Scenes/CandyKingdom_ArtPilot.unity";
 static Dictionary<string,Material> materials;static Dictionary<string,GameObject> prefabs;
 static Transform art;static Collider[] protectedColliders;static int placed,skipped;
 static readonly Dictionary<string,Color> palette=new Dictionary<string,Color>{
 {"Cream",new Color(1,.93f,.83f)},{"Pink",new Color(.98f,.69f,.79f)},{"Rose",new Color(.82f,.40f,.53f)},{"Mint",new Color(.63f,.88f,.79f)},{"Lavender",new Color(.78f,.68f,.88f)},{"Biscuit",new Color(.93f,.78f,.60f)},{"Chocolate",new Color(.36f,.17f,.13f)},{"Dark",new Color(.095f,.026f,.023f)},{"Gold",new Color(1f,.88f,.69f)},{"Glow",new Color(1,.65f,.22f)},{"Leaf",new Color(.24f,.54f,.32f)}};
 static ConfectioneryArtPilot(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool("ArtPilot.Launch",false)){var old=SessionState.GetString("ArtPilot.Previous","");EditorApplication.delayCall+=()=>EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(old)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(old);SessionState.SetBool("ArtPilot.Launch",false);}};}
 [MenuItem("Tools/Girls Fall/Confectionery Art Pilot/1 - Open Visual Test")]
 public static void Open(){if(EditorApplication.isPlaying)return;if(SceneManager.GetActiveScene().path!=ScenePath&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
 [MenuItem("Tools/Girls Fall/Confectionery Art Pilot/2 - Play Visual Test")]
 public static void Play(){Open();if(SceneManager.GetActiveScene().path!=ScenePath||EditorApplication.isPlaying)return;if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;SessionState.SetString("ArtPilot.Previous",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));SessionState.SetBool("ArtPilot.Launch",true);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);EditorApplication.isPlaying=true;}
 static Transform Group(string name){var go=new GameObject(name);go.transform.SetParent(art,false);return go.transform;}
 static void Prepare(){
  System.IO.Directory.CreateDirectory(Root+"/Prefabs");materials=new Dictionary<string,Material>();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Materials/ConfectionMicroSurface.png");
  foreach(var pair in palette){string path=Root+"/Materials/"+pair.Key+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}mat.color=pair.Value;mat.SetFloat("_Smoothness",pair.Key=="Chocolate"||pair.Key=="Pink"||pair.Key=="Mint"?.38f:.19f);mat.enableInstancing=true;if(texture){mat.SetTexture("_BaseMap",texture);mat.SetTextureScale("_BaseMap",new Vector2(2,2));}if(pair.Key=="Glow"){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new Color(1,.40f,.10f)*.6f);}EditorUtility.SetDirty(mat);materials[pair.Key]=mat;}
  prefabs=new Dictionary<string,GameObject>();
  foreach(var path in System.IO.Directory.GetFiles(Root+"/Models","*.fbx")){
   var source=AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/'));if(!source)continue;
   var imported=UnityEngine.Object.Instantiate(source);imported.transform.position=Vector3.zero;
   var instance=new GameObject(source.name);int meshIndex=0;
   foreach(var filter in imported.GetComponentsInChildren<MeshFilter>(true)){
    var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);mesh.name=source.name+"_UnityMeters";var matrix=filter.transform.localToWorldMatrix;mesh.vertices=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var normal=matrix.inverse.transpose;mesh.normals=mesh.normals.Select(n=>normal.MultiplyVector(n).normalized).ToArray();if(matrix.determinant<0)for(int sub=0;sub<mesh.subMeshCount;sub++){var triangles=mesh.GetTriangles(sub);for(int j=0;j<triangles.Length;j+=3){int index=triangles[j];triangles[j]=triangles[j+2];triangles[j+2]=index;}mesh.SetTriangles(triangles,sub);}mesh.RecalculateBounds();mesh.RecalculateTangents();
    string meshPath=Root+"/Models/UnityMeters_"+source.name+"_"+meshIndex+".asset";var stored=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);if(stored){EditorUtility.CopySerialized(mesh,stored);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(stored);}else{AssetDatabase.CreateAsset(mesh,meshPath);stored=mesh;}
    var child=new GameObject(source.name+"Mesh",typeof(MeshFilter),typeof(MeshRenderer));child.transform.SetParent(instance.transform,false);child.GetComponent<MeshFilter>().sharedMesh=stored;
    child.GetComponent<MeshRenderer>().sharedMaterials=filter.GetComponent<Renderer>().sharedMaterials.Select(m=>{string key=m?m.name.Replace("GF_",""):"Cream";Material mat;return materials.TryGetValue(key,out mat)?mat:materials["Cream"];}).ToArray();meshIndex++;
   }
   var prefab=PrefabUtility.SaveAsPrefabAsset(instance,Root+"/Prefabs/"+source.name+".prefab");prefabs[source.name]=prefab;UnityEngine.Object.DestroyImmediate(instance);UnityEngine.Object.DestroyImmediate(imported);
  }
 }
 static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static GameObject Put(string name,Vector3 position,float scale,float yaw,Transform parent,bool protect=true,bool shadow=true){
  GameObject prefab;if(!prefabs.TryGetValue(name,out prefab))throw new Exception("Missing model "+name);var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(parent,false);go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));go.transform.localScale=Vector3.one*scale;
  if(protect){var b=BoundsOf(go);b.Expand(.8f);if(protectedColliders.Any(c=>c&&c.gameObject.activeInHierarchy&&!c.isTrigger&&c.bounds.max.y>.4f&&c.bounds.Intersects(b))){skipped++;UnityEngine.Object.DestroyImmediate(go);return null;}}
  foreach(var r in go.GetComponentsInChildren<Renderer>()){r.shadowCastingMode=shadow?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.OccludeeStatic);}
  placed++;return go;
 }
 static void Existing(string name,Vector3 p,float scale,Transform parent,bool shadow=true){string path="Assets/GirlsFall/Areas/CandyKingdom/VisualPilot/Prefabs/"+name+".prefab";var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)return;var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(parent,false);go.transform.position=p;go.transform.localScale=Vector3.one*scale;foreach(var c in go.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);foreach(var r in go.GetComponentsInChildren<Renderer>())r.shadowCastingMode=shadow?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;placed++;}
 public static string Build(){
  if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Open art pilot in Edit Mode.");
  if(GameObject.Find("ART_PILOT_ConfectioneryQuarter"))throw new Exception("Pilot already built; restore the dedicated BeforeArtPilot scene to rebuild.");
  Prepare();protectedColliders=UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c=>c.gameObject.activeInHierarchy&&!c.isTrigger).ToArray();art=new GameObject("ART_PILOT_ConfectioneryQuarter").transform;placed=skipped=0;
  var ground=Group("01_Biscuit_and_icing_plaza");var village=Group("02_Chocolate_patisserie_landmarks");var gardens=Group("03_Curated_candy_gardens");var facade=Group("04_Factory_icing_accents");var distance=Group("05_Silhouette_and_rose_clouds");
  // The representative footprint is limited to the A approach and the factory's southern frontage.
  for(int x=-352;x<=-256;x+=8)for(int z=-368;z<=-280;z+=8){float dx=(x+305)/58f,dz=(z+325)/51f;if(dx*dx+dz*dz>1)continue;var paving=Put("PastelBiscuitPaving8m",new Vector3(x,.014f,z),1,0,ground,false,false);
   var render=paving.GetComponentInChildren<Renderer>();render.sharedMaterials=render.sharedMaterials.Select(m=>{if(x>=-322&&x<=-294)return m.name=="Biscuit"?materials["Cream"]:m.name=="Gold"?materials["Pink"]:m;return m.name=="Lavender"?materials["Cream"]:m;}).ToArray();
   var under=Put("CreamGroutApron8m",new Vector3(x,.002f,z),1,0,ground,false,false);var low=protectedColliders.Where(c=>c.name.StartsWith("SAFE_")&&c.bounds.max.y<.5f&&c.bounds.min.x<x+5&&c.bounds.max.x>x-5&&c.bounds.min.z<z+5&&c.bounds.max.z>z-5).ToArray();foreach(var piece in new[]{paving,under}){var mf=piece.GetComponentInChildren<MeshFilter>();var original=mf.sharedMesh;if(low.Length>0){var clipped=UnityEngine.Object.Instantiate(original);var verts=clipped.vertices;for(int sub=0;sub<clipped.subMeshCount;sub++){var tris=clipped.GetTriangles(sub);var keep=new List<int>();for(int t=0;t<tris.Length;t+=3){var center=(verts[tris[t]]+verts[tris[t+1]]+verts[tris[t+2]])/3;float tx=x+Mathf.Floor(center.x+4)-3.5f,tz=z+Mathf.Floor(center.z+4)-3.5f;bool hole=low.Any(c=>tx+.53f>c.bounds.min.x&&tx-.53f<c.bounds.max.x&&tz+.53f>c.bounds.min.z&&tz-.53f<c.bounds.max.z);if(!hole){keep.Add(tris[t]);keep.Add(tris[t+1]);keep.Add(tris[t+2]);}}clipped.SetTriangles(keep,sub);}var mp=Root+"/Models/"+piece.name+"_Clearance_"+x+"_"+z+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(mp);if(saved){EditorUtility.CopySerialized(clipped,saved);UnityEngine.Object.DestroyImmediate(clipped);EditorUtility.SetDirty(saved);}else{AssetDatabase.CreateAsset(clipped,mp);saved=clipped;}mf.sharedMesh=saved;}}
}
  // Authored sites; large buildings sit outside the actual jump route envelope.
  var sites=new[]{new Vector3(-348,0,-338),new Vector3(-294,0,-327),new Vector3(-299,0,-342),new Vector3(-281,0,-298),new Vector3(-339,0,-356)};
  for(int i=0;i<sites.Length;i++)Put(i%2==0?"IcedGingerbreadBakery":"ChocolateTownhouse",sites[i],i==3?1.45f:1.25f,i%2==0?-15:5,village);
  Put("ChocolateWelcomeArch",new Vector3(-319,0,-287),1.15f,0,village);
  Put("StrawberryHeartFountain",new Vector3(-305,0,-303),1.4f,0,village);
  Put("PatisserieMarketStall",new Vector3(-331,0,-306),1.15f,-20,village);
  Put("PatisserieMarketStall",new Vector3(-294,0,-312),1,25,village);
  Put("PatisserieMarketStall",new Vector3(-305,0,-339),1,-30,village);
  // Each garden is a composition: cream, a recognizable candy tree, pastry accent, sign and fence.
  var centers=new[]{new Vector3(-331,0,-315),new Vector3(-310,0,-309),new Vector3(-336,0,-337),new Vector3(-301,0,-356),new Vector3(-281,0,-342),new Vector3(-283,0,-321),new Vector3(-324,0,-278),new Vector3(-269,0,-300),new Vector3(-352,0,-313),new Vector3(-309,0,-285)};
  for(int i=0;i<centers.Length;i++){
   var p=centers[i];float size=1.05f+(i%3)*.18f;Put(i%3==0?"CottonCandyTree":"SpiralLollipopTree",p,size,-25+i*7,gardens);
   Put("WhippedCreamShrub",p+new Vector3(1.6f,0,-.7f),.75f,0,gardens);Put("PastelGummyRocks",p+new Vector3(-1.4f,0,1),.85f,i*33,gardens);
   Put("StripedCandyCane",p+new Vector3(.6f,0,1.6f),.8f,i*27,gardens);Put("CookieHeartSign",p+new Vector3(-2.1f,0,-1.1f),.8f,180,gardens);
   Put("CandyGardenFence",p+new Vector3(.3f,0,2.3f),1,i%2==0?0:25,gardens);
   Existing("Macaron",p+new Vector3(1.4f,.35f,1.2f),.65f,gardens);Existing("Strawberry",p+new Vector3(-.5f,.03f,1.0f),.7f,gardens);if(i%3==0)Existing("IcedDonut",p+new Vector3(-1.4f,.38f,-.7f),.65f,gardens);
  }
  foreach(var p in new[]{new Vector3(-326,0,-302),new Vector3(-313,0,-302),new Vector3(-329,0,-328),new Vector3(-308,0,-327),new Vector3(-290,0,-308),new Vector3(-278,0,-310),new Vector3(-295,0,-339)})Put("WarmChocolateStreetLamp",p,1,0,gardens);
  foreach(var p in new[]{new Vector3(-332,.04f,-301),new Vector3(-309,.04f,-316),new Vector3(-303,.04f,-344),new Vector3(-280,.04f,-305)})Put("GoldenWafflePlaque",p,1.15f,25,ground,false,false);
  // Existing cake silhouettes stay as shared prefabs, with coarse scenery only in the far background.
  var hills=new[]{new Vector3(-392,-4,-378),new Vector3(-365,-2,-414),new Vector3(-307,-4,-412),new Vector3(-243,-5,-390),new Vector3(-208,-6,-343)};
  for(int i=0;i<hills.Length;i++){float cakeHeight=18+(i%3)*6;var basePosition=new Vector3(hills[i].x,0,hills[i].z);Existing("RoundLayerCake",basePosition+Vector3.up*cakeHeight*.5f,cakeHeight,distance,false);Existing("WhippedCream",basePosition+Vector3.up*cakeHeight,9,distance,false);Existing("Strawberry",basePosition+Vector3.up*(cakeHeight+8),7,distance,false);Put("RoseCloudBank",basePosition+new Vector3(12,9,-18),4+i*.4f,0,distance,false,false);}
  for(int i=0;i<9;i++){float a=i*38*Mathf.Deg2Rad;Put("RoseCloudBank",new Vector3(-302+120*Mathf.Cos(a),70+(i%3)*12,-326+110*Mathf.Sin(a)),6+(i%3)*2,i*29,distance,false,false);}
  for(int i=0;i<4;i++){Put("RoseCloudBank",new Vector3(-425+i*60,13,-480),14,0,distance,false,false);Put("RoseCloudBank",new Vector3(-480,13,-425+i*60),14,0,distance,false,false);}
  // Thin icing skins only copy the already-existing roof top faces, preserving every opening.
  var roofRenderers=UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f&&f.sharedMesh&&f.transform.root!=art&&f.name.ToLower().Contains("roof")&&f.GetComponent<Renderer>()&&f.gameObject.activeInHierarchy&&f.transform.position.x>-280&&f.transform.position.x<-180&&f.transform.position.z>-330&&f.transform.position.z<-175).ToArray();
  int roofCount=0;foreach(var source in roofRenderers){var mesh=source.sharedMesh;var vertices=mesh.vertices;var tris=mesh.triangles;var vs=new List<Vector3>();var ts=new List<int>();for(int i=0;i<tris.Length;i+=3){var a=source.transform.TransformPoint(vertices[tris[i]]);var b=source.transform.TransformPoint(vertices[tris[i+1]]);var c=source.transform.TransformPoint(vertices[tris[i+2]]);if(Vector3.Cross(b-a,c-a).normalized.y<.5f)continue;int start=vs.Count;vs.Add(a+Vector3.up*.012f);vs.Add(b+Vector3.up*.012f);vs.Add(c+Vector3.up*.012f);ts.Add(start);ts.Add(start+1);ts.Add(start+2);}if(ts.Count==0)continue;var skin=new Mesh();skin.name="Icing skin "+roofCount;skin.SetVertices(vs);skin.SetTriangles(ts,0);skin.RecalculateNormals();skin.RecalculateBounds();string meshPath=Root+"/Models/FactoryIcing_"+roofCount+".asset";var oldSkin=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);if(oldSkin){EditorUtility.CopySerialized(skin,oldSkin);UnityEngine.Object.DestroyImmediate(skin);skin=oldSkin;EditorUtility.SetDirty(oldSkin);}else AssetDatabase.CreateAsset(skin,meshPath);var go=new GameObject("ExistingRoof_IcingTop_"+roofCount,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(facade,false);go.GetComponent<MeshFilter>().sharedMesh=skin;go.GetComponent<MeshRenderer>().sharedMaterial=materials["Cream"];roofCount++;}
  int panelCount=0;foreach(var collider in protectedColliders){var b=collider.bounds;if(!(collider is BoxCollider)||b.center.x<-276||b.center.x>-225||b.center.z<-328||b.center.z>-276||b.size.y<6)continue;bool alongX=b.size.x>4&&b.size.z<.9f;bool alongZ=b.size.z>4&&b.size.x<.9f;if(!alongX&&!alongZ)continue;float low=alongX?b.min.x:b.min.z;float high=alongX?b.max.x:b.max.z;for(float y=b.min.y+1.55f;y<b.max.y-1.45f;y+=3)for(float u=low+1.55f;u<high-1.45f;u+=3){if(panelCount>=180)break;var p=alongX?new Vector3(u,y,b.min.z-.065f):new Vector3(b.min.x-.065f,y,u);Put("MouldedChocolateFacade",p,1,alongX?180:270,facade,false);panelCount++;}}
  var skyShader=Shader.Find("GirlsFall/ConfectioneryEveningSky");if(!skyShader)throw new Exception("Sky shader did not compile");var sky=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/EveningSky.mat");if(!sky){sky=new Material(skyShader);AssetDatabase.CreateAsset(sky,Root+"/Materials/EveningSky.mat");}sky.SetColor("_Zenith",new Color(.56f,.58f,.89f));sky.SetColor("_Horizon",new Color(1,.75f,.83f));sky.SetColor("_Cloud",new Color(1,.94f,.88f));EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.65f,.57f,.76f);RenderSettings.ambientEquatorColor=new Color(.74f,.60f,.65f);RenderSettings.ambientGroundColor=new Color(.35f,.24f,.24f);RenderSettings.ambientIntensity=1;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.85f,.65f,.77f);RenderSettings.fogDensity=.0015f;
  var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);if(sun){sun.color=new Color(1,.84f,.70f);sun.intensity=1.25f;sun.transform.rotation=Quaternion.Euler(38,-38,0);sun.shadows=LightShadows.Soft;}var camera=Camera.main;if(camera)camera.farClipPlane=Mathf.Max(camera.farClipPlane,900);
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());return "placed="+placed+" safelySkipped="+skipped+" icingRoofs="+roofCount+" sharedMaterials="+materials.Count;
 }
}
}
