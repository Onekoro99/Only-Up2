#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.MapLayout.Editor
{
    // 改修前後の俯瞰図・真上図・着地結果図を書き出す。シーンは保存せずに開き直す。
    public static class S5S6Shots
    {
        public static string Draw()
        {
if(Application.isPlaying)return "playing";var cur=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(cur.isDirty)return "dirty "+cur.path;string dir="Captures/S5S6_Layout_Result/";var paths=new[]{"Assets/GirlsFall/S4_RotatingCakes/Scenes/CandyKingdom_S4_RotatingCakes_Test.unity","Assets/GirlsFall/S5S6_Layout/Scenes/CandyKingdom_S5S6_Layout_Test.unity"};var nm=new[]{"改修前","改修後"};
System.Func<string,int> grp=p=>{if(p.Contains("LowestCandyGround")||p.Contains("SolidDecoration")||p.Contains("ART_")||p.Contains("Exclusions"))return 0;if(p.Contains("Castle_Courtyard")||p.Contains("Stage_6")||p.Contains("Area1_Goal"))return 6;if(p.Contains("Stage_5"))return 5;if(p.Contains("Stage_4"))return 4;if(p.Contains("Stage_3"))return 3;if(p.Contains("Stage_2")||p.StartsWith("Marsh"))return 2;if(p.StartsWith("S4_"))return 4;if(p.StartsWith("S3_"))return 3;if(p.Contains("Stage_1")||p.StartsWith("S1_")||p.StartsWith("Sweets")||p.StartsWith("Mystery")||p.StartsWith("CandyKingdom_Recovery"))return 1;return 0;};
var col=new[]{Color.gray,new Color(.95f,.55f,.62f),new Color(.85f,.55f,.2f),new Color(.86f,.27f,.27f),new Color(.1f,.62f,.42f),new Color(.25f,.50f,.95f),new Color(.62f,.33f,.85f)};var dark=new Color(.12f,.05f,.18f);
System.Func<string,Vector3> V=s=>{var q=s.Trim('(',')').Split(',').Select(x=>float.Parse(x)).ToArray();return new Vector3(q[0],q[1],q[2]);};
for(int k=0;k<2;k++){UnityEditor.SceneManagement.EditorSceneManager.OpenScene(paths[k]);var font=Font.CreateDynamicFontFromOSFont("Meiryo",80);var world=GameObject.Find("CandyKingdom_Area01_Graybox").transform;
var mats=col.Select(c=>{var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.SetColor("_BaseColor",Color.Lerp(c,Color.white,.25f));m.SetFloat("_Smoothness",.05f);return m;}).ToArray();
foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){string pa=r.name;for(var q=r.transform.parent;q;q=q.parent)pa=q.name+"/"+pa;int gi=grp(pa);if(gi==0||!(r is MeshRenderer)){r.enabled=false;continue;}r.sharedMaterials=r.sharedMaterials.Select(x=>mats[gi]).ToArray();}
RenderSettings.fog=false;var cg=new GameObject("PlanCam"){hideFlags=HideFlags.HideAndDontSave};var cam=cg.AddComponent<Camera>();cam.CopyFrom(Camera.main);cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.985f,.975f,.99f);cam.nearClipPlane=1;cam.farClipPlane=3000;cam.cullingMask=~0;
var lm=new Material(Shader.Find("Hidden/Internal-Colored"));lm.SetInt("_ZTest",8);lm.SetInt("_ZWrite",0);lm.renderQueue=2990;var root=new GameObject("PlanNotes"){hideFlags=HideFlags.HideAndDontSave};float U=1;
System.Action<Vector3[],Color,float,int> line=(a,c,w,o)=>{var g=new GameObject("l");g.transform.SetParent(root.transform);var r=g.AddComponent<LineRenderer>();r.sharedMaterial=lm;r.sortingOrder=o;r.startColor=r.endColor=c;r.widthMultiplier=w*U;r.numCornerVertices=2;r.numCapVertices=6;r.positionCount=a.Length;r.SetPositions(a);};
System.Action<string,Vector3,float,Color> text=(s,p,size,c)=>{var g=new GameObject("t");g.transform.SetParent(root.transform);p-=cam.transform.forward*50;g.transform.SetPositionAndRotation(p,cam.transform.rotation);var t=g.AddComponent<TextMesh>();t.font=font;t.fontSize=80;t.characterSize=size*U*.13f;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=c;t.text=s;var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=font.material;r.sortingOrder=20;for(int i=0;i<8;i++){var o=UnityEngine.Object.Instantiate(g,root.transform);o.transform.position=p+cam.transform.rotation*(Quaternion.Euler(0,0,i*45)*Vector3.right*size*U*.1f)+cam.transform.forward*.1f;o.GetComponent<TextMesh>().color=Color.white;o.GetComponent<MeshRenderer>().sortingOrder=19;}};
System.Action<string,int,int> snap=(n,w,h)=>{GirlsFall.RotatingCakes.Editor.S4CakeShots.Render(cam,dir+n+".png",w,h);foreach(var t in root.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);};
System.Action<Vector3,Vector3,float> look=(ce,f,size)=>{cam.transform.rotation=Quaternion.LookRotation(f,Mathf.Abs(f.y)>.99f?Vector3.forward:Vector3.up);cam.transform.position=ce-f.normalized*1400;cam.orthographicSize=size;U=size/100;};
System.Action<bool> routes=top=>{for(int si=0;si<6;si++){var l=world.Find((si<3?"Stage_5_天空のケーキ山脈":"Stage_6_天空のお菓子城")+"/S"+(si/3+5)+"_Fork"+(si%3+1)+"_SAFE/Continuous_Roof_Ledge_Bridge");var v=l.GetComponent<MeshFilter>().sharedMesh.vertices;var pts=new System.Collections.Generic.List<Vector3>();for(int i=0;i+3<v.Length;i+=4)pts.Add(l.TransformPoint((v[i]+v[i+1])/2));line(pts.ToArray(),col[si<3?5:6],top?1.1f:.8f,5);var mp=pts[pts.Count/2];text("S"+(si/3+5)+"-"+(si%3+1)+"  "+mp.y.ToString("F0")+"m",mp+(top?new Vector3(0,0,14):Vector3.up*14),2.6f,col[si<3?5:6]);}};
var goal=world.Find("Area1_Goal").position;Vector3 mid=k==0?new Vector3(20,200,130):new Vector3(-30,200,-110);
look(k==0?new Vector3(20,270,130):new Vector3(-30,290,-110),new Vector3(-.55f,-.55f,.75f),345);routes(false);text("ゴール 480m",goal+Vector3.up*30,3,dark);text(nm[k]+"  立体俯瞰図（実際のシーン）",cam.transform.position+cam.transform.forward*1200+cam.transform.up*305+cam.transform.right*330,4,dark);text("赤 S3 / 緑 S4 / 青 S5 / 紫 S6 / 橙 S2 / 桃 S1",cam.transform.position+cam.transform.forward*1200-cam.transform.up*310,3,dark);snap("俯瞰図_"+nm[k],1800,1100);
look(mid,Vector3.down,340);routes(true);text("ゴール 480m",goal+new Vector3(0,0,-20),3,dark);text("S5開始 305m",new Vector3(90,305,-15)+new Vector3(45,0,14),2.6f,dark);text(nm[k]+"  真上図（同じ縮尺・上が北）",new Vector3(mid.x,0,mid.z+318),4,dark);line(new[]{new Vector3(mid.x+330,600,mid.z-310),new Vector3(mid.x+430,600,mid.z-310)},dark,.8f,9);text("100m",new Vector3(mid.x+380,600,mid.z-296),2.6f,dark);snap("真上図_"+nm[k],1700,1200);
look(mid,Vector3.down,340);var seen=new System.Collections.Generic.Dictionary<string,string[]>();var skip=new System.Collections.Generic.HashSet<string>();foreach(var row in System.IO.File.ReadAllLines(dir+"falls_"+nm[k]+".tsv")){var q=row.Split('\t');string id=q[0]+"/"+q[1]+"/"+q[2];if(q[3]=="0"&&q[8]!="-"&&V(q[7]).y-V(q[8]).y<8)skip.Add(id);if(q[3]!="3")continue;bool good=q[8]!="-"&&q[5].StartsWith("S")&&!q[6].StartsWith("Cream_Section");if(!seen.ContainsKey(id)||good)seen[id]=q;}
int land=0,all=0;foreach(var kv in seen){if(skip.Contains(kv.Key))continue;var q=kv.Value;all++;bool good=q[8]!="-"&&q[5].StartsWith("S")&&!q[6].StartsWith("Cream_Section");var p=V(q[7]);p.y=600;if(good){land++;line(new[]{p,p+Vector3.right*.1f},Color.white,2.3f,10);line(new[]{p,p+Vector3.right*.1f},col[int.Parse(q[5].Substring(1,1))],1.7f,11);}else line(new[]{p,p+Vector3.right*.1f},dark,.75f,9);}
text(nm[k]+"  候補を狙って落ちた結果（出発点ごと）",new Vector3(mid.x,0,mid.z+318),4,dark);text("大きい丸＝下の足場に着地（色は着地先：赤S3 緑S4 青S5 橙S2 紫S6）　小さい黒点＝地上まで落下\n着地 "+land+" / "+all+"か所",new Vector3(mid.x,0,mid.z-300),2.8f,dark);snap("着地結果_"+nm[k],1700,1200);
UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(cg);}
UnityEditor.SceneManagement.EditorSceneManager.OpenScene(paths[1]);return "ok dirty="+UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
        }
    }
}
#endif
