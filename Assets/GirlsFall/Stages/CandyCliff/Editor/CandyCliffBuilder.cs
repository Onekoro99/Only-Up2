using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEngine.UI;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using TMPro;using OnlyUpPrototype;
namespace GirlsFall.CandyCliff.Editor {
public static class CandyCliffBuilder {
public const string Root="Assets/GirlsFall/Stages/CandyCliff";
public const string ScenePath=Root+"/Scenes/CandyCliff_200m.unity";
public const string DefinitionPath=Root+"/Data/CandyCliff_200m.asset";
static Dictionary<string,GameObject> prefabs;static System.Random random;static Material[] areaCreams;
static void Asset(UnityEngine.Object obj,string path){var old=AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);if(old){EditorUtility.CopySerialized(obj,old);UnityEngine.Object.DestroyImmediate(obj);EditorUtility.SetDirty(old);}else AssetDatabase.CreateAsset(obj,path);}
static void Ref(UnityEngine.Object obj,string field,UnityEngine.Object value){var so=new SerializedObject(obj);var p=so.FindProperty(field);if(p==null)throw new Exception("Missing property "+field);p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
static void Number(UnityEngine.Object obj,string field,int value){var so=new SerializedObject(obj);so.FindProperty(field).intValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
public static void ImportKit(){
var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)throw new Exception("URP Lit not found");
var keys=new[]{"Chocolate","Sponge","Cream","Pink","Blue","Berry","Leaf","Cloud","Gold"};
var colors=new[]{Color.white,Color.white,new Color(1,.95f,.86f),new Color(1,.57f,.73f),new Color(.48f,.81f,.94f),new Color(.88f,.075f,.13f),new Color(.24f,.51f,.29f),new Color(1,.90f,.95f),new Color(1,.79f,.37f)};
var smooth=new[]{.58f,.14f,.46f,.49f,.48f,.5f,.2f,.05f,.42f};var mats=new Dictionary<string,Material>();
for(int i=0;i<keys.Length;i++){
var path=Root+"/Materials/CC_"+keys[i]+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}mat.shader=shader;mat.SetColor("_BaseColor",colors[i]);mat.SetFloat("_Smoothness",smooth[i]);mat.SetFloat("_Metallic",0);mat.enableInstancing=true;
if(i<2){foreach(var suffix in new[]{"BaseColor","Normal"}){var tp=Root+"/Textures/CC_"+keys[i]+"_"+suffix+".png";var ti=(TextureImporter)AssetImporter.GetAtPath(tp);ti.maxTextureSize=512;ti.textureCompression=TextureImporterCompression.Compressed;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Repeat;ti.textureType=suffix=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;ti.SaveAndReimport();mat.SetTexture(suffix=="Normal"?"_BumpMap":"_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tp));}mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.45f);mat.SetTextureScale("_BaseMap",new Vector2(.7f,.7f));mat.SetTextureScale("_BumpMap",new Vector2(.7f,.7f));}
EditorUtility.SetDirty(mat);mats["CC_"+keys[i]]=mat;
}
var imported=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/CandyCliffKit.fbx");var kit=(GameObject)PrefabUtility.InstantiatePrefab(imported);
try{
foreach(Transform source in kit.transform){
var root=new GameObject(source.name);var renderers=new List<Renderer>();Mesh collision=null;
foreach(var mf in source.GetComponentsInChildren<MeshFilter>(true)){
var mesh=UnityEngine.Object.Instantiate(mf.sharedMesh);mesh.name=mf.name;var matrix=Matrix4x4.Translate(-source.position)*mf.transform.localToWorldMatrix;mesh.vertices=mesh.vertices.Select(v=>{var p=matrix.MultiplyPoint3x4(v);if(Mathf.Abs(p.y)<.003f)p.y=0;return p;}).ToArray();var normalMatrix=matrix.inverse.transpose;if(mesh.normals.Length==mesh.vertexCount)mesh.normals=mesh.normals.Select(n=>normalMatrix.MultiplyVector(n).normalized).ToArray();else mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();var path=Root+"/Meshes/"+mf.name+".asset";Asset(mesh,path);mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
if(mf.name.EndsWith("_COL")){collision=mesh;continue;}
var g=new GameObject(mf.name);g.transform.SetParent(root.transform,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterials=mf.GetComponent<Renderer>().sharedMaterials.Select(m=>mats[m.name]).ToArray();if(source.name=="CloudCluster")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderers.Add(r);
}
if(collision)root.AddComponent<MeshCollider>().sharedMesh=collision;
var lod=root.AddComponent<LODGroup>();var hi=renderers.Where(r=>r.name.EndsWith("_LOD0")).ToArray();var lo=renderers.Where(r=>r.name.EndsWith("_LOD1")).ToArray();lod.SetLODs(new[]{new LOD(.10f,hi),new LOD(.003f,lo)});lod.RecalculateBounds();PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/"+root.name+".prefab");UnityEngine.Object.DestroyImmediate(root);
}
}finally{UnityEngine.Object.DestroyImmediate(kit);}
AssetDatabase.SaveAssets();
}
static GameObject Put(string key,Transform parent,Vector3 position,Vector3 scale,Quaternion rotation,bool colliders=false){
var g=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[key]);g.transform.SetParent(parent,false);g.transform.localPosition=position;g.transform.localRotation=rotation;g.transform.localScale=scale;
if(!colliders)foreach(var c in g.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);return g;
}
static void TintCream(GameObject go,int area){foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>m.name=="CC_Cream"?areaCreams[Mathf.Clamp(area,0,4)]:m).ToArray();}
static Transform Group(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g.transform;}
static void Label(string text,Transform parent,Vector3 position,float size=1){
var g=new GameObject("RouteLabel");g.transform.SetParent(parent,false);g.transform.localPosition=position;var t=g.AddComponent<TextMeshPro>();t.text=text;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.color=new Color(1,.94f,.76f);t.rectTransform.sizeDelta=new Vector2(18,3);t.textWrappingMode=TextWrappingModes.NoWrap;
}
static Vector3 PathPoint(float distance,CandyCliffStageDefinition d){
float hx=d.width*.5f+5,hz=d.depth*.5f+5,r=8;var points=new List<Vector3>();points.Add(new Vector3(0,0,hz));points.Add(new Vector3(hx-r,0,hz));
System.Action<float,float,float,float> arc=(cx,cz,start,end)=>{for(int j=1;j<=24;j++){float angle=Mathf.Lerp(start,end,j/24f)*Mathf.Deg2Rad;points.Add(new Vector3(cx+r*Mathf.Cos(angle),0,cz+r*Mathf.Sin(angle)));}};
arc(hx-r,hz-r,90,0);points.Add(new Vector3(hx,0,-hz+r));arc(hx-r,-hz+r,0,-90);points.Add(new Vector3(-hx+r,0,-hz));arc(-hx+r,-hz+r,-90,-180);points.Add(new Vector3(-hx,0,hz-r));arc(-hx+r,hz-r,180,90);points.Add(new Vector3(0,0,hz));
var lengths=new List<float>{0};float total=0;for(int i=1;i<points.Count;i++){total+=Vector3.Distance(points[i-1],points[i]);lengths.Add(total);}float v=Mathf.Repeat(distance,total);int idx=lengths.BinarySearch(v);if(idx<0)idx=~idx;idx=Mathf.Clamp(idx,1,points.Count-1);return Vector3.Lerp(points[idx-1],points[idx],Mathf.InverseLerp(lengths[idx-1],lengths[idx],v));
}
static string Kind(int index){return new[]{"CakePlatform","CookiePlatform","ChocolateLedge","MacaronPlatform"}[index%4];}
static float Radius(string kind){return kind=="ChocolateLedge"?.93f:kind=="MacaronPlatform"?.92f:.96f;}
static Transform Platform(string kind,Transform parent,Vector3 pos,float width,Vector3 tangent,string name){
float s=width/(2*Radius(kind));var q=tangent.sqrMagnitude>.001f?Quaternion.LookRotation(Vector3.ProjectOnPlane(tangent,Vector3.up).normalized,Vector3.up):Quaternion.identity;
var g=Put(kind,parent,pos,new Vector3(s,1,s),q,true);g.name=name;return g.transform;
}
static float WidthAt(float y,CandyCliffStageDefinition d,int index){int area=Mathf.Clamp((int)(y/(d.height/5)),0,4);return index==0?5.5f:(index%18==0?Mathf.Max(3.5f,d.areas[area].platformWidth):d.areas[area].platformWidth);}
static void BindPortraits(GirlsFall.Dialogue.DialogueManager dm){
var pc=dm.ui.portraits;
foreach(var entry in pc.expressions){if(entry.sprite)continue;var name=entry.expression.ToString().ToLowerInvariant();var source="Assets/Art/ADV/Heroine/"+name+".png";var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(source);if(!texture)throw new Exception("Missing existing portrait "+source);
var path=Root+"/Data/Portrait_"+name+".asset";var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(!sprite){sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);sprite.name="Heroine_"+name;AssetDatabase.CreateAsset(sprite,path);}
var raw=new Texture2D(2,2,TextureFormat.RGBA32,false);ImageConversion.LoadImage(raw,File.ReadAllBytes(source),false);var pixels=raw.GetPixels32();int minX=raw.width,minY=raw.height,maxX=0,maxY=0;for(int y=0;y<raw.height;y++)for(int x=0;x<raw.width;x++)if(pixels[y*raw.width+x].a>=32){minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}entry.alphaBounds=new Rect((float)minX/raw.width,(float)minY/raw.height,(float)(maxX-minX+1)/raw.width,(float)(maxY-minY+1)/raw.height);UnityEngine.Object.DestroyImmediate(raw);entry.sprite=sprite;entry.analyzedSprite=sprite;
}
EditorUtility.SetDirty(pc);PrefabUtility.RecordPrefabInstancePropertyModifications(pc);
}
[MenuItem("Tools/Girls Fall/Candy Cliff/1 - Build New Cliff Stage")]
public static void Build(){
if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play Mode first.");
if(!AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Prefabs/ChocolateRock_A.prefab"))ImportKit();
var d=AssetDatabase.LoadAssetAtPath<CandyCliffStageDefinition>(DefinitionPath);if(!d){d=ScriptableObject.CreateInstance<CandyCliffStageDefinition>();AssetDatabase.CreateAsset(d,DefinitionPath);}
if(d.areas==null||d.areas.Length!=5)throw new Exception("Exactly five areas required.");
if(!File.Exists(ScenePath)){if(!AssetDatabase.CopyAsset("Assets/CandyKingdom/Scenes/CandyTown_EnclosedWorld.unity",ScenePath))throw new Exception("Cannot create stage scene");}
var current=SceneManager.GetActiveScene();if(current.isDirty){var backup="Backups/CandyCliff_Unsaved_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";EditorSceneManager.SaveScene(current,backup,true);}
Directory.CreateDirectory("Backups/CandyCliffRegenerations");File.Copy(ScenePath,"Backups/CandyCliffRegenerations/CandyCliff_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity",false);var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
var discard=new[]{"TestGround","PrototypeStage","PrototypeHUD","CandyTown_Generated","DreamCandyWorld","ShortcakeAdventureGenerated","BoundaryWorldGenerated","CandyCliff"};
foreach(var g in scene.GetRootGameObjects())if(discard.Contains(g.name))UnityEngine.Object.DestroyImmediate(g);
prefabs=Directory.GetFiles(Root+"/Prefabs","*.prefab").ToDictionary(p=>System.IO.Path.GetFileNameWithoutExtension(p),p=>AssetDatabase.LoadAssetAtPath<GameObject>(p));random=new System.Random(d.seed);
areaCreams=new Material[5];var frostingColors=new[]{new Color(1,.95f,.86f),new Color(1,.78f,.86f),new Color(.81f,.96f,.90f),new Color(.86f,.81f,.98f),new Color(1,.91f,.69f)};for(int a=0;a<5;a++){var path=Root+"/Materials/Area"+(a+1)+"_Frosting.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/CC_Cream.mat"));mat.SetColor("_BaseColor",frostingColors[a]);AssetDatabase.CreateAsset(mat,path);}areaCreams[a]=mat;}var main=new GameObject("CandyCliff");var stage=main.AddComponent<CandyCliffStageLayout>();stage.definition=d;
var body=Group("Cliff_Modules",main.transform);var platforms=Group("Platforms",main.transform);var branches=Group("AlternativeRoutes",main.transform);var deco=Group("Decorations",main.transform);var bg=Group("Background_NotPlayable",main.transform);var baseRoot=Group("Cliff_Base",main.transform);
int columns=8,rows=Mathf.CeilToInt(d.height/10);float cw=d.width/columns;
for(int row=0;row<rows;row++){
float h=Mathf.Min(10,d.height-row*10);Put("ChocolateRock_B",body,new Vector3(0,row*10,0),new Vector3(d.width/10,h/10,d.depth/14*.97f),Quaternion.identity);for(int col=0;col<columns;col++){
float x=-d.width*.5f+cw*(col+.5f);
Put("ChocolateRock_"+(char)('A'+random.Next(3)),body,new Vector3(x,row*10,0),new Vector3(cw/10*1.03f,h*.78f/10,d.depth/14),Quaternion.identity);
Put("SpongeLayer",body,new Vector3(x,row*10+h*.75f,0),new Vector3(cw/10*1.03f,h*.21f/2,d.depth/14),Quaternion.identity);
var cap=Put("CreamLayer",body,new Vector3(x,row*10+h*.95f+Mathf.Sin(row*2.4f+col*1.3f)*.25f,0),new Vector3(cw/10*1.03f,h*.06f/.38f,d.depth/14),Quaternion.identity);TintCream(cap,Mathf.FloorToInt(row*10/(d.height/5)));
}var wall=new GameObject("CliffCollision_"+row);wall.transform.SetParent(body,false);wall.transform.localPosition=new Vector3(0,row*10+h*.5f,0);wall.AddComponent<BoxCollider>().size=new Vector3(d.width+2,h,d.depth+4);}
float groundExtent=Mathf.Max(d.width,d.depth)*1.05f+14;
var groundVisual=Put("SpongeLayer",baseRoot,new Vector3(0,-4,0),new Vector3(groundExtent*2/10,2,groundExtent*2/14),Quaternion.identity);var groundMat=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/GroundBiscuit.mat");if(!groundMat){groundMat=new Material(AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/CC_Sponge.mat"));groundMat.SetTextureScale("_BaseMap",Vector2.one*8);groundMat.SetTextureScale("_BumpMap",Vector2.one*8);AssetDatabase.CreateAsset(groundMat,Root+"/Materials/GroundBiscuit.mat");}foreach(var r in groundVisual.GetComponentsInChildren<Renderer>())r.sharedMaterial=groundMat;
var ground=new GameObject("ContinuousLowerGround");ground.transform.SetParent(baseRoot,false);ground.transform.localPosition=new Vector3(0,-2,0);ground.AddComponent<BoxCollider>().size=new Vector3(groundExtent*1.65f,4,groundExtent*1.65f);
float bound=groundExtent*.80f;for(int side=0;side<4;side++){float a=side*Mathf.PI*.5f;var normal=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));var tangent=new Vector3(normal.z,0,-normal.x);
for(int i=0;i<12;i++)Put("ChocolateRock_"+(char)('A'+i%3),baseRoot,normal*bound+tangent*((i-5.5f)*bound/6),new Vector3(bound/6/10*1.1f,.75f,.35f),Quaternion.LookRotation(normal));
var barrier=new GameObject("VisibleTerrainBoundary_"+side);barrier.transform.SetParent(baseRoot,false);barrier.transform.localPosition=normal*bound+Vector3.up*3.5f;barrier.transform.localRotation=Quaternion.LookRotation(normal);barrier.AddComponent<BoxCollider>().size=new Vector3(bound*2+2,7,4);}
var positions=new List<Vector3>();var widths=new List<float>();float arc=0,y=0;int index=0;
for(int guard=0;guard<1100;guard++){
float w=WidthAt(y,d,index);var pos=PathPoint(arc,d)+Vector3.up*y;positions.Add(pos);widths.Add(w);var tangent=PathPoint(arc+.1f,d)-PathPoint(arc-.1f,d);
var p=Platform(Kind(index),platforms,pos,w,tangent,"Main_"+index.ToString("D3")+"_Area"+(Mathf.Clamp((int)(y/(d.height/5)),0,4)+1));stage.mainPlatforms.Add(p);
if(index>0)stage.edges.Add(new CliffRouteEdge{from=stage.mainPlatforms[index-1],to=p,fromWidth=widths[index-1],toWidth=w});
if(index%9==0){Label(index.ToString("D3")+" / "+Mathf.RoundToInt(y)+"m",deco,pos+Vector3.up*.14f,.65f);}
if(index%3==0){var normal=new Vector3(pos.x/(d.width*d.width),0,pos.z/(d.depth*d.depth)).normalized;Put("ChocolateLedge",deco,pos-normal*2.2f-Vector3.up*.58f,new Vector3(w*.6f,.8f,3.8f),Quaternion.LookRotation(normal));}
if(index>0&&index%18==0){Put("CandyTree",deco,pos+new Vector3(w*.35f,0,0),Vector3.one*.65f,Quaternion.identity);}
if(y>=d.height-.001f)break;
int area=Mathf.Clamp((int)(y/(d.height/5)),0,4);float nextY=Mathf.Min(d.height,y+Mathf.Clamp(d.areas[area].rise,.5f,.95f));float nextW=WidthAt(nextY,d,index+1);arc+=(w+nextW)*.5f+Mathf.Clamp(d.areas[area].edgeGap,.3f,.9f);y=nextY;index++;if(index>1100)throw new Exception("Platform count exceeds budget");
}
for(int start=20;start+5<stage.mainPlatforms.Count;start+=45){var from=stage.mainPlatforms[start];var to=stage.mainPlatforms[start+4];Transform prior=from;float priorW=widths[start];
for(int k=1;k<=6;k++){float t=k/6f;var center=Vector3.Lerp(from.position,to.position,t);var n=new Vector3(center.x/(d.width*d.width),0,center.z/(d.depth*d.depth)).normalized;center+=n*Mathf.Sin(t*Mathf.PI)*d.branchOffset;float w=1.4f;var next=k==6?to:Platform("MacaronPlatform",branches,center,w,to.position-from.position,"Branch_"+start+"_"+k);if(k==6)w=widths[start+4];stage.edges.Add(new CliffRouteEdge{from=prior,to=next,fromWidth=priorW,toWidth=w,branch=true});prior=next;priorW=w;}}
stage.start=Group("StageStart",main.transform);stage.start.position=positions[0]+Vector3.up*.10f;stage.start.rotation=Quaternion.Euler(0,90,0);
var lastDirection=Vector3.ProjectOnPlane(positions.Last()-positions[positions.Count-2],Vector3.up).normalized;var summitPosition=positions.Last()+lastDirection*(widths.Last()*.5f+3.5f+.5f);var goalPlatform=Platform("CakePlatform",platforms,summitPosition,7,lastDirection,"SummitCakeTerrace");
stage.edges.Add(new CliffRouteEdge{from=stage.mainPlatforms.Last(),to=goalPlatform,fromWidth=widths.Last(),toWidth=7});
var goalObject=new GameObject("CandyCliff_Goal");goalObject.transform.SetParent(main.transform,false);goalObject.transform.position=summitPosition+Vector3.up*1;var goal=goalObject.AddComponent<PrototypeGoal>();stage.goal=goalObject.transform;
Put("SugarCastle",deco,summitPosition+new Vector3(0,0,-9),Vector3.one*1.2f,Quaternion.identity);
Label("SUGAR SUMMIT / "+Mathf.RoundToInt(d.height)+"m",deco,summitPosition+new Vector3(0,5,0),1.2f);
for(int a=1;a<5;a++){int i=positions.FindIndex(p=>p.y>=a*d.height/5);var p=positions[i];Put("CandyTree",deco,p+new Vector3(0,0,2),Vector3.one*1.5f,Quaternion.identity);Label("AREA "+(a+1),deco,p+Vector3.up*3,1.2f);}
int clouds=Mathf.RoundToInt(50*d.decorationDensity);
for(int i=0;i<clouds;i++){float angle=i*2.39996f;float radius=125+(i%5)*17;float cy=-6+(i%5)*d.height*.21f;Put("CloudCluster",bg,new Vector3(Mathf.Cos(angle)*radius,cy,Mathf.Sin(angle)*radius),Vector3.one*(4+random.Next(6)),Quaternion.Euler(0,random.Next(360),0));}
for(int gx=-3;gx<=3;gx++)for(int gz=-3;gz<=3;gz++){var p=new Vector3(gx*46,-14-Mathf.Abs(gx+gz)%3,gz*46);Put("CloudCluster",bg,p,Vector3.one*(9+(gx*gx+gz*gz)%3),Quaternion.Euler(0,(gx*51+gz*37)%360,0));}
for(int i=0;i<12;i++){float angle=i*Mathf.PI*2/12;float radius=125+i%3*22;var p=new Vector3(Mathf.Cos(angle)*radius,15+i*15,Mathf.Sin(angle)*radius);float sc=1+i%3*.5f;Put("FloatingIsland",bg,p,Vector3.one*sc,Quaternion.identity);Put(i%3==0?"SugarCastle":"CandyTree",bg,p+Vector3.up*(.7f*sc),Vector3.one*sc,Quaternion.Euler(0,i*30,0));}
Put("RainbowBridge",bg,new Vector3(95,65,60),Vector3.one*3,Quaternion.Euler(0,25,0));Put("RainbowBridge",bg,new Vector3(-100,145,-70),Vector3.one*3.5f,Quaternion.Euler(0,-30,0));
for(int i=0;i<Mathf.RoundToInt(40*d.decorationDensity);i++){float a=i*2.4f,r=55+(i%4)*2;var p=new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r);Put(i%3==0?"Strawberry":i%3==1?"WhippedCream":"CandyTree",deco,p,Vector3.one*(1+random.Next(3)),Quaternion.Euler(0,i*37,0));}
var roots=scene.GetRootGameObjects();var player=roots.Single(g=>g.name=="model_chara");var motor=player.GetComponent<PrototypePlayerMotor>();var camera=roots.Single(g=>g.name=="Main Camera").GetComponent<Camera>();var orbit=camera.GetComponent<ThirdPersonOrbitCamera>();player.transform.position=stage.start.position;player.transform.rotation=stage.start.rotation;Ref(motor,"movementCamera",camera.transform);Ref(orbit,"target",player.transform);camera.farClipPlane=1500;var viewSettings=new SerializedObject(orbit);viewSettings.FindProperty("yaw").floatValue=90;viewSettings.ApplyModifiedPropertiesWithoutUndo();camera.transform.position=player.transform.position+new Vector3(-3,1.5f,0);camera.transform.LookAt(player.transform.position+Vector3.up*1.2f);
Ref(goal,"player",player.transform);var save=player.GetComponent<AutoSaveController>();Ref(save,"goal",goal);Number(save,"stage",2);var respawn=player.GetComponent<StageRespawn>();Ref(respawn,"startPoint",stage.start);Ref(respawn,"orbitCamera",orbit);
var so=new SerializedObject(respawn);so.FindProperty("killHeight").floatValue=-20;so.ApplyModifiedPropertiesWithoutUndo();
var dm=roots.SelectMany(g=>g.GetComponentsInChildren<GirlsFall.Dialogue.DialogueManager>(true)).First();dm.motor=motor;dm.autosave=save;var controls=GirlsFall.Integration.Editor.ApplicationSetup.Controls(scene);var menu=roots.SelectMany(g=>g.GetComponentsInChildren<GameplayMenuController>(true)).FirstOrDefault();if(menu){menu.autosave=save;menu.gameplayControls=controls;EditorUtility.SetDirty(menu);PrefabUtility.RecordPrefabInstancePropertyModifications(menu);}dm.gameplayControls=controls.Concat(menu?new Behaviour[]{menu}:new Behaviour[0]).ToArray();BindPortraits(dm);EditorUtility.SetDirty(dm);PrefabUtility.RecordPrefabInstancePropertyModifications(dm);
var light=roots.Single(g=>g.name=="Directional Light").GetComponent<Light>();light.transform.rotation=Quaternion.Euler(27,145,0);light.color=new Color(1,.88f,.77f);light.intensity=1.4f;light.shadows=LightShadows.Soft;
RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.69f,.76f,.92f);RenderSettings.ambientEquatorColor=new Color(.66f,.47f,.54f);RenderSettings.ambientGroundColor=new Color(.32f,.24f,.29f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.94f,.77f,.83f);RenderSettings.fogDensity=.0016f;
var skyPath=Root+"/Materials/CliffSunsetSky.mat";var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);if(!sky){sky=new Material(Shader.Find("GirlsFall/CandyCliff/SunsetSky"));AssetDatabase.CreateAsset(sky,skyPath);}sky.shader=Shader.Find("GirlsFall/CandyCliff/SunsetSky");sky.SetColor("_Zenith",new Color(.48f,.68f,.92f));sky.SetColor("_Horizon",new Color(1,.73f,.77f));sky.SetColor("_Lower",new Color(.87f,.75f,.88f));RenderSettings.skybox=sky;RenderSettings.sun=light;
var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==ScenePath))build.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=build.ToArray();
AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Selection.activeGameObject=main;Physics.SyncTransforms();
Directory.CreateDirectory("Library/CandyCliff");File.WriteAllText("Library/CandyCliff/Layout.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{height=d.height,main=stage.mainPlatforms.Count,edges=stage.edges.Count,branches=stage.edges.Count(e=>e.branch),positions=stage.mainPlatforms.Select(p=>new[]{p.position.x,p.position.y,p.position.z}).ToArray()},Newtonsoft.Json.Formatting.Indented));
}
[MenuItem("Tools/Girls Fall/Candy Cliff/2 - Regenerate Current Cliff")]
public static void Regenerate(){if(SceneManager.GetActiveScene().path!=ScenePath)throw new Exception("Open the CandyCliff scene first; original scenes are never regenerated.");Build();}
}
}
