
using System;using UnityEngine;
namespace OnlyUpPrototype {
[Serializable] public sealed class LedgeTraversalSnapshot {
 [Tooltip("保存されたよじ登りが進行中なら有効です。古いセーブでは無効として扱います。")] public bool active;
 [Tooltip("つかまる直前に落下記録が下降中だったかです。途中ロードで落下開始を重複させないための記録です。")] public bool fallWasFalling;
 [Tooltip("つかまる直前の空中記録です。中断時の落下継続に使います。")] public bool fallWasAirborne;
 [Tooltip("よじ登りの経過時間（秒）です。ロード時の姿勢と移動を合わせます。")] public float elapsed;
 [Tooltip("つかまり開始時の身体の位置（m）です。巻き戻し先ではなく移動曲線の記録です。")] public Vector3 entry;
 [Tooltip("壁の外側で両手を合わせる身体位置（m）です。")] public Vector3 hang;
 [Tooltip("足が縁を越える身体位置（m）です。")] public Vector3 raised;
 [Tooltip("登った先の身体位置（m）です。ロード時に安全な空間を再確認します。")] public Vector3 stand;
 [Tooltip("両手でつかむ縁の中央座標（m）です。")] public Vector3 edge;
 [Tooltip("壁から外向きの方向です。復元時の向きにも使います。")] public Vector3 normal;
 [Tooltip("中断して落下へ戻るときの垂直速度（m/秒）です。")] public float recoveryVertical;
 [Tooltip("ジャンプ開始時の足元高度（m）です。")] public float takeoffHeight;
 public bool Valid(){return !active||(Finite(elapsed)&&elapsed>=0&&elapsed<=5&&V(entry)&&V(hang)&&V(raised)&&V(stand)&&V(edge)&&V(normal)&&normal.sqrMagnitude>.8f&&normal.sqrMagnitude<1.2f&&Finite(recoveryVertical)&&Finite(takeoffHeight)&&(stand-hang).magnitude<4&&(raised-hang).magnitude<4);}
 static bool Finite(float n){return !float.IsNaN(n)&&!float.IsInfinity(n);}static bool V(Vector3 v){return Finite(v.x)&&Finite(v.y)&&Finite(v.z);}
}
[RequireComponent(typeof(PrototypePlayerMotor))]
public sealed class LedgeClimbController:MonoBehaviour {
 [Header("自動よじ登り")]
 [SerializeField,Tooltip("有効なら自分でジャンプして段差へ入力している間だけ自動でつかまり、登ります。無効なら通常操作のみになります。")] bool enableAutoLedgeClimb=true;
 [SerializeField,Min(.1f),Tooltip("前方の壁を探す距離（m）です。大きいほど早く検出します。初期値0.55m。")] float ledgeDetectionDistance=.55f;
 [SerializeField,Min(.3f),Tooltip("ジャンプ開始時の足元から縁までの最低高度差（m）です。小さくすると低い段差にも反応します。初期値1.35m。")] float ledgeGrabMinHeight=1.35f;
 [SerializeField,Min(.5f),Tooltip("ジャンプ開始時の足元から縁までの最高高度差（m）です。ジャンプ高へ追加する値ではありません。初期値2.1m。")] float ledgeGrabMaxHeight=2.1f;
 [SerializeField,Range(.35f,2f),Tooltip("つかまりから操作復帰までの時間（秒）です。大きいほどゆっくり、小さいほど素早く登ります。動画に合わせた初期値0.65秒。")] float ledgeClimbDuration=.65f;
 [SerializeField,Min(.1f),Tooltip("縁から足場の内側へ入る距離（m）です。大きいほど奥へ登ります。実際には身体半径より大きい値を使います。初期値0.45m。")] float ledgeForwardOffset=.45f;
 [SerializeField,Min(.08f),Tooltip("上面から身体の基準点を上げる余裕（m）です。Colliderの下端が床に埋まらないようにします。初期値0.1m。")] float ledgeTopOffset=.1f;
 [SerializeField,Min(.55f),Tooltip("必要な支持面の幅（m）です。大きいほど細い足場を拒否します。身体直径と安全余白も下限に使います。初期値0.7m。")] float minimumPlatformWidth=.7f;
 [SerializeField,Range(0,45),Tooltip("登った先に許す斜面の角度（度）です。大きいほど急な面を許しますが、CharacterControllerの上限を超えません。初期値40度。")] float maxClimbableSlope=40;
 [SerializeField,Tooltip("Sceneビューへ検出線、つかまり位置、着地点を表示します。ゲーム画面には表示しません。")] bool showDebugGizmos=true;
 [Header("誤検出と身体の余白")]
 [SerializeField,Min(.02f),Tooltip("壁と身体半径の間に空ける余裕（m）です。大きいほど壁から離れます。初期値0.08m。")] float wallClearance=.08f;
 [SerializeField,Range(1.1f,1.9f),Tooltip("つかまり姿勢の手の高さ（身体基準点からのm）です。大きいほど身体を低い位置で支えます。初期値1.45m。")] float handHeight=1.45f;
 [SerializeField,Range(.15f,.6f),Tooltip("左右の手の間隔（m）です。大きいほど広い縁が必要になります。初期値0.36m。")] float handSpacing=.36f;
 [SerializeField,Range(.3f,.95f),Tooltip("壁へ向かう入力と向きの一致度です。大きいほど正面からの接近だけを許します。初期値0.65。")] float forwardAgreement=.65f;
 [SerializeField,Min(.3f),Tooltip("ジャンプ開始から自動判定を許す時間（秒）です。大きいほど遅い接近も許します。初期値0.85秒。")] float jumpIntentSeconds=.85f;
 [SerializeField,Min(0),Tooltip("下降中につかまれる速さの上限（m/秒）です。大きいほど速い落下にも反応します。初期値4m/秒。")] float maxGrabFallSpeed=4;
 [SerializeField,Min(.1f),Tooltip("登り終わり・中断後に再検出を待つ時間（秒）です。大きいほど連続誤発動を抑えます。初期値0.25秒。")] float regrabDelay=.25f;
 [SerializeField,Tooltip("壁・上面・天井を調べるレイヤーです。自分とTriggerは除外します。")] LayerMask surfaceMask=~0;
 PrototypePlayerMotor motor;CharacterController cc;Animator animator;FallTracker falls;Collider support;Vector3 supportPosition;Quaternion supportRotation;
 LedgeTraversalSnapshot state;float cooldown;int layer=-1;
 public bool IsActive=>state!=null&&state.active;public float Progress=>IsActive?Mathf.Clamp01(state.elapsed/ledgeClimbDuration):0;public Vector3 Edge=>IsActive?state.edge:transform.position;public Vector3 WallNormal=>IsActive?state.normal:-transform.forward;public float HandSpacing=>handSpacing;
 public Collider SupportCollider=>IsActive?support:null;
 public event Action StateChanged;public string LastRejection{get;private set;}public int CompletedCount{get;private set;}
 void Awake(){motor=GetComponent<PrototypePlayerMotor>();cc=GetComponent<CharacterController>();animator=GetComponent<Animator>();falls=GetComponent<FallTracker>();layer=animator.GetLayerIndex("Ledge Traversal");}
 bool Own(Collider c){return c.transform==transform||c.transform.IsChildOf(transform)||c.isTrigger;}
 bool Ray(Vector3 from,Vector3 dir,float dist,out RaycastHit hit){hit=new RaycastHit();float nearest=float.MaxValue;foreach(var h in Physics.RaycastAll(from,dir,dist,surfaceMask,QueryTriggerInteraction.Ignore)){if(Own(h.collider)||h.distance>=nearest)continue;hit=h;nearest=h.distance;}return nearest<float.MaxValue;}
 bool Wall(Vector3 from,Vector3 dir,out RaycastHit hit){hit=new RaycastHit();float nearest=float.MaxValue;foreach(var h in Physics.SphereCastAll(from,.07f,dir,ledgeDetectionDistance,surfaceMask,QueryTriggerInteraction.Ignore)){if(Own(h.collider)||h.distance>=nearest)continue;hit=h;nearest=h.distance;}return nearest<float.MaxValue;}
 void Capsule(Vector3 root,out Vector3 a,out Vector3 b,out float radius){radius=cc.radius;Vector3 center=root+transform.rotation*cc.center;float half=Mathf.Max(0,cc.height/2-radius);a=center+Vector3.up*half;b=center-Vector3.up*half;}
 bool Free(Vector3 root){Vector3 a,b;float r;Capsule(root,out a,out b,out r);foreach(var c in Physics.OverlapCapsule(a,b,r-.008f,surfaceMask,QueryTriggerInteraction.Ignore))if(!Own(c))return false;return true;}
 bool Supported(Vector3 root,out Collider col){col=null;float half=Mathf.Max(minimumPlatformWidth/2,cc.radius+.035f);var right=Vector3.Cross(Vector3.up,state!=null&&state.active?-state.normal:transform.forward).normalized;var f=Vector3.Cross(right,Vector3.up);
  foreach(var off in new[]{Vector3.zero,right*half,-right*half,f*(cc.radius+.035f),-f*(cc.radius+.035f)}){RaycastHit h;if(!Ray(root+off+Vector3.up*.15f,Vector3.down,.5f,out h)||Vector3.Angle(h.normal,Vector3.up)>Mathf.Min(maxClimbableSlope,cc.slopeLimit)||Mathf.Abs(h.point.y-(root.y-ledgeTopOffset))>.16f)return false;if(col==null)col=h.collider;}return Free(root);
 }
 bool Reject(string why){LastRejection=why;return false;}
 public bool Drive(Vector3 direction,float inputAmount,float dt){
  cooldown=Mathf.Max(0,cooldown-dt);if(IsActive){Advance(dt);return true;}
  if(!enableAutoLedgeClimb||cooldown>0||!motor.JumpHasIntent||cc.isGrounded||motor.JumpElapsed>jumpIntentSeconds||inputAmount<.5f||motor.VerticalSpeed<-maxGrabFallSpeed)return false;
  if(Vector3.Dot(direction,transform.forward)<forwardAgreement)return Reject("Not facing input");
  RaycastHit wall;if(!Wall(transform.position+Vector3.up*.5f,direction,out wall))return Reject("No wall");
  var normal=Vector3.ProjectOnPlane(wall.normal,Vector3.up).normalized;if(Mathf.Abs(wall.normal.y)>.45f||Vector3.Dot(-normal,direction)<forwardAgreement)return Reject("Wall direction");
  if(wall.collider.attachedRigidbody&&!wall.collider.attachedRigidbody.isKinematic)return Reject("Dynamic surface");
  var policy=wall.collider.GetComponentInParent<LedgeSurface>();if(policy&&policy.enabled&&!policy.Allows(direction))return Reject("Forbidden face");
  float cap=motor.JumpStartHeight+ledgeGrabMaxHeight;RaycastHit top;var probe=wall.point-normal*Mathf.Max(.12f,cc.radius*.65f);probe.y=cap+.15f;
  if(!Ray(probe,Vector3.down,ledgeGrabMaxHeight-ledgeGrabMinHeight+.35f,out top))return Reject("No top");
  float height=top.point.y-motor.JumpStartHeight;if(height<ledgeGrabMinHeight||height>ledgeGrabMaxHeight+.015f||Vector3.Angle(top.normal,Vector3.up)>Mathf.Min(maxClimbableSlope,cc.slopeLimit))return Reject("Top height/slope");
  float relative=top.point.y-transform.position.y;if(relative<.45f||relative>handHeight+.28f)return Reject("Hands cannot reach");
  var edge=wall.point;edge.y=top.point.y;var right=Vector3.Cross(Vector3.up,-normal);
  foreach(float sign in new[]{-1f,1f}){RaycastHit hand;if(!Ray(edge+right*handSpacing*.5f*sign+normal*.12f+Vector3.up*.12f,Vector3.down,.28f,out hand)){var sample=edge+right*handSpacing*.5f*sign-normal*.08f+Vector3.up*.15f;if(!Ray(sample,Vector3.down,.3f,out hand))return Reject("Missing hand support");}if(Mathf.Abs(hand.point.y-edge.y)>.12f)return Reject("Uneven hands");}
  var hang=edge+normal*(cc.radius+wallClearance);hang.y=Mathf.Max(edge.y-handHeight,transform.position.y-.08f);var stand=edge-normal*Mathf.Max(ledgeForwardOffset,cc.radius+.09f);stand.y=edge.y+ledgeTopOffset;
  var raised=hang;raised.y=stand.y;
  var candidate=new LedgeTraversalSnapshot{active=true,fallWasAirborne=true,fallWasFalling=falls&&falls.IsFalling,entry=transform.position,hang=hang,raised=raised,stand=stand,edge=edge,normal=normal,recoveryVertical=Mathf.Min(-.5f,motor.VerticalSpeed),takeoffHeight=motor.JumpStartHeight};
  state=candidate;Collider c;if(!Free(hang)||!Free(raised)||!Supported(stand,out c)){state=null;return Reject("Body/landing clearance");}
  support=c;supportPosition=c.transform.position;supportRotation=c.transform.rotation;transform.rotation=Quaternion.LookRotation(-normal);Notify();Advance(dt);return true;
 }
 void Notify(){StateChanged?.Invoke();}
 static readonly int[] StateHashes={Animator.StringToHash("Ledge Traversal.Ledge Grab"),Animator.StringToHash("Ledge Traversal.Ledge Climb"),Animator.StringToHash("Ledge Traversal.Climb Finish")};
 void PosePhase(int value,float normalized){if(layer<0)return;animator.SetLayerWeight(layer,1);animator.Play(StateHashes[value],layer,Mathf.Clamp01(normalized));}
 void Advance(float dt){
  dt=Mathf.Min(dt,.05f);
  if(!support||Vector3.Distance(support.transform.position,supportPosition)>.015f||Quaternion.Angle(support.transform.rotation,supportRotation)>1||!cc.enabled){Cancel(true);return;}
  Collider stable;if(!Supported(state.stand,out stable)){Cancel(true);return;}
  state.elapsed+=dt;float t=Progress;Vector3 desired;
  if(t<.18f){desired=Vector3.Lerp(state.entry,state.hang,Mathf.SmoothStep(0,1,t/.18f));PosePhase(0,t/.18f);}
  else if(t<.72f){desired=Vector3.Lerp(state.hang,state.raised,Mathf.SmoothStep(0,1,(t-.18f)/.54f));PosePhase(1,(t-.18f)/.54f);}
  else{desired=Vector3.Lerp(state.raised,state.stand,Mathf.SmoothStep(0,1,(t-.72f)/.28f));PosePhase(2,(t-.72f)/.28f);}
  motor.MoveForLedge(desired-transform.position,dt);
  if(Vector3.Distance(transform.position,desired)>.09f||state.elapsed>ledgeClimbDuration+1){Cancel(true);return;}
  if(t>=1){motor.MoveForLedge(Vector3.down*.08f,dt);if(!motor.IsGrounded){Cancel(true);return;}state.active=false;cooldown=regrabDelay;CompletedCount++;if(layer>=0)animator.SetLayerWeight(layer,0);if(falls)falls.ResetTracking();motor.EndLedge(Vector3.zero,true);Notify();}
 }
 // 登っている足場が回転したとき、登りの軌道を同じ分だけ回す。静止した足場では呼ばれない。
 public void FollowSupport(Quaternion turn,Vector3 pivot){
  if(!IsActive||!support)return;Vector3 delta=pivot+turn*(transform.position-pivot)-transform.position;
  state.entry=pivot+turn*(state.entry-pivot);state.hang=pivot+turn*(state.hang-pivot);state.raised=pivot+turn*(state.raised-pivot);state.stand=pivot+turn*(state.stand-pivot);state.edge=pivot+turn*(state.edge-pivot);state.normal=turn*state.normal;
  supportPosition=support.transform.position;supportRotation=support.transform.rotation;transform.rotation=turn*transform.rotation;cc.Move(delta);
 }
 public LedgeTraversalSnapshot Capture(){return IsActive?JsonUtility.FromJson<LedgeTraversalSnapshot>(JsonUtility.ToJson(state)):null;}
 public void Restore(LedgeTraversalSnapshot saved){
  Cancel(false);if(saved==null||!saved.active)return;if(!enabled||!enableAutoLedgeClimb){motor.EndLedge(Vector3.down*.5f,false);return;}if(!saved.Valid()){motor.EndLedge(Vector3.down*.5f,false);return;}
  state=JsonUtility.FromJson<LedgeTraversalSnapshot>(JsonUtility.ToJson(saved));if(falls)falls.RestoreRuntimeState(state.fallWasAirborne,state.fallWasFalling,falls.DepartureHeight,falls.PeakHeight);Collider c;
  if(!Supported(state.stand,out c)||!Free(transform.position)){Cancel(true);return;}support=c;supportPosition=c.transform.position;supportRotation=c.transform.rotation;transform.rotation=Quaternion.LookRotation(-state.normal);
 }
 public void Cancel(bool falling){if(!IsActive)return;float v=state.recoveryVertical;state.active=false;cooldown=regrabDelay;if(layer>=0&&animator)animator.SetLayerWeight(layer,0);if(motor)motor.EndLedge(falling?Vector3.up*v:Vector3.zero,false);Notify();}
 void OnDisable(){Cancel(true);}
 void OnDrawGizmosSelected(){if(!showDebugGizmos)return;Gizmos.color=Color.cyan;Gizmos.DrawLine(transform.position+Vector3.up*.5f,transform.position+Vector3.up*.5f+transform.forward*ledgeDetectionDistance);Gizmos.color=Color.yellow;var controller=GetComponent<CharacterController>();float origin=Application.isPlaying&&motor&&motor.JumpHasIntent?motor.JumpStartHeight:transform.position.y+(controller?controller.center.y-controller.height/2:0);Gizmos.DrawLine(new Vector3(transform.position.x,origin+ledgeGrabMinHeight,transform.position.z)+transform.forward*.5f,new Vector3(transform.position.x,origin+ledgeGrabMaxHeight,transform.position.z)+transform.forward*.5f);if(IsActive){Gizmos.color=Color.green;Gizmos.DrawWireSphere(state.edge,.08f);Gizmos.DrawLine(state.hang,state.raised);Gizmos.DrawLine(state.raised,state.stand);Gizmos.DrawWireCube(state.stand+Vector3.up*.87f,new Vector3(.53f,1.89f,.53f));}}
}
}
