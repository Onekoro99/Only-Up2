using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using GirlsFall.CandyAreaGraybox;
namespace GirlsFall.ArtExpansion.Editor {
[InitializeOnLoad] public static class CandyKingdomArtExpansion {
 public const string Root="Assets/GirlsFall/ArtDirection/CandyKingdomExpansion_20261123";
 public const string Kit="Assets/GirlsFall/ArtDirection/CandyKingdomPilot_20261123";
 public const string ScenePath=Root+"/Scenes/CandyKingdom_ArtExpansion.unity";
 static Collider[] protectedColliders;static readonly Dictionary<string,GameObject> assets=new Dictionary<string,GameObject>();static Material cream,pink,mint,lavender,chocolate;static int count,rejected;
 static CandyKingdomArtExpansion(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool("ArtExpansion.Pending",false)){var old=SessionState.GetString("ArtExpansion.Previous","");EditorApplication.delayCall+=()=>EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(old)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(old);SessionState.SetBool("ArtExpansion.Pending",false);}};}
 [MenuItem("Tools/Girls Fall/Confectionery Full Area/1 - Open Expanded Scene")]
 public static void Open(){if(EditorApplication.isPlaying)return;if(SceneManager.GetActiveScene().path!=ScenePath&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);}
 [MenuItem("Tools/Girls Fall/Confectionery Full Area/2 - Play Expanded Scene")]
 public static void Play(){Open();if(SceneManager.GetActiveScene().path!=ScenePath||EditorApplication.isPlaying)return;if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;SessionState.SetString("ArtExpansion.Previous",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));SessionState.SetBool("ArtExpansion.Pending",true);EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);EditorApplication.isPlaying=true;}
 static GameObject Asset(string name){GameObject asset;if(assets.TryGetValue(name,out asset))return asset;asset=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+"/Prefabs/"+name+".prefab");if(!asset)asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/Areas/CandyKingdom/VisualPilot/Prefabs/"+name+".prefab");if(!asset&&name=="SugarCastle")asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/Stages/CandyCliff/Prefabs/SugarCastle.prefab");if(!asset&&name=="FondantMeadowPatch")asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/"+name+".prefab");if(!asset)throw new Exception("Missing art asset "+name);assets[name]=asset;return asset;}
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static GameObject Put(string name,Vector3 position,Vector3 scale,float yaw,Transform parent,bool protect=true,bool shadow=false,Material tint=null){
  var go=(GameObject)PrefabUtility.InstantiatePrefab(Asset(name));go.transform.SetParent(parent,false);go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));go.transform.localScale=scale;
  foreach(var collider in go.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(collider);
  foreach(var behaviour in go.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(behaviour);
  var bounds=BoundsOf(go);if(protect){bounds.Expand(2.0f);if(protectedColliders.Any(c=>c&&c.enabled&&c.gameObject.activeInHierarchy&&!c.isTrigger&&c.bounds.max.y>.25f&&bounds.Intersects(c.bounds))){rejected++;UnityEngine.Object.DestroyImmediate(go);return null;}}
  foreach(var r in go.GetComponentsInChildren<Renderer>()){r.shadowCastingMode=shadow?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;if(tint)r.sharedMaterials=r.sharedMaterials.Select(m=>m&&m.name=="Pink"?tint:m).ToArray();GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.OccludeeStatic);}
  if(!go.GetComponent<LODGroup>()&&name!="PastelBiscuitPaving8m"&&name!="CreamGroutApron8m"&&name!="FondantMeadowPatch"){var lod=go.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.012f,go.GetComponentsInChildren<Renderer>())});lod.RecalculateBounds();}
  count++;return go;
 }
 static GameObject Put(string name,Vector3 position,float scale,float yaw,Transform parent,bool protect=true,bool shadow=false,Material tint=null){return Put(name,position,Vector3.one*scale,yaw,parent,protect,shadow,tint);}
 static Transform Group(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
 static void ImportPatch(){
  var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/FondantMeadowPatch.fbx");var imported=UnityEngine.Object.Instantiate(source);imported.transform.position=Vector3.zero;var filter=imported.GetComponentInChildren<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);var matrix=filter.transform.localToWorldMatrix;mesh.vertices=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();mesh.normals=mesh.normals.Select(n=>matrix.inverse.transpose.MultiplyVector(n).normalized).ToArray();mesh.RecalculateBounds();string path=Root+"/Models/FondantMeadow_UnityMeters.asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(old);}else AssetDatabase.CreateAsset(mesh,path);var g=new GameObject("FondantMeadowPatch",typeof(MeshFilter),typeof(MeshRenderer));g.GetComponent<MeshFilter>().sharedMesh=mesh;g.GetComponent<MeshRenderer>().sharedMaterial=cream;PrefabUtility.SaveAsPrefabAsset(g,Root+"/Prefabs/FondantMeadowPatch.prefab");UnityEngine.Object.DestroyImmediate(g);UnityEngine.Object.DestroyImmediate(imported);
 }
 static int ApplySurfaces(){
  var shader=Shader.Find("Universal Render Pipeline/Lit");int changed=0;
  for(int stage=2;stage<=6;stage++){
   var body=new Material(shader);body.name="Stage"+stage+"_ConfectionBody";body.color=Color.white;body.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Materials/Stage"+stage+"_Albedo.png"));body.SetTextureScale("_BaseMap",new Vector2(3,3));body.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Materials/Stage"+stage+"_Normal.png"));body.EnableKeyword("_NORMALMAP");body.SetFloat("_BumpScale",.5f);body.SetFloat("_Smoothness",stage>=4?.4f:.20f);body.enableInstancing=true;
   string bp=Root+"/Materials/Stage"+stage+"_Body.mat";var saved=AssetDatabase.LoadAssetAtPath<Material>(bp);if(saved){EditorUtility.CopySerialized(body,saved);UnityEngine.Object.DestroyImmediate(body);body=saved;EditorUtility.SetDirty(body);}else AssetDatabase.CreateAsset(body,bp);
   var ribbon=new Material(shader);ribbon.name="Stage"+stage+"_CandyRibbon";ribbon.color=Color.white;ribbon.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Materials/CandyStripe.png"));ribbon.SetTextureScale("_BaseMap",new Vector2(2,1));ribbon.SetFloat("_Smoothness",.36f);ribbon.enableInstancing=true;string rp=Root+"/Materials/Stage"+stage+"_Ribbon.mat";saved=AssetDatabase.LoadAssetAtPath<Material>(rp);if(saved){EditorUtility.CopySerialized(ribbon,saved);UnityEngine.Object.DestroyImmediate(ribbon);ribbon=saved;EditorUtility.SetDirty(ribbon);}else AssetDatabase.CreateAsset(ribbon,rp);
   var stageRoot=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t=>t.name.StartsWith("Stage_"+stage+"_"));if(!stageRoot)continue;
   foreach(var renderer in stageRoot.GetComponentsInChildren<Renderer>()){
    var prior=renderer.sharedMaterials;bool any=false;for(int j=0;j<prior.Length;j++){if(prior[j]&&(prior[j].name=="Stage"+stage||prior[j].name=="Stage"+stage+"_ConfectionBody")){prior[j]=body;any=true;}else if(renderer.name=="Continuous_Roof_Ledge_Bridge"&&prior[j]&&(prior[j].name=="BakedWafer"||prior[j].name=="Stage"+stage+"_CandyRibbon")){prior[j]=ribbon;any=true;}}
    if(any){renderer.sharedMaterials=prior;EditorUtility.SetDirty(renderer);PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);changed++;}
   }
  }
  return changed;
 }
 public static string Build(){
  if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Open full-area visual test in Edit mode");if(GameObject.Find("ART_EXPANSION_AllSixStages"))throw new Exception("Expansion already exists; use the backup scene for rebuilding");
  cream=AssetDatabase.LoadAssetAtPath<Material>(Kit+"/Materials/Cream.mat");pink=AssetDatabase.LoadAssetAtPath<Material>(Kit+"/Materials/Pink.mat");mint=AssetDatabase.LoadAssetAtPath<Material>(Kit+"/Materials/Mint.mat");lavender=AssetDatabase.LoadAssetAtPath<Material>(Kit+"/Materials/Lavender.mat");chocolate=AssetDatabase.LoadAssetAtPath<Material>(Kit+"/Materials/Chocolate.mat");ImportPatch();
  protectedColliders=UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(c=>c.gameObject.scene==SceneManager.GetActiveScene()).ToArray();var preview=UnityEngine.Object.FindFirstObjectByType<CandyAreaPreview>();var layout=preview.layout;var root=Group("ART_EXPANSION_AllSixStages",null);count=rejected=0;
  string[] names={"S2_BiscuitRavine","S3_CocoaHighlands","S4_MacaronGardens","S5_WhippedCakePeaks","S6_RoyalConfectionery"};
  var summary=new List<string>();
  for(int stage=2;stage<=6;stage++){
   int before=count;var zone=Group(names[stage-2],root);var ground=Group("GroundDistrict_BelowRoute",zone);var airborne=Group("Scenery_OutsidePlayableRoute",zone);Vector3 entry=layout.stageEntries[stage-1];var center=new Vector3(entry.x,0,entry.z);var tint=stage==4?mint:stage==5?cream:stage==6?lavender:pink;
   var meadow=Put("FondantMeadowPatch",center+Vector3.up*.001f,new Vector3(120,1,100),stage*17,ground,false);meadow.GetComponent<Renderer>().sharedMaterial=stage==3?cream:stage==4?mint:stage==6?lavender:cream;
   for(int ix=-1;ix<=1;ix++)for(int iz=-1;iz<=1;iz++){
    var position=center+new Vector3(ix*24,.004f,iz*24);Put("CreamGroutApron8m",position,3,0,ground,false);var paving=Put("PastelBiscuitPaving8m",position+Vector3.up*.008f,new Vector3(3,.25f,3),0,ground,false);foreach(var r in paving.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>m.name=="Lavender"||m.name=="Pink"?tint:m).ToArray();
   }
   var places=new[]{new Vector3(-23,0,19),new Vector3(22,0,-24),new Vector3(26,0,18)};
   for(int i=0;i<places.Length;i++)Put(i==1?"ChocolateTownhouse":"IcedGingerbreadBakery",center+places[i],i==1?1.4f:1.15f,i==1?165:-10,ground,true,true,tint);
   Put("StrawberryHeartFountain",center+new Vector3(10,0,7),1.45f,0,ground,true,true,tint);Put("PatisserieMarketStall",center+new Vector3(-10,0,-20),1.3f,15,ground,true,true,tint);Put("PatisserieMarketStall",center+new Vector3(12,0,24),1.1f,165,ground,true,true,tint);
   var gardens=new[]{new Vector3(-30,0,-10),new Vector3(30,0,-2),new Vector3(-12,0,30),new Vector3(4,0,-31)};
   for(int i=0;i<gardens.Length;i++){var p=center+gardens[i];Put(i%2==0?"CottonCandyTree":"SpiralLollipopTree",p,1.5f,-20+i*14,ground,true,false,tint);Put("WhippedCreamShrub",p+new Vector3(2,0,1),1.1f,0,ground,true,false);Put("PastelGummyRocks",p+new Vector3(-2,0,1),1.2f,i*27,ground);Put("CandyGardenFence",p+new Vector3(.5f,0,3),1.2f,0,ground);Put("WarmChocolateStreetLamp",p+new Vector3(3,0,-2),1.15f,0,ground,true,false);}
   // Large lowland compositions are offset from entry and landing corridors, not arranged as a road.
   for(int h=0;h<2;h++){var hill=center+new Vector3(h==0?-68:69,0,h==0?-40:38);var baseCake=Put("RoundLayerCake",hill+Vector3.up*7,new Vector3(29,14,27),h*25,ground,true,false);if(baseCake){Put("WhippedCream",hill+Vector3.up*14,9,0,ground);Put("Strawberry",hill+Vector3.up*22,5,0,ground);}Put(stage==3?"ChocolateTownhouse":"CottonCandyTree",hill+new Vector3(15,0,-13),stage==3?2.4f:3.1f,h*35,ground,true,false,tint);}
   // Four authored types along each stage; offsets keep scenery outside the measured route envelope.
   var points=layout.paths.Where(p=>p.stage==stage&&!p.hard&&!p.recovery).SelectMany(p=>(p.walk??Array.Empty<Vector3>()).Concat(p.jumps??Array.Empty<Vector3>())).ToArray();
   for(int i=0;i<4&&points.Length>0;i++){
    int index=Mathf.Clamp((int)(points.Length*new[]{.12f,.35f,.60f,.85f}[i]),0,points.Length-1);var point=points[index];var forward=points[Mathf.Min(points.Length-1,index+1)]-points[Mathf.Max(0,index-1)];forward.y=0;if(forward.sqrMagnitude<.1f)forward=Vector3.forward;var side=Vector3.Cross(Vector3.up,forward.normalized)*(i%2==0?1:-1);var p=point+side*(37+i*3);float top=point.y-8;
    var foundation=Put("RoundLayerCake",new Vector3(p.x,top-9,p.z),new Vector3(26,18,24),i*21,airborne,true,false);if(!foundation)continue;Put("WhippedCream",new Vector3(p.x-7,top,p.z+5),5,0,airborne,true,false);
    if(stage==2){Put("GoldenWafflePlaque",new Vector3(p.x+7,top+.05f,p.z),2,25,airborne);Put("Cookie",new Vector3(p.x,top+.8f,p.z),5,0,airborne);Put("IcedGingerbreadBakery",new Vector3(p.x-2,top,p.z-2),1.25f,170,airborne,true,false,tint);}
    else if(stage==3){Put("ChocolateTownhouse",new Vector3(p.x,top,p.z),1.7f,160,airborne,true,false);Put("ChocolateWelcomeArch",new Vector3(p.x+8,top,p.z),1.5f,-10,airborne);}
    else if(stage==4){for(int k=0;k<3;k++)Put("Macaron",new Vector3(p.x,top+1.6f+k*2.2f,p.z),new Vector3(5.4f,2.2f,5.4f),k*15,airborne);Put("SpiralLollipopTree",new Vector3(p.x+8,top,p.z+1),2.2f,0,airborne,true,false,mint);}
    else if(stage==5){Put("RoundLayerCake",new Vector3(p.x,top+4.5f,p.z),new Vector3(16,9,16),0,airborne);Put("WhippedCream",new Vector3(p.x,top+9,p.z),7,0,airborne);Put("Strawberry",new Vector3(p.x,top+15,p.z),4.5f,20,airborne);}
    else {Put("SugarCastle",new Vector3(p.x,top,p.z),1.8f,155,airborne,true,false);Put("SpiralLollipopTree",new Vector3(p.x+9,top,p.z),2,0,airborne,true,false,lavender);}
    Put("RoseCloudBank",new Vector3(p.x,top-17,p.z+7),5.2f,i*27,airborne,true,false);
   }
   summary.Add(names[stage-2]+": "+(count-before)+" scenery instances");
  }
  var royal=Group("Goal_Backdrop_OriginalGoalUnchanged",root);var goal=layout.goal;var royalGround=Put("FondantMeadowPatch",new Vector3(goal.x,.001f,goal.z),new Vector3(90,1,80),30,royal,false);royalGround.GetComponent<Renderer>().sharedMaterial=cream;
  foreach(int side in new[]{-1,1}){var p=goal+new Vector3(side*31,-8,26);Put("RoundLayerCake",p-Vector3.up*9,new Vector3(26,18,24),0,royal);Put("SugarCastle",p,2.1f,180,royal);Put("RoseCloudBank",p-Vector3.up*17,7,0,royal);}
  var horizon=Group("OuterHorizon_CloudAndCakeSilhouettes",root);
  for(int i=0;i<5;i++){float coordinate=-170+i*135;foreach(int edge in new[]{0,1,2,3}){var p=edge==0?new Vector3(coordinate,14,-480):edge==1?new Vector3(coordinate,14,480):edge==2?new Vector3(-480,14,coordinate):new Vector3(480,14,coordinate);Put("RoseCloudBank",p,17,i*31,horizon,false,false);}}
  foreach(var p in new[]{new Vector3(290,0,-280),new Vector3(320,0,80),new Vector3(210,0,350),new Vector3(-310,0,340)}){Put("RoundLayerCake",p+Vector3.up*20,new Vector3(42,40,42),0,horizon);Put("WhippedCream",p+Vector3.up*40,14,0,horizon);Put("Strawberry",p+Vector3.up*52,7,0,horizon);}
  int reskinned=ApplySurfaces();ConfectioneryGroundFinish.Apply();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());var result=string.Join("\n",summary)+"\nReskinned existing renderers="+reskinned+"\nAdded="+count+", overlaps rejected="+rejected+", no gameplay colliders added";System.IO.File.WriteAllText(Root+"/ExpansionBuild.txt",result);return result;
 }
}
}

