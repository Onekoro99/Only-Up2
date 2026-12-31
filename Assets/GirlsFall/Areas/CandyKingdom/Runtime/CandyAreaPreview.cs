
using UnityEngine;using OnlyUpPrototype;
namespace GirlsFall.CandyAreaGraybox {
public sealed class CandyAreaPreview:MonoBehaviour {
 [Tooltip("既存の操作スクリプトを持つ検証用プレイヤーです。移動性能を変更する処理は行いません。")] public PrototypePlayerMotor motor;
 [Tooltip("6ステージの生成結果です。名称・目標時間・開始点の参照に使います。")] public CandyAreaLayout layout;
 [Tooltip("既存のゴール判定です。エリア1の終点だけに配置します。")] public PrototypeGoal goal;
 [Tooltip("制作ラベルをまとめたオブジェクトです。Play開始時に隠して画面を見やすくします。")] public GameObject editorLabels;
 public int CurrentStage{get;private set;}=1;public int HighestStage{get;private set;}=1;public float Elapsed{get;private set;}
 private GUIStyle title,body;private RaycastHit[] hits=new RaycastHit[24];
 void Start(){if(editorLabels)editorLabels.SetActive(false);}
 void Update(){Elapsed+=Time.deltaTime;Sample();}
 public void Sample(){
  if(!motor||!motor.IsGrounded)return;
  int count=Physics.RaycastNonAlloc(motor.transform.position+Vector3.up*.3f,Vector3.down,hits,1f,~0,QueryTriggerInteraction.Ignore);float distance=float.MaxValue;int stage=1;
  for(int i=0;i<count;i++){var c=hits[i].collider;if(c.transform==motor.transform||c.transform.IsChildOf(motor.transform))continue;if(hits[i].distance>=distance)continue;distance=hits[i].distance;var tag=c.GetComponentInParent<GrayboxStageSurface>();stage=tag?tag.stage:1;}
  if(distance<float.MaxValue){CurrentStage=stage;HighestStage=Mathf.Max(HighestStage,stage);}
 }
 void OnGUI(){
  if(!motor||!layout)return;if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(1,.8f,.88f);body=new GUIStyle(GUI.skin.label){fontSize=14};body.normal.textColor=Color.white;}
  GUI.Box(new Rect(16,16,475,160),GUIContent.none);GUI.Label(new Rect(30,23,445,26),"GIRLS FALL / CANDY KINGDOM GRAYBOX",title);
  GUI.Label(new Rect(30,53,445,23),"WASD Move | Space Jump | Mouse Look | Wheel Zoom",body);GUI.Label(new Rect(30,77,445,23),"Esc Cursor | Click to recapture | BLUE Safe / ORANGE Risk",body);
  GUI.Label(new Rect(30,101,445,23),"Stage "+CurrentStage+" / 6   Highest "+HighestStage+"   Height "+motor.transform.position.y.ToString("F1")+"m",body);
  GUI.Label(new Rect(30,125,445,23),"Elapsed "+Mathf.FloorToInt(Elapsed/60)+":"+(Elapsed%60).ToString("00")+"   Preview only - progress is NOT saved",body);
  if(goal&&goal.IsReached){GUI.Box(new Rect(Screen.width/2f-170,25,340,60),GUIContent.none);GUI.Label(new Rect(Screen.width/2f-150,39,310,30),"AREA 1 COMPLETE!",title);}
 }
}
}
