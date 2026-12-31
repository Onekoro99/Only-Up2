using System;using UnityEngine;using OnlyUpPrototype;
namespace GirlsFall.CandyAreaGraybox {
[DefaultExecutionOrder(30),DisallowMultipleComponent,RequireComponent(typeof(PrototypePlayerMotor),typeof(FallTracker))]
public sealed class GroundAutoReturn:MonoBehaviour {
 [Header("地上への落下後の自動復帰")]
 [Tooltip("有効なら指定した地面への着地後だけ自動復帰を判定します。歩いて遠くへ移動しただけでは発動しません。無効にすると待機中の復帰も取り消します。")]
 public bool EnableAutoReturn=true;
 [Min(0),Tooltip("スタートからの水平距離（m）がこの値以上の着地を対象にします。高さは含めません。大きいほど遠い場所だけ対象になります。初期値100mです。")]
 public float ReturnDistance=100;
 [Min(0),Tooltip("対象の地面に着地し、通知を表示してから復帰するまでの秒数です。大きいほど待ち時間が長くなります。範囲を離れる、ジャンプするなどで待機は取り消されます。初期値2秒です。")]
 public float ReturnDelay=2;
 [Min(0),Tooltip("復帰後に次の判定を待つ秒数です。大きいほど連続復帰を長く防ぎます。初期値3秒です。")]
 public float ReturnCooldown=3;
 [Tooltip("既存の安全なスタート地点です。このTransformの位置と向きへ戻ります。未設定なら復帰しません。")]
 public Transform ReturnSpawnPoint;
 [Tooltip("復帰を許す下層の地面Colliderだけを登録します。範囲内にいるだけでなく、実際の接地面がこの配列のColliderであることを確認します。高所の足場・外壁・攻略足場は登録しません。")]
 public Collider[] GroundReturnAreas=new Collider[0];
 [Tooltip("内部では復帰させない範囲のColliderです。入口や地上の再挑戦地点を囲みます。Triggerとして設定し、壁や床の当たり判定を増やさないでください。")]
 public Collider[] ExclusionAreas=new Collider[0];
 [Tooltip("有効なら選択時のSceneビューに地面、除外範囲、復帰距離、プレイヤー位置と現在の判定理由を表示します。ゲーム画面には影響しません。")]
 public bool ShowDebugGizmos=true;
 [Header("通知とデバッグ")]
 [Tooltip("復帰待機中の日本語通知に使用するフォントです。既存のIMGUI表示方式を利用し、新しいCanvasは追加しません。")]
 public Font NotificationFont;
 [Tooltip("有効なら待機開始・キャンセル・復帰・対象外理由の変化をConsoleへ記録します。同じ理由を毎フレーム連続出力しません。通常は無効にしてください。")]
 public bool LogDebugEvents;
 PrototypePlayerMotor motor;CharacterController body;FallTracker falls;ThirdPersonOrbitCamera camera;AutoSaveController saves;
 readonly RaycastHit[] supportHits=new RaycastHit[64];readonly Collider[] overlaps=new Collider[64];
 bool wasGrounded,armed,warping;float elapsed,cooldown;string lastLogged;GUIStyle notice;
 public bool IsWaiting{get;private set;}public bool IsWarping{get{return warping;}}
 public int ReturnCount{get;private set;}public string Status{get;private set;}="Play Modeで条件を確認";
 public float WaitElapsed{get{return elapsed;}}public float CooldownRemaining{get{return cooldown;}}
 public float CurrentDistance{get{return ReturnSpawnPoint?Vector2.Distance(new Vector2(transform.position.x,transform.position.z),new Vector2(ReturnSpawnPoint.position.x,ReturnSpawnPoint.position.z)):0;}}
 public event Action Returned;
 void Awake(){motor=GetComponent<PrototypePlayerMotor>();body=GetComponent<CharacterController>();falls=GetComponent<FallTracker>();saves=GetComponent<AutoSaveController>();if(Camera.main)camera=Camera.main.GetComponent<ThirdPersonOrbitCamera>();}
 void Update(){Tick(Time.deltaTime);}
 bool Own(Collider c){return c.transform==transform||c.transform.IsChildOf(transform);}
 bool IsReturnGround(Collider c){return Array.IndexOf(GroundReturnAreas,c)>=0;}
 bool InsideExclusion(Vector3 p){foreach(var c in ExclusionAreas)if(c&&c.enabled&&c.gameObject.activeInHierarchy&&(c.ClosestPoint(p)-p).sqrMagnitude<.0004f)return true;return false;}
 Vector3 Foot(Vector3 position,Quaternion rotation){return position+rotation*Vector3.Scale(body.center,transform.lossyScale)-Vector3.up*body.height*Mathf.Abs(transform.lossyScale.y)/2;}
 bool FindSupport(Vector3 foot,out Collider support,out Vector3 normal){
  support=null;normal=Vector3.up;int n=Physics.SphereCastNonAlloc(foot+Vector3.up*.5f,Mathf.Max(.02f,body.radius*Mathf.Max(Mathf.Abs(transform.lossyScale.x),Mathf.Abs(transform.lossyScale.z))*.96f),Vector3.down,supportHits,.6f,~0,QueryTriggerInteraction.Ignore);if(n==supportHits.Length)return false;
  float nearest=float.MaxValue;for(int i=0;i<n;i++){var h=supportHits[i];if(Own(h.collider)||h.distance>=nearest)continue;nearest=h.distance;support=h.collider;normal=h.normal;}
  // Prefer a gameplay surface over a coincident ground tile at the same height.
  if(support&&IsReturnGround(support))for(int i=0;i<n;i++){var h=supportHits[i];if(!Own(h.collider)&&!IsReturnGround(h.collider)&&h.distance<=nearest+.04f){support=h.collider;normal=h.normal;break;}}
  return support;
 }
 void State(string text){Status=text;if(LogDebugEvents&&text!=lastLogged){Debug.Log("[GroundAutoReturn] "+text,this);lastLogged=text;}}
 void Cancel(string reason){if(IsWaiting&&LogDebugEvents)Debug.Log("[GroundAutoReturn] ワープ待機キャンセル: "+reason,this);IsWaiting=false;elapsed=0;State(reason);}
 public void Tick(float dt){
  if(dt<=0||float.IsNaN(dt)||float.IsInfinity(dt)||Time.timeScale<=0)return;
  cooldown=Mathf.Max(0,cooldown-dt);
  bool grounded=body&&body.enabled&&motor&&motor.IsGrounded&&body.isGrounded&&motor.VerticalSpeed<=.01f;
  if(!grounded)armed=false;else if(!wasGrounded)armed=true;wasGrounded=grounded;
  string invalid=null;
  if(!EnableAutoReturn)invalid="自動復帰は無効";
  else if(warping)invalid="復帰処理中";
  else if(!motor||!motor.enabled||!body.enabled)invalid="操作停止中";
  else if(GameSession.IsTransitioning||(saves&&saves.DialoguePaused))invalid="画面遷移・会話中";
  else if(!ReturnSpawnPoint)invalid="復帰先未設定";
  else if(cooldown>0)invalid="復帰後の猶予中";
  else if(!grounded||motor.JumpHasIntent||motor.IsLedgeClimbing)invalid="空中・ジャンプ・よじ登り中";
  else if(CurrentDistance<ReturnDistance)invalid="スタート周辺";
  else if(InsideExclusion(transform.position))invalid="入口などの対象外範囲";
  else {Collider support;Vector3 normal;if(!FindSupport(Foot(transform.position,transform.rotation),out support,out normal)||!IsReturnGround(support))invalid="指定地面以外の足場";else if(Vector3.Angle(normal,Vector3.up)>body.slopeLimit)invalid="不安定な斜面";}
  if(invalid!=null){if(grounded)armed=false;Cancel(invalid);return;}
  if(!armed){Cancel("新しい着地を待機");return;}
  if(!IsWaiting){IsWaiting=true;elapsed=0;State("スタート地点へ戻ります…");if(ReturnDelay>0)return;}
  elapsed+=dt;
  if(elapsed+.0001f<ReturnDelay)return;
  PerformReturn();
 }
 bool SafeDestination(){
  Vector3 normal;Collider support;
  if(!FindSupport(Foot(ReturnSpawnPoint.position,ReturnSpawnPoint.rotation),out support,out normal)||Vector3.Angle(normal,Vector3.up)>body.slopeLimit)return false;
  float radius=body.radius*Mathf.Max(Mathf.Abs(transform.lossyScale.x),Mathf.Abs(transform.lossyScale.z));
  float half=Mathf.Max(0,body.height*Mathf.Abs(transform.lossyScale.y)/2-radius);var center=ReturnSpawnPoint.position+ReturnSpawnPoint.rotation*Vector3.Scale(body.center,transform.lossyScale);
  int n=Physics.OverlapCapsuleNonAlloc(center+Vector3.up*half,center-Vector3.up*half,radius*.95f,overlaps,~0,QueryTriggerInteraction.Ignore);if(n==overlaps.Length)return false;
  for(int i=0;i<n;i++)if(!Own(overlaps[i]))return false;return true;
 }
 void PerformReturn(){
  if(!SafeDestination()){armed=false;Cancel("復帰先の支持面・空間を確認できません");return;}
  warping=true;
  try {
   // Finalize the real landing before changing position; preserve LastReport and fall penalty.
   falls.Sample(true,motor.VerticalSpeed);
   motor.Teleport(ReturnSpawnPoint.position,ReturnSpawnPoint.rotation);
   body.Move(Vector3.down*.4f);
   // Ground adhesion avoids recording a new tiny fall immediately after returning.
   motor.RestoreRuntimeState(transform.position,ReturnSpawnPoint.rotation,Vector3.zero,-2f,true);
   falls.ResetTracking();
   var motion=GetComponent<CandyKingdom.Motion.CandyMotionDriver>();if(motion)motion.ResetTracking();
   if(camera)camera.SnapToTarget();
   cooldown=ReturnCooldown;armed=false;wasGrounded=false;IsWaiting=false;elapsed=0;ReturnCount++;
   State("スタート地点へ復帰");
   if(saves&&saves.CanSave&&!saves.SaveNow())Debug.LogWarning("地上復帰後の保存に失敗しました。既存セーブ処理の状態を確認してください。",this);
   Returned?.Invoke();
  }finally{warping=false;}
 }
 void OnDisable(){IsWaiting=false;armed=false;elapsed=0;}
 void OnGUI(){
  if(!IsWaiting)return;
  if(notice==null){notice=new GUIStyle(GUI.skin.box){fontSize=20,alignment=TextAnchor.MiddleCenter,wordWrap=true};notice.normal.textColor=Color.white;}
  notice.font=NotificationFont;
  float width=Mathf.Min(480,Screen.width-30);
  GUI.Box(new Rect((Screen.width-width)/2,Screen.height-115,width,80),"スタート地点へ戻ります…\nあと "+Mathf.Max(0,ReturnDelay-elapsed).ToString("F1")+" 秒",notice);
 }
 void OnValidate(){ReturnDistance=Mathf.Max(0,ReturnDistance);ReturnDelay=Mathf.Max(0,ReturnDelay);ReturnCooldown=Mathf.Max(0,ReturnCooldown);}
 void OnDrawGizmosSelected(){
  if(!ShowDebugGizmos)return;
  if(ReturnSpawnPoint){Gizmos.color=Color.green;Gizmos.DrawWireSphere(ReturnSpawnPoint.position,2);Gizmos.color=new Color(1,.55f,.12f);Vector3 prev=ReturnSpawnPoint.position+Vector3.right*ReturnDistance;for(int i=1;i<=96;i++){float angle=i*Mathf.PI*2/96;var p=ReturnSpawnPoint.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*ReturnDistance;Gizmos.DrawLine(prev,p);prev=p;}}
  Gizmos.color=Color.cyan;foreach(var c in GroundReturnAreas)if(c)Gizmos.DrawWireCube(c.bounds.center+Vector3.up*c.bounds.extents.y,new Vector3(c.bounds.size.x,.15f,c.bounds.size.z));
  Gizmos.color=new Color(.4f,.6f,1);foreach(var c in ExclusionAreas)if(c)Gizmos.DrawWireCube(c.bounds.center,c.bounds.size);
  Gizmos.color=IsWaiting?Color.yellow:Color.magenta;Gizmos.DrawWireSphere(transform.position,.6f);
  #if UNITY_EDITOR
  if(ReturnSpawnPoint)UnityEditor.Handles.Label(ReturnSpawnPoint.position+Vector3.up*4,"RETURN / START");
  foreach(var area in ExclusionAreas)if(area)UnityEditor.Handles.Label(area.bounds.center+Vector3.up*4,area.name);
  UnityEditor.Handles.Label(transform.position+Vector3.up*3,"Ground Auto Return\n"+Status+"\nXZ distance: "+CurrentDistance.ToString("F1")+" m");
  #endif
 }
}
}