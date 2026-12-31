using UnityEngine;using OnlyUpPrototype;
namespace GirlsFall.ParallelCourses {
public sealed class ParallelCourseGuide:MonoBehaviour {
 [Tooltip("A〜Dの独立経路の生成記録です。")] public ParallelCourseLayout layout;
 [Tooltip("案内する対象のプレイヤーです。")] public PrototypePlayerMotor player;
 [Tooltip("日本語案内の既存フォントです。")] public Font font;
 [Tooltip("カメラ側へ向ける専用ステージ名と入口の看板です。地形やColliderには影響しません。")] public Transform[] signs;
 GUIStyle style;
 void LateUpdate(){var cam=Camera.main;if(!cam||signs==null)return;foreach(var t in signs){var d=t.position-cam.transform.position;d.y=0;if(d.sqrMagnitude>.1f)t.rotation=Quaternion.LookRotation(d);}}
 void OnGUI(){if(!player||!layout)return;if(style==null){style=new GUIStyle(GUI.skin.label){font=font,fontSize=16,wordWrap=true};style.normal.textColor=Color.white;}string text="独立した序盤ルート / B→ステージ4、C→ステージ5、D→ステージ3で合流";if(player.transform.position.y<3){IndependentRoute best=null;float d=float.MaxValue;foreach(var r in layout.routes){float h=Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(r.start.x,r.start.z));if(h<d){d=h;best=r;}}if(best!=null)text="近くの入口："+best.letter+" "+best.title+"（約"+Mathf.CeilToInt(d)+"m・直線距離）";}GUI.Box(new Rect(16,Screen.height-80,Mathf.Min(700,Screen.width-32),64),GUIContent.none);GUI.Label(new Rect(28,Screen.height-72,Mathf.Min(670,Screen.width-56),48),text,style);}
}
}
