
using UnityEngine;using OnlyUpPrototype;
namespace GirlsFall.DreamWorldRoutes {
public sealed class DreamWorldRouteHUD:MonoBehaviour {
 [SerializeField,Tooltip("現在の高さと接地状態を表示するプレイヤーです。この参照は移動性能を変更しません。")] private PrototypePlayerMotor player;
 [SerializeField,Tooltip("城前の到達判定です。到達後に画面へGOAL REACHEDと表示します。既存の進行データには保存しません。")] private PrototypeGoal goal;
 [SerializeField,Tooltip("制作時の地形名をまとめたオブジェクトです。Play開始時に非表示にしてプレイ画面を見やすくします。")] private GameObject editorLabels;
 private GUIStyle title,body;
 private void Start(){if(editorLabels)editorLabels.SetActive(false);}
 private void OnGUI(){
  if(!player)return;
  if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(1,.78f,.86f);body=new GUIStyle(GUI.skin.label){fontSize=14};body.normal.textColor=Color.white;}
  GUI.Box(new Rect(16,16,420,128),GUIContent.none);GUI.Label(new Rect(30,23,390,28),"GIRLS FALL / MOUNTAIN ROUTE",title);
  GUI.Label(new Rect(30,54,390,22),"WASD Move | Space Jump | Mouse Look",body);GUI.Label(new Rect(30,77,390,22),"Wheel Zoom | Esc Cursor | Click to recapture",body);
  GUI.Label(new Rect(30,100,390,22),"Height "+player.transform.position.y.ToString("F1")+"m  |  Route preview (no autosave)",body);
  if(goal&&goal.IsReached){GUI.Box(new Rect(Screen.width/2f-180,26,360,55),GUIContent.none);GUI.Label(new Rect(Screen.width/2f-155,37,320,35),"CASTLE REACHED!",title);}
 }
}
}
