
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using OnlyUpPrototype;
namespace GirlsFall.CandyAreaGraybox.Editor {
public static class CandyAreaBuilder {
 public const string Root="Assets/GirlsFall/Areas/CandyKingdom";
 public const string ScenePath=Root+"/Scenes/CandyKingdom_Area01_Graybox.unity";
 public const string DefinitionPath=Root+"/Data/CandyArea01.asset";
 public const string LayoutPath=Root+"/Data/CandyArea01_Layout.asset";
 static CandyAreaDefinition def;static List<GrayboxPath> paths;static Transform[] stages;static Dictionary<string,Material> mats;static Dictionary<string,GameObject> nodes;static Transform labels;static Material safe,hard,cream,choco;
 static Transform Group(string name,Transform parent){var g=new GameObject(name);if(parent)g.transform.SetParent(parent,false);return g.transform;}
 static Material Mat(string key,Color color){string path=Root+"/Materials/"+key+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){var src=AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/Stages/CandyDreamWorld/Routes/Materials/Cream.mat");m=new Material(src);m.SetTexture("_BaseMap",null);if(m.HasProperty("_BumpMap"))m.SetTexture("_BumpMap",null);m.DisableKeyword("_NORMALMAP");m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.28f);m.enableInstancing=true;AssetDatabase.CreateAsset(m,path);}m.color=color;EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);return m;}
 static GameObject Box(string name,Transform parent,Vector3 top,Vector3 size,Material material,bool collision=true,Quaternion? rotation=null){
  var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);var q=rotation??Quaternion.identity;go.transform.rotation=q;go.transform.position=top-q*Vector3.up*size.y/2;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;if(!collision)go.GetComponent<Collider>().enabled=false;return go;
 }
 static GameObject Disc(string name,Transform parent,Vector3 top,float diameter,float depth,Material material,bool collision=true){
  var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(parent,false);go.transform.position=top-Vector3.up*depth/2;go.transform.localScale=new Vector3(diameter,depth/2,diameter);go.GetComponent<Renderer>().sharedMaterial=material;go.GetComponent<Collider>().enabled=false;if(collision)go.AddComponent<MeshCollider>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;return go;
 }
 static void Surface(GameObject go,int stage){var s=go.GetComponent<GrayboxStageSurface>();if(!s)s=go.AddComponent<GrayboxStageSurface>();s.stage=stage;}
 static void Label(Transform parent,Vector3 p,string text,float size=1.1f){
  var g=Group("Label_"+text,parent);g.position=p;g.gameObject.tag="EditorOnly";var tm=g.gameObject.AddComponent<TextMesh>();tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");tm.fontSize=64;tm.characterSize=size;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=new Color(.22f,.075f,.14f);tm.text=text;g.GetComponent<Renderer>().sharedMaterial=tm.font.material;
 }
 static Vector3 Node(int stage,int index,float height){var s=def.stages[stage];var local=s.nodes[index];var reference=CandyAreaDefinition.ReferenceSizes[stage];var p=s.center+new Vector2(local.x*s.size.x/reference.x,local.y*s.size.y/reference.y);return new Vector3(p.x*def.playableWidth/900,height,p.y*def.playableDepth/900);}
 static string Key(Vector3 p){return p.x.ToString("F2")+"_"+p.y.ToString("F2")+"_"+p.z.ToString("F2");}
 static void Junction(Vector3 p,int stage){
  string key=Key(p);if(nodes.ContainsKey(key)){Surface(nodes[key],stage);return;}
  var g=Disc("Junction_S"+stage,stages[Mathf.Min(stage-1,5)],p,4,1,cream);Surface(g,stage);nodes[key]=g;
 }
 static float Planar(Vector3 a,Vector3 b){return new Vector2(a.x-b.x,a.z-b.z).magnitude;}
 static Vector3 Flat(Vector3 d){d.y=0;return d.normalized;}
 static List<Vector3> SampleBezier(Vector3 a,Vector3 b,float amplitude,int steps){
  var f=Flat(b-a);if(f.sqrMagnitude<.1f)f=Vector3.forward;var side=Vector3.Cross(Vector3.up,f);float length=Planar(a,b);
  var c1=a+f*length*.27f+side*amplitude;var c2=b-f*length*.27f+side*amplitude;var result=new List<Vector3>();
  for(int i=0;i<=steps;i++){float t=i/(float)steps,u=1-t;var p=u*u*u*a+3*u*u*t*c1+3*u*t*t*c2+t*t*t*b;result.Add(p);}return result;
 }
 static float Length(List<Vector3> p){float length=0;for(int i=1;i<p.Count;i++)length+=Planar(p[i-1],p[i]);return length;}
 static List<Vector3> Resample(List<Vector3> input,int count,float[] distances=null){
  float total=Length(input);var result=new List<Vector3>();int seg=1;float accum=0;
  for(int i=0;i<count;i++){float target=distances==null?total*i/(count-1):distances[i];while(seg<input.Count-1&&accum+Planar(input[seg-1],input[seg])<target){accum+=Planar(input[seg-1],input[seg]);seg++;}float t=Mathf.Clamp01((target-accum)/Mathf.Max(.0001f,Planar(input[seg-1],input[seg])));result.Add(Vector3.Lerp(input[seg-1],input[seg],t));}return result;
 }
 static float HeightProfile(float t){float q=Mathf.Clamp01(t)*4;int i=Mathf.Min(3,(int)q);float u=Mathf.Clamp01((q-i)/.75f);return (i+u*u*(3-2*u))/4;}
 static Vector3[] Walk(Vector3 a,Vector3 b,float desired,float sign){
  desired=Mathf.Max(desired,Planar(a,b)*1.02f,Mathf.Abs(b.y-a.y)*4);float lo=0,hi=def.playableWidth*.6f;
  for(int i=0;i<20;i++){float mid=(lo+hi)/2;var trial=SampleBezier(a,b,mid*sign,80);float l=Length(trial);bool inside=trial.All(p=>Mathf.Abs(p.x)<def.playableWidth/2-10&&Mathf.Abs(p.z)<def.playableDepth/2-10);if(l<desired&&inside)lo=mid;else hi=mid;}
  var coarse=SampleBezier(a,b,(lo+hi)/2*sign,200);float total=Length(coarse);var result=Resample(coarse,Mathf.Max(3,Mathf.CeilToInt(total/3)+1));
  for(int i=0;i<result.Count;i++){var p=result[i];p.y=Mathf.Lerp(a.y,b.y,HeightProfile(Mathf.Clamp01((i/(float)(result.Count-1)-.06f)/.88f)));result[i]=p;}return result.ToArray();
 }
 static Vector3[] JumpPoints(Vector3 b,Vector3 direction,int count,float size,float gap,float totalRise,float sign){
  var f=Quaternion.Euler(0,30*sign,0)*direction;var side=Vector3.Cross(Vector3.up,f);var distances=new float[count+1];for(int i=1;i<=count;i++)distances[i]=distances[i-1]+(i==count?(size/2+2+gap):(size+gap));float target=distances[count];float bend=Mathf.Min(10,target*.13f);
  Func<float,List<Vector3>> curve=d=>{var ps=new List<Vector3>();for(int k=0;k<=160;k++){float t=k/160f;ps.Add(b-f*d*(1-t)+side*Mathf.Sin(t*Mathf.PI)*bend*sign);}return ps;};
  float lo=.1f,hi=target;for(int k=0;k<25;k++){float mid=(lo+hi)/2;if(Length(curve(mid))<target)lo=mid;else hi=mid;}
  var points=Resample(curve((lo+hi)/2),count+1,distances);for(int i=0;i<=count;i++){var p=points[i];p+=side*Mathf.Sin(i*Mathf.PI/2)*(.35f+(sign<0?.1f:0));p.y=b.y-totalRise+totalRise*i/count+Mathf.Sin(i*2*Mathf.PI/5)*(.12f+(sign<0?.02f:0));if(i==0)p.y=b.y-totalRise;if(i==count)p=b;points[i]=p;}return points.ToArray();
 }


 static Vector3[] ForkJumps(Vector3 a,Vector3 b,int n,float size,float gap,float sign){
  float[] ds=new float[n+1];for(int i=1;i<=n;i++)ds[i]=ds[i-1]+(i==1||i==n?2+size/2+gap:size+gap);
  var f=Flat(b-a);var side=Vector3.Cross(Vector3.up,f);
  Func<float,List<Vector3>> curve=amp=>{var points=new List<Vector3>();for(int k=0;k<=240;k++){float t=k/240f;points.Add(Vector3.Lerp(a,b,t)+side*amp*sign*Mathf.Pow(Mathf.Sin(Mathf.PI*t),2));}return points;};
  float lo=0,hi=ds[n];for(int i=0;i<24;i++){float mid=(lo+hi)/2;if(Length(curve(mid))<ds[n])lo=mid;else hi=mid;}
  var ps=Resample(curve((lo+hi)/2),n+1,ds);for(int i=0;i<=n;i++){var p=ps[i];p.y=Mathf.Lerp(a.y,b.y,Mathf.Min(1,i/(float)Mathf.Max(1,n-2)));ps[i]=p;}ps[0]=a;ps[n]=b;return ps.ToArray();
 }
 static void Geometry(GrayboxPath path,float walkWidth){
  var parent=Group(path.id,stages[path.stage-1]);var color=path.hard?hard:safe;var body=mats["Stage"+path.stage];var points=path.walk;
  var verts=new List<Vector3>();var triangles=new List<int>();
  if(!path.hard) {
  for(int i=0;i<points.Length;i++){var tangent=Flat(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]);var side=Vector3.Cross(Vector3.up,tangent);verts.Add(points[i]-side*walkWidth/2);verts.Add(points[i]+side*walkWidth/2);verts.Add(points[i]-side*walkWidth/2-Vector3.up*.7f);verts.Add(points[i]+side*walkWidth/2-Vector3.up*.7f);}
  for(int i=0;i<points.Length-1;i++){if(path.walkJumpStarts!=null&&path.walkJumpStarts.Contains(i))continue;int k=i*4;triangles.AddRange(new[]{k,k+4,k+1,k+1,k+4,k+5,k+2,k+3,k+6,k+3,k+7,k+6,k,k+2,k+4,k+2,k+6,k+4,k+1,k+5,k+3,k+3,k+5,k+7});if(i==0||(path.walkJumpStarts!=null&&path.walkJumpStarts.Contains(i-1)))triangles.AddRange(new[]{k,k+1,k+2,k+1,k+3,k+2});if(i==points.Length-2||(path.walkJumpStarts!=null&&path.walkJumpStarts.Contains(i+1)))triangles.AddRange(new[]{k+4,k+6,k+5,k+5,k+6,k+7});}
  var mesh=new Mesh{name=path.id+"_ContinuousLedge"};mesh.SetVertices(verts);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
  string mp=Root+"/Meshes/"+path.id+".asset";var oldMesh=AssetDatabase.LoadAssetAtPath<Mesh>(mp);if(oldMesh){EditorUtility.CopySerialized(mesh,oldMesh);UnityEngine.Object.DestroyImmediate(mesh);mesh=oldMesh;EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);}else AssetDatabase.CreateAsset(mesh,mp);
  var ribbon=Group("Continuous_Roof_Ledge_Bridge",parent);ribbon.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;ribbon.gameObject.AddComponent<MeshRenderer>().sharedMaterial=color;ribbon.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
  }
  if(!path.hard&&!path.recovery){
   foreach(float t in path.stage==4?new[]{.12f,.36f,.61f}:new[]{.235f,.485f,.735f}){
    int k=Mathf.Clamp(Mathf.RoundToInt(t*(points.Length-1)),1,points.Length-2);var p=points[k];
    var shafts=new[]{new Vector2(-172,-230),new Vector2(88,60),new Vector2(-12,230)};if(shafts.Any(s=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(s.x*def.playableWidth/900,s.y*def.playableDepth/900))<30))continue;
    var f=Flat(points[k+1]-points[k-1]);var side=Vector3.Cross(Vector3.up,f);var q=Quaternion.LookRotation(f);float depth=path.stage==1?Mathf.Max(.5f,p.y-3):path.stage==4?14:32;
    var top=p-Vector3.up*3;
    bool obstructs=paths.Where(other=>other!=path).SelectMany(other=>other.walk.Concat(other.jumps)).Any(point=>{var local=Quaternion.Inverse(q)*(point-top);return Mathf.Abs(local.x)<18&&Mathf.Abs(local.z)<11&&local.y>-depth-2&&local.y<2.5f;});if(obstructs)continue;
    Box(path.stage==1?"Cake_House_Mass":path.stage==4?"Floating_Cake_Island":"Mountain_Cliff_Mass",parent,top,new Vector3(path.stage==4?23:30,depth,16),body,true,q);
    // A visible side ramp prevents becoming trapped on the catch roof below the main ledge.
    var r0=top+side*11;var r1=p+side*1.2f;var rd=r1-r0;Box("Roof_Return_Ramp",parent,(r0+r1)/2,new Vector3(2.4f,.5f,rd.magnitude+.1f),color,true,Quaternion.LookRotation(rd));
    var rng=new System.Random(def.seed+path.stage*101+path.fork*17+k);int strips=Mathf.RoundToInt(def.decorationDensity*8);for(int d=0;d<strips;d++){float layer=(d+1f)/(strips+1);Box("Cream_Section_Identifier",parent,top-Vector3.up*depth*layer,new Vector3(path.stage==4?23.1f:30.1f,.2f+(float)rng.NextDouble()*.25f,16.1f),cream,false,q);}
   }
  }
  var firstDirection=Flat(path.jumps[1]-path.jumps[0]);var firstRotation=Quaternion.LookRotation(firstDirection);
  Box("Branch_Direction_Marker",parent,path.jumps[0]+firstDirection*.65f+Vector3.up*.02f,new Vector3(.18f,.015f,1),color,false,firstRotation);
  for(int i=1;i<path.jumps.Length-1;i++){
   var p=path.jumps[i];var dir=Flat(path.jumps[Mathf.Min(i+1,path.jumps.Length-1)]-path.jumps[Mathf.Max(0,i-1)]);var q=Quaternion.LookRotation(dir);float w=path.widths[i];GameObject foot;
   if(path.stage==4){foot=Disc("Macaron_Island_"+i,parent,p,w,1.1f,body);Disc("CreamLayer",parent,p-Vector3.up*.28f,w,.25f,cream,false);}
   else if(path.stage==2&&i%3==1){foot=Disc("Cookie_Crag_"+i,parent,p,w,.8f,body);}
   else{float across=w*(path.stage==2?1.6f:path.stage==5?1.4f:1);foot=Box((path.stage==1?"Roof_Awning_":path.stage==6?"Castle_WindowLedge_":"Chocolate_CakeShelf_")+i,parent,p,new Vector3(across,Mathf.Min(12,3+path.stage),w),body,true,q);}
   // Thin, non-colliding identifier inset avoids changing the landing shape.
   if(path.stage==4||(path.stage==2&&i%3==1))Disc("LandingInset",parent,p+Vector3.up*.008f,w*.65f,.008f,color,false);else Box("LandingInset",parent,p+Vector3.up*.006f,new Vector3(w*.7f,.008f,w*.65f),color,false,q);
  }
 }
 static GrayboxPath MakePath(int stage,int fork,Vector3 a,Vector3 b,int count,bool risk,float ground,bool recovery=false){
  float size=risk?def.hardWidth:def.safeWidth,gap=risk?def.hardGap:def.safeGap;
  int n=risk?Mathf.Max(5,Mathf.CeilToInt(count*def.hardJumpRatio)):count;float rise=Mathf.Min(def.jumpRise*count,Mathf.Max(0,(b.y-a.y)*.48f));if(recovery)rise=Mathf.Clamp(b.y-a.y,-1,1);
  var direction=Flat(b-a);int riskCount=Mathf.Max(5,Mathf.CeilToInt(count*def.hardJumpRatio));float chord=(riskCount*(def.hardWidth+def.hardGap)+4-def.hardWidth)*.97f;
  if(recovery)chord=Mathf.Min(chord,Planar(a,b)*.8f,(n*(size+gap)+4-size)*.96f);var c=b-direction*chord;c.y=b.y-rise;
  var jumps=ForkJumps(c,b,n,size,gap,risk?-1:1);float desired=Mathf.Max(ground,Planar(a,b)*1.35f-Length(jumps.ToList()));
  float leadSide=(stage==4&&fork==3)||(stage==6&&fork==3)?-1:1;
  var walk=Walk(a,c,desired,leadSide);var walkGaps=new List<int>();if(stage==4&&!recovery){var expanded=new List<Vector3>();var cuts=new HashSet<int>(new[]{Mathf.RoundToInt((walk.Length-1)*.22f),Mathf.RoundToInt((walk.Length-1)*.47f),Mathf.RoundToInt((walk.Length-1)*.72f)});for(int i=0;i<walk.Length-1;i++){expanded.Add(walk[i]);if(cuts.Contains(i)){float length=Planar(walk[i],walk[i+1]);float fraction=Mathf.Min(.4f,(risk?1.15f:1.0f)/length/2);expanded.Add(Vector3.Lerp(walk[i],walk[i+1],.5f-fraction));walkGaps.Add(expanded.Count-1);expanded.Add(Vector3.Lerp(walk[i],walk[i+1],.5f+fraction));}}expanded.Add(walk[walk.Length-1]);walk=expanded.ToArray();}
  if(risk&&!recovery){var common=paths.Last(x=>x.stage==stage&&x.fork==fork&&!x.hard&&!x.recovery);walk=common.walk;walkGaps=common.walkJumpStarts.ToList();}
  var widths=Enumerable.Repeat(size,n+1).ToArray();widths[0]=4;widths[n]=4;Junction(c,stage);
  var path=new GrayboxPath{id=recovery?"Recovery_To_S"+stage:"S"+stage+"_Fork"+fork+"_"+(risk?"RISK":"SAFE"),stage=stage,fork=fork,hard=risk,recovery=recovery,walk=walk,walkJumpStarts=walkGaps.ToArray(),jumps=jumps,widths=widths};
  GrayboxMantleHeights.Profile(path,def);paths.Add(path);
  if(!recovery)Label(labels,a+Vector3.up*(risk?6:9),path.id,.65f);return path;
 }
 static void Ref(UnityEngine.Object target,string field,UnityEngine.Object value){var so=new SerializedObject(target);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
 [MenuItem("Tools/Girls Fall/Candy Kingdom Graybox/1 - Build Six Stages")]
 public static void Build(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play mode before generating");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Save the current scenes before generating");
  foreach(var dir in new[]{"Data","Materials","Scenes","Prefabs","Meshes"})Directory.CreateDirectory(Root+"/"+dir);AssetDatabase.Refresh();
  def=AssetDatabase.LoadAssetAtPath<CandyAreaDefinition>(DefinitionPath);if(!def){def=ScriptableObject.CreateInstance<CandyAreaDefinition>();AssetDatabase.CreateAsset(def,DefinitionPath);}
  if(def.stages==null||def.stages.Length!=6||def.stages.Any(s=>s.nodes==null||s.nodes.Length!=4))throw new Exception("Exactly six stages with four nodes each are required");
  if(def.groundWidth<def.playableWidth+80||def.groundDepth<def.playableDepth+80)throw new Exception("Keep at least 40m of ground outside each edge of the gameplay range");
  mats=new Dictionary<string,Material>();safe=Mat("SafeRoute",new Color(.48f,.8f,.9f));hard=Mat("RiskRoute",new Color(1,.59f,.32f));cream=Mat("Cream",new Color(1,.94f,.84f));choco=Mat("Chocolate",new Color(.3f,.16f,.1f));for(int i=0;i<6;i++)mats["Stage"+(i+1)]=Mat("Stage"+(i+1),def.stages[i].color);
  var previous=SceneManager.GetActiveScene();if(File.Exists(ScenePath)){Directory.CreateDirectory("Backups/CandyKingdomGraybox");File.Copy(ScenePath,"Backups/CandyKingdomGraybox/BeforeRebuild_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".unity");}
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);var world=new GameObject("CandyKingdom_Area01_Graybox");var ground=Group("LowestCandyGround_Continuous",world.transform);Surface(ground.gameObject,1);
  float tileX=def.groundWidth/3,tileZ=def.groundDepth/3;for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)Box("CookieGround_"+x+"_"+z,ground,new Vector3(x*tileX,0,z*tileZ),new Vector3(tileX+.12f,12,tileZ+.12f),cream);
  var boundary=Group("Visible_Chocolate_OuterCliffs",ground);Box("WestCliff",boundary,new Vector3(-def.groundWidth/2+3,20,0),new Vector3(8,32,def.groundDepth),choco);Box("EastCliff",boundary,new Vector3(def.groundWidth/2-3,20,0),new Vector3(8,32,def.groundDepth),choco);Box("SouthCliff",boundary,new Vector3(0,20,-def.groundDepth/2+3),new Vector3(def.groundWidth,32,8),choco);Box("NorthCliff",boundary,new Vector3(0,20,def.groundDepth/2-3),new Vector3(def.groundWidth,32,8),choco);
  stages=new Transform[6];for(int i=0;i<6;i++){stages[i]=Group("Stage_"+(i+1)+"_"+def.stages[i].stageName,world.transform);Surface(stages[i].gameObject,i+1);}
  labels=Group("EditorOnlyLabels",world.transform);labels.gameObject.tag="EditorOnly";labels.gameObject.SetActive(def.showLabels);
  paths=new List<GrayboxPath>();nodes=new Dictionary<string,GameObject>();var entries=new Vector3[7];float sum=def.stages.Sum(s=>s.heightGain),height=0;
  for(int s=0;s<6;s++){
   var cfg=def.stages[s];float gain=cfg.heightGain/sum*def.mapHeight;entries[s]=Node(s,0,height);
   for(int f=0;f<3;f++){Vector3 a=f==0?entries[s]:Node(s,f,height+gain*f/3);Vector3 b=Node(s,f+1,height+gain*(f+1)/3);
    if(s>0&&f==0)a=Node(s-1,3,height);
    if(f==0)entries[s]=a;Junction(a,s+1);Junction(b,f==2?Mathf.Min(6,s+2):s+1);
    int count=cfg.safeJumps/3+(f<cfg.safeJumps%3?1:0);MakePath(s+1,f+1,a,b,count,false,cfg.groundDistance/3);MakePath(s+1,f+1,a,b,count,true,cfg.groundDistance/3);
   }height+=gain;
   Label(labels,Node(s,1,height-gain*.65f)+Vector3.up*22,"STAGE "+(s+1)+" / "+cfg.targetMinutes+" min target",2);
  }
  entries[6]=Node(5,3,def.mapHeight);
  // Physical catch terraces and access back into lower stages; no stage-boundary floors.
  var receivers=new[]{new Vector3(-172,35,-230),new Vector3(88,180,60),new Vector3(-12,365,230)};
  var destStages=new[]{1,3,5};var departures=new[]{new Vector3(-172,252,-230),new Vector3(88,338,60),new Vector3(-12,402,230)};
  for(int i=0;i<3;i++){
   var p=receivers[i];p.x*=def.playableWidth/900;p.z*=def.playableDepth/900;p.y*=def.mapHeight/480;receivers[i]=p;
   var g=Disc("FallReceiver_S"+destStages[i],stages[destStages[i]-1],p,16,6,mats["Stage"+destStages[i]]);Surface(g,destStages[i]);
   Vector3 merge=i==0?Node(0,2,def.stages[0].heightGain/sum*def.mapHeight*2/3):i==1?paths.First(q=>q.stage==3&&q.fork==2&&!q.hard).walk[paths.First(q=>q.stage==3&&q.fork==2&&!q.hard).walk.Length/2]:paths.First(q=>q.stage==5&&q.fork==3&&!q.hard).walk[paths.First(q=>q.stage==5&&q.fork==3&&!q.hard).walk.Length/2];
   Junction(merge,destStages[i]);MakePath(destStages[i],0,p,merge,3,false,Planar(p,merge)*1.08f,true);
   departures[i]=new Vector3(departures[i].x*def.playableWidth/900,departures[i].y*def.mapHeight/480,departures[i].z*def.playableDepth/900);
   Label(labels,p+Vector3.up*10,"FALL "+(i==0?"4 > 1":i==1?"5 > 3":"6 > 5"),1);
  }
  foreach(var generatedPath in paths)Geometry(generatedPath,def.safeWalkWidth);
  Physics.SyncTransforms();
  for(int i=0;i<departures.Length;i++){bool found=false;foreach(float dx in new[]{0f,-3f,3f,-6f,6f}){foreach(float dz in new[]{0f,-3f,3f,-6f,6f}){if(dx*dx+dz*dz>45)continue;var candidate=departures[i]+new Vector3(dx,0,dz);RaycastHit hit;if(Physics.CapsuleCast(candidate+Vector3.up*.3f,candidate+Vector3.up*1.8f,.4f,Vector3.down,out hit,def.mapHeight+20,~0,QueryTriggerInteraction.Ignore)&&hit.collider.name=="FallReceiver_S"+destStages[i]){departures[i]=candidate;found=true;break;}}if(found)break;}if(!found)Debug.LogWarning("No clear fall shaft "+i);}
  var layout=AssetDatabase.LoadAssetAtPath<CandyAreaLayout>(LayoutPath);if(!layout){layout=ScriptableObject.CreateInstance<CandyAreaLayout>();AssetDatabase.CreateAsset(layout,LayoutPath);}layout.definition=def;layout.paths=paths.ToArray();layout.stageEntries=entries;layout.spawn=entries[0]+Vector3.up*.13f;layout.goal=entries[6]+Vector3.up*.13f;layout.fallDepartures=departures;layout.fallStages=destStages;EditorUtility.SetDirty(layout);AssetDatabase.SaveAssetIfDirty(layout);
  string playerPath=Root+"/Prefabs/GrayboxPlayer.prefab";if(!AssetDatabase.LoadAssetAtPath<GameObject>(playerPath))AssetDatabase.CopyAsset("Assets/GirlsFall/Stages/CandyDreamWorld/Routes/Prefabs/RouteTestPlayer.prefab",playerPath);
  var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(playerPath));player.name="model_chara";player.transform.SetPositionAndRotation(layout.spawn,Quaternion.identity);
  var start=Group("StartPoint",world.transform);start.position=layout.spawn;
  var cameraGo=new GameObject("Main Camera");cameraGo.tag="MainCamera";var camera=cameraGo.AddComponent<Camera>();camera.fieldOfView=60;camera.nearClipPlane=.08f;camera.farClipPlane=def.farClip;cameraGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();var orbit=cameraGo.AddComponent<ThirdPersonOrbitCamera>();Ref(orbit,"target",player.transform);Ref(player.GetComponent<PrototypePlayerMotor>(),"movementCamera",camera.transform);
  var respawn=player.GetComponent<StageRespawn>();Ref(respawn,"startPoint",start);Ref(respawn,"orbitCamera",orbit);
  var goalNode=Group("Area1_Goal",world.transform);goalNode.position=layout.goal;var goal=goalNode.gameObject.AddComponent<PrototypeGoal>();Ref(goal,"player",player.transform);var goalSO=new SerializedObject(goal);goalSO.FindProperty("halfExtents").vector3Value=new Vector3(1.6f,2,1.6f);goalSO.ApplyModifiedPropertiesWithoutUndo();
  var crown=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/Stages/CandyCliff/Prefabs/SugarCastle.prefab"),stages[5]);crown.name="Castle_Goal_Landmark_VisualOnly";crown.transform.position=entries[6]+new Vector3(0,0,14);crown.transform.localScale=Vector3.one*2;foreach(var collider in crown.GetComponentsInChildren<Collider>())collider.enabled=false;
  var preview=world.AddComponent<CandyAreaPreview>();preview.motor=player.GetComponent<PrototypePlayerMotor>();preview.layout=layout;preview.goal=goal;preview.editorLabels=labels.gameObject;
  var lightGo=new GameObject("Directional Light");var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.color=new Color(1,.94f,.87f);light.transform.rotation=Quaternion.Euler(35,145,0);light.shadows=LightShadows.Soft;
  RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/Stages/CandyDreamWorld/Materials/BlockoutSky.mat");RenderSettings.sun=light;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.8f,.85f,.94f);RenderSettings.ambientEquatorColor=new Color(.72f,.64f,.7f);RenderSettings.ambientGroundColor=new Color(.48f,.4f,.38f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0002f;RenderSettings.fogColor=new Color(.94f,.85f,.91f);
  CandyAreaFinishing.Apply(world.transform);
  var facing=Flat(paths.First(x=>!x.hard&&!x.recovery).walk[1]-layout.spawn);var initialCamera=new SerializedObject(orbit);initialCamera.FindProperty("yaw").floatValue=Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg;initialCamera.ApplyModifiedPropertiesWithoutUndo();
  camera.transform.position=layout.spawn-facing*3+Vector3.up*1.5f;camera.transform.LookAt(layout.spawn+Vector3.up*1.2f);
  EditorUtility.SetDirty(def);AssetDatabase.SaveAssetIfDirty(def);
  for(int i=SceneManager.sceneCount-1;i>=0;i--){var other=SceneManager.GetSceneAt(i);if(other!=scene)EditorSceneManager.CloseScene(other,true);}
  if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Could not save the graybox scene");Selection.activeObject=def;
 }
 public static void Capture(string name,Vector3 position,Vector3 target,bool overhead=false,bool showLabels=false){
  var scene=SceneManager.GetActiveScene();if(scene.path!=ScenePath)throw new Exception("Open the graybox scene");var cam=Camera.main;var pos=cam.transform.position;var rot=cam.transform.rotation;var fov=cam.fieldOfView;var orth=cam.orthographic;var size=cam.orthographicSize;var rt=new RenderTexture(1800,1200,24);var tex=new Texture2D(1800,1200,TextureFormat.RGB24,false);var old=cam.targetTexture;var active=RenderTexture.active;var texts=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TextMesh>(true)).ToArray();var states=texts.Select(t=>t.GetComponent<Renderer>().enabled).ToArray();var rotations=texts.Select(t=>t.transform.rotation).ToArray();
  try{cam.transform.position=position;if(overhead)cam.transform.rotation=Quaternion.Euler(90,0,0);else cam.transform.LookAt(target);cam.fieldOfView=48;cam.orthographic=overhead;cam.orthographicSize=550;foreach(var t in texts){t.GetComponent<Renderer>().enabled=showLabels;t.transform.rotation=Quaternion.LookRotation(t.transform.position-cam.transform.position,cam.transform.up);}cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1800,1200),0,0);tex.Apply();Directory.CreateDirectory("Library/CandyKingdomGraybox");File.WriteAllBytes("Library/CandyKingdomGraybox/"+name+".png",tex.EncodeToPNG());}
  finally{for(int i=0;i<texts.Length;i++){texts[i].GetComponent<Renderer>().enabled=states[i];texts[i].transform.rotation=rotations[i];}cam.transform.position=pos;cam.transform.rotation=rot;cam.fieldOfView=fov;cam.orthographic=orth;cam.orthographicSize=size;cam.targetTexture=old;RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(tex);UnityEngine.Object.DestroyImmediate(rt);}
 }
}
}
