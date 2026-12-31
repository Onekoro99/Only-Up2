
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;
namespace GirlsFall.CandyAreaGraybox.Editor {
public static class CandyAreaFinishing {
 const string Root=CandyAreaBuilder.Root; static CandyAreaLayout layout;static Material wafer,icing,chocolate;static int solidParts,props;
 static Transform Group(string n,Transform p){var g=new GameObject(n);g.transform.SetParent(p,false);return g.transform;}
 static Material Material(string n,Color c,float smooth){var path=Root+"/Materials/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/Cream.mat"));AssetDatabase.CreateAsset(m,path);}m.color=c;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smooth);m.enableInstancing=true;EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);return m;}
 static GameObject Box(string n,Transform parent,Vector3 top,Vector3 size,Material mat,Quaternion? rotation=null){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(parent,false);g.transform.rotation=rotation??Quaternion.identity;g.transform.position=top-g.transform.up*size.y/2;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;solidParts++;return g;}
 static Vector3 Flat(Vector3 v){v.y=0;return v.normalized;}
 static bool Clear(Vector3 p,float radius,float height){return !layout.paths.SelectMany(x=>x.walk.Concat(x.jumps)).Any(v=>new Vector2(v.x-p.x,v.z-p.z).magnitude<radius&&v.y>p.y-2&&v.y<p.y+height+2);}
 static Mesh SaveMesh(string path,Mesh mesh){var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);AssetDatabase.SaveAssetIfDirty(old);return old;}AssetDatabase.CreateAsset(mesh,path);return mesh;}
 static GameObject Kit(string name,string source){
  string target=Root+"/Prefabs/Decor_"+name+".prefab";var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(target);if(prefab)return prefab;
  var original=AssetDatabase.LoadAssetAtPath<GameObject>(source);if(!original)throw new Exception("Missing existing candy asset: "+source);
  var holder=new GameObject("Decor_"+name);var filters=original.GetComponentsInChildren<MeshFilter>(true);var materialGroups=new Dictionary<Material,List<CombineInstance>>();
  foreach(var f in filters){var r=f.GetComponent<MeshRenderer>();if(!r||!f.sharedMesh)continue;for(int s=0;s<f.sharedMesh.subMeshCount;s++){var material=r.sharedMaterials[Mathf.Min(s,r.sharedMaterials.Length-1)];if(!materialGroups.ContainsKey(material))materialGroups[material]=new List<CombineInstance>();materialGroups[material].Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=s,transform=original.transform.worldToLocalMatrix*f.transform.localToWorldMatrix});}}
  int i=0;foreach(var pair in materialGroups){var mesh=new Mesh{name=name+"_Material_"+i};mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.CombineMeshes(pair.Value.ToArray(),true,true);mesh.RecalculateBounds();mesh=SaveMesh(Root+"/Meshes/Decor_"+name+"_"+i+".asset",mesh);var child=Group("Solid_"+i,holder.transform);child.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;child.gameObject.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;child.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;i++;}
  prefab=PrefabUtility.SaveAsPrefabAsset(holder,target);UnityEngine.Object.DestroyImmediate(holder);return prefab;
 }
 static Bounds BoundsOf(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
 static GameObject Place(GameObject prefab,Transform parent,Vector3 p,float width,bool top=false,float yaw=0){var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);g.transform.rotation=Quaternion.Euler(0,yaw,0);var before=BoundsOf(g);g.transform.localScale*=width/Mathf.Max(before.size.x,before.size.z);var b=BoundsOf(g);g.transform.position+=p-new Vector3(b.center.x,top?b.max.y:b.min.y,b.center.z);props++;return g;}
 public static void Apply(Transform world){
  layout=AssetDatabase.LoadAssetAtPath<CandyAreaLayout>(CandyAreaBuilder.LayoutPath);if(!layout)throw new Exception("Generate layout first");solidParts=props=0;
  wafer=Material("BakedWafer",new Color(.78f,.48f,.24f),.12f);icing=Material("SoftIcing",new Color(1,.92f,.86f),.3f);chocolate=Material("SmoothChocolate",new Color(.28f,.105f,.055f),.48f);
  foreach(var mf in world.GetComponentsInChildren<MeshFilter>(true)){
   if(mf.name=="CreamLayer"||mf.name=="Cream_Section_Identifier"||mf.transform.GetComponentsInParent<Transform>().Any(t=>t.name=="Castle_Goal_Landmark_VisualOnly")){
    foreach(var old in mf.GetComponents<Collider>())old.enabled=false;var mc=mf.GetComponent<MeshCollider>();if(!mc)mc=mf.gameObject.AddComponent<MeshCollider>();mc.sharedMesh=mf.sharedMesh;mc.enabled=true;mc.isTrigger=false;solidParts++;
   }
   if(mf.name=="Continuous_Roof_Ledge_Bridge")mf.GetComponent<Renderer>().sharedMaterial=wafer;
   if(mf.name.StartsWith("CookieGround_"))mf.GetComponent<Renderer>().sharedMaterial=wafer;
  }
  var castle=world.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Castle_Goal_Landmark_VisualOnly");if(castle)castle.name="Castle_Goal_Solid";
  var decor=Group("CandyWorld_SolidDecoration",world);var surface=decor.gameObject.AddComponent<GrayboxStageSurface>();surface.stage=1;
  var finale=Group("Castle_Courtyard_Access",world);finale.gameObject.AddComponent<GrayboxStageSurface>().stage=6;
  var a=layout.goal-Vector3.up*.13f;var b=a+Vector3.forward*14;Box("Chocolate_Courtyard_Bridge",finale,(a+b)/2,new Vector3(3.6f,.8f,14),chocolate);Box("Cream_Courtyard",finale,b,new Vector3(12,1,8),icing);
  if(layout.definition.decorationDensity<=0){Debug.Log("Solid candy terrain applied");return;}
  var pink=Kit("PinkCottage","Assets/CandyKingdom/ArtUpgrade/Prefabs/PinkCookieCottage.prefab");
  var blue=Kit("BlueCottage","Assets/CandyKingdom/ArtUpgrade/Prefabs/BlueCupcakeCottage.prefab");
  var tree=Kit("CandyTree","Assets/CandyKingdom/ArtUpgrade/Prefabs/CandyTree.prefab");
  var lamp=Kit("LollipopLamp","Assets/CandyKingdom/ArtUpgrade/Prefabs/LollipopLamp.prefab");
  var cookie=Kit("CookieTerrace","Assets/CandyKingdom/ArtUpgrade/Prefabs/SweetPlatform_0.prefab");
  int count=Mathf.RoundToInt(10+layout.definition.decorationDensity*20);var rng=new System.Random(layout.definition.seed);
  for(int i=0;i<count;i++){float x=-380+(i%7)*20;float z=-326+(i/7)*50;var p=new Vector3(x,0,z);if(Clear(p,7,12)){Place(i%2==0?pink:blue,decor,p,6.5f,false,i%2==0?25:-30);var t=p+new Vector3(7,0,7);if(Clear(t,4,9))Place(tree,decor,t,4.5f,false,(float)rng.NextDouble()*360);}}
  foreach(var path in layout.paths.Where(x=>!x.hard&&!x.recovery)){
   var stage=Group("SweetRest_S"+path.stage+"_Fork"+path.fork,decor);stage.gameObject.AddComponent<GrayboxStageSurface>().stage=path.stage;
   int k=Mathf.Clamp((int)(path.walk.Length*.47f),1,path.walk.Length-2);var p=path.walk[k];var f=Flat(path.walk[k+1]-path.walk[k-1]);var side=Vector3.Cross(Vector3.up,f);var q=Quaternion.LookRotation(f);
   var site=p+side*10;bool can=Clear(site,7,12);if(!can){site=p-side*10;side=-side;can=Clear(site,7,12);}
   if(can){
    Place(cookie,stage,site,10,true);var d=site-p;Box("Wafer_Overlook_Access",stage,(site+p)/2,new Vector3(2.8f,.6f,d.magnitude),wafer,Quaternion.LookRotation(d));
    var treeSite=site+f*3.3f;if(Clear(treeSite,2,8))Place(tree,stage,treeSite-Vector3.up*.08f,2.4f,false,path.fork*60);
    var lampSite=site-f*3.3f;if(Clear(lampSite,1.5f,6))Place(lamp,stage,lampSite-Vector3.up*.08f,1.1f,false,path.stage*45);
   }
   // Solid small icing details stay below the original landing height.
   var objects=world.GetComponentsInChildren<Transform>().Where(t=>t.parent&&t.parent.name==path.id&&(t.name.StartsWith("Chocolate_CakeShelf_")||t.name.StartsWith("Roof_Awning_")||t.name.StartsWith("Castle_WindowLedge_"))).ToArray();
   foreach(var foot in objects.Where((x,i)=>i%3==0)){var col=foot.GetComponent<Collider>();var top=col.bounds.max.y;var pos=foot.position;pos.y=top-.18f;var w=foot.localScale.x;Box("Solid_Frosting_Band",foot.parent,pos,new Vector3(w+.04f,.13f,foot.localScale.z+.04f),icing,foot.rotation);}
  }
  // Ground-level landmarks stay clear of the entrance and retry corridor.
  for(int i=0;i<12;i++){var p=new Vector3(-397+i*17,0,-350);if(Clear(p,3,8))Place(i%2==0?tree:lamp,decor,p,i%2==0?4:1.5f,false,i*31);}
  Physics.SyncTransforms();Debug.Log("Candy finishing: "+solidParts+" solid parts, "+props+" reused candy props");
 }
}
}
