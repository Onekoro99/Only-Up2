using System;
using System.Collections.Generic;
using OnlyUpPrototype;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace GirlsFall {
[DefaultExecutionOrder(20),DisallowMultipleComponent,RequireComponent(typeof(FallTracker))]
public sealed class LikesSystem:MonoBehaviour {
 [Header("落下報酬")]
 [Tooltip("無効なら新しい落下報酬を記録しません。所持済みのいいね！は維持します。")] public bool EnableLikes=true;
 [Header("HUDと獲得演出")]
 [Tooltip("既存HUDの下に置く表示位置（1920×1080基準）です。Xを増やすと右、Yを増やすと下へ移動します。")] public Vector2 HudPosition=new Vector2(24,200);
 [Tooltip("獲得文字の表示位置（1920×1080基準）です。Xは右方向、Yは下方向に増加します。")] public Vector2 RewardPosition=new Vector2(32,264);
 [Min(.1f),Tooltip("獲得表示の秒数です。大きいほど長く表示します。初期値1.8秒です。")] public float RewardDuration=1.8f;
 [Min(12),Tooltip("獲得文字の大きさ（基準解像度のピクセル）です。大きいほど文字が大きくなります。")] public int RewardFontSize=26;
 [Tooltip("日本語HUD用のフォント参照です。既存の日本語フォントを再利用します。")] public Font HudFont;
 [Tooltip("有効なら落下報酬の確定をConsoleに表示します。通常は無効です。")] public bool DebugLogs;
 [Tooltip("落下中の獲得予定数の位置（1920×1080基準）です。Xを増やすと右、Yを増やすと下へ移動します。")] public Vector2 CounterPosition=new Vector2(32,264);
 [Min(12),Tooltip("落下中の予定数の文字サイズ（基準解像度のピクセル）です。大きいほど目立ちます。")] public int CounterFontSize=34;
 public bool IsFallCounterVisible {get;private set;}
 public int ExpectedLikes {get;private set;}
 public float FallDistance {get;private set;}
 float referenceHeight,footClearance; bool hasReference;
 public long Balance{get;private set;}
 public long PendingReward{get;private set;}
 public bool IsPreview {get{return !saves;}}
 public event Action<long> BalanceChanged;
 PrototypePlayerMotor motor; FallTracker falls; AutoSaveController saves; float stable; bool armed;
 struct Notice { public long amount; public float time; }
 readonly List<Notice> notices=new List<Notice>(); Texture2D heart; GUIStyle label;
 void Awake(){motor=GetComponent<PrototypePlayerMotor>();falls=GetComponent<FallTracker>();saves=GetComponent<AutoSaveController>();var resources=Resources.Load<LikesHudResources>("LikesHudResources");if(!HudFont&&resources)HudFont=resources.font;}
 void OnEnable(){motor.PositionDiscontinuity+=OnDiscontinuity;falls.FallCompleted+=OnReport;}
 void OnDisable(){motor.PositionDiscontinuity-=OnDiscontinuity;falls.FallCompleted-=OnReport;}
 void OnReport(FallReport r){if(!saves)AcceptLanding(r);}
 public int CalculateReward(float distance){if(!EnableLikes||float.IsNaN(distance)||float.IsInfinity(distance)||distance<=0)return 0;return (int)Math.Min(int.MaxValue,Math.Floor((double)distance));}
 float SupportHeight(){var body=motor.Controller;var foot=transform.TransformPoint(body.center)-Vector3.up*body.height*Mathf.Abs(transform.lossyScale.y)*.5f;float best=float.MaxValue,height=foot.y;foreach(var hit in Physics.RaycastAll(foot+Vector3.up*.35f,Vector3.down,.85f,~0,QueryTriggerInteraction.Ignore)){if(hit.collider.transform.IsChildOf(transform)||hit.distance>=best)continue;best=hit.distance;height=hit.point.y;}return best<float.MaxValue?height:float.NaN;}
 public void AcceptLanding(FallReport r){if(!armed||r.EndedByRespawn||motor.IsLedgeClimbing){ClearCounter();return;}float start=hasReference?referenceHeight:r.DepartureHeight-footClearance;float end=SupportHeight();if(float.IsNaN(end))end=r.EndHeight-footClearance;int amount=CalculateReward(Mathf.Max(0,start-end));ClearCounter();hasReference=false;if(amount==0)return;PendingReward=SafeAdd(PendingReward,amount);CommitPending();}
 void ClearCounter(){ExpectedLikes=0;FallDistance=0;IsFallCounterVisible=false;}
 static long SafeAdd(long a,long b){return b>long.MaxValue-a?long.MaxValue:a+b;}
 public void RestoreBalance(long balance,long pending=0){ClearCounter();hasReference=false;armed=true;Balance=Math.Max(0,balance);PendingReward=Math.Max(0,pending);stable=0;notices.Clear();BalanceChanged?.Invoke(Balance);}
 public bool AddLikes(long amount){if(amount<=0)return false;Balance=SafeAdd(Balance,amount);BalanceChanged?.Invoke(Balance);Persist();return true;}
 public bool TrySpendLikes(long amount){if(amount<=0||amount>Balance)return false;Balance-=amount;if(saves&&(!saves.CanSave||!saves.SaveNow())){Balance+=amount;return false;}BalanceChanged?.Invoke(Balance);return true;}
 void Persist(){if(saves&&saves.CanSave)saves.SaveNow();}
 public void CancelUnconfirmedFallForManualReturn(){PendingReward=0;ClearCounter();hasReference=false;armed=false;stable=0;}
 void OnDiscontinuity(){// Only a real landing creates PendingReward; coordinate changes cannot create one.
  CommitPending();falls.ResetTracking();stable=0;armed=false;hasReference=false;ClearCounter();
 }
 void CommitPending(){if(PendingReward<=0)return;long amount=PendingReward;PendingReward=0;Balance=SafeAdd(Balance,amount);notices.Add(new Notice{amount=amount,time=0});if(notices.Count>5){var combined=notices[0];combined.amount=SafeAdd(combined.amount,notices[1].amount);combined.time=0;notices.RemoveAt(1);notices[0]=combined;}BalanceChanged?.Invoke(Balance);if(DebugLogs)Debug.Log("[いいね！] +"+amount+" / 合計 "+Balance,this);Persist();}
 void Update(){Tick(Time.deltaTime);}
 public void Tick(float dt){
  if(dt<=0)return;
  // 大砲で運ばれている間は落下報酬の対象にしない。着地後に接地すると通常どおり再開する。
  if(!EnableLikes||motor.IsLedgeClimbing||motor.IsExternallyDriven){ClearCounter();hasReference=false;if(motor.IsLedgeClimbing||motor.IsExternallyDriven)armed=false;}
  else if(motor.IsGrounded){stable+=dt;armed=true;float support=SupportHeight();if(!float.IsNaN(support)){referenceHeight=support;footClearance=transform.position.y-referenceHeight;hasReference=true;}ClearCounter();if(PendingReward>0)CommitPending();}
  else {stable=0;if(armed&&falls.IsFalling){if(!hasReference){referenceHeight=falls.DepartureHeight-footClearance;hasReference=true;}FallDistance=Mathf.Max(FallDistance,referenceHeight-(transform.position.y-footClearance));ExpectedLikes=CalculateReward(FallDistance);IsFallCounterVisible=ExpectedLikes>0;}}
  for(int i=notices.Count-1;i>=0;i--){var n=notices[i];n.time+=dt;if(n.time>=Mathf.Max(.1f,RewardDuration))notices.RemoveAt(i);else notices[i]=n;}
 }
 bool Hidden(){var dialogue=UnityEngine.Object.FindFirstObjectByType<GirlsFall.Dialogue.DialogueManager>();return GameSession.IsTransitioning||(saves&&saves.DialoguePaused)||(dialogue&&dialogue.IsPlaying);}
 void MakeHeart(){heart=new Texture2D(48,48,TextureFormat.RGBA32,false);for(int y=0;y<48;y++)for(int x=0;x<48;x++){float a=(x-23.5f)/21,b=(y-23.5f)/21;float q=a*a+b*b-1;heart.SetPixel(x,y,q*q*q-a*a*b*b*b<=0?new Color(1,.26f,.53f):Color.clear);}heart.Apply();}
 void OnGUI(){if(Hidden())return;if(label==null)label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold};label.font=HudFont;if(!heart)MakeHeart();var matrix=GUI.matrix;var color=GUI.color;float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);float offset=Mathf.Max(0,186/scale-HudPosition.y);GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.color=new Color(1,.92f,.96f,.94f);GUI.DrawTexture(new Rect(HudPosition.x,HudPosition.y+offset,500,54),Texture2D.whiteTexture);GUI.color=Color.white;GUI.DrawTexture(new Rect(HudPosition.x+9,HudPosition.y+offset+8,38,38),heart);label.fontSize=25;label.normal.textColor=new Color(.55f,.14f,.32f);GUI.Label(new Rect(HudPosition.x+54,HudPosition.y+offset+4,440,46),"いいね！ "+Balance.ToString("N0")+(IsPreview?" 〈検証用〉":""),label);if(IsFallCounterVisible&&ExpectedLikes>0){label.fontSize=CounterFontSize;label.normal.textColor=new Color(.95f,.15f,.48f);GUI.color=new Color(1,.94f,.97f,.96f);GUI.DrawTexture(new Rect(CounterPosition.x-8,CounterPosition.y+offset-4,300,CounterFontSize+18),Texture2D.whiteTexture);GUI.color=Color.white;GUI.DrawTexture(new Rect(CounterPosition.x,CounterPosition.y+offset,34,34),heart);GUI.Label(new Rect(CounterPosition.x+44,CounterPosition.y+offset-5,400,CounterFontSize+18),"+"+ExpectedLikes.ToString("N0"),label);}label.fontSize=RewardFontSize;label.normal.textColor=new Color(.95f,.15f,.48f);for(int i=0;i<notices.Count;i++){var n=notices[i];if(n.amount<=0)continue;float t=n.time/Mathf.Max(.1f,RewardDuration);GUI.color=new Color(1,1,1,1-t);float y=RewardPosition.y+offset+i*38-28*t+(IsFallCounterVisible?CounterFontSize+24:0);GUI.DrawTexture(new Rect(RewardPosition.x,y,30,30),heart);GUI.Label(new Rect(RewardPosition.x+38,y-4,600,42),"+"+n.amount.ToString("N0")+" いいね！獲得！",label);}GUI.matrix=matrix;GUI.color=color;}
 void OnDestroy(){if(heart)Destroy(heart);}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Register(){SceneManager.sceneLoaded-=Setup;SceneManager.sceneLoaded+=Setup;}
 static void Setup(Scene scene,LoadSceneMode mode){foreach(var root in scene.GetRootGameObjects())foreach(var m in root.GetComponentsInChildren<PrototypePlayerMotor>(true))if(!m.GetComponent<LikesSystem>())m.gameObject.AddComponent<LikesSystem>();}
}
}
