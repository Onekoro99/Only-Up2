using System.Collections.Generic;
using UnityEngine;
using OnlyUpPrototype;
namespace GirlsFall.GummyBounce {
[DisallowMultipleComponent]
public sealed class GummyBouncePad:MonoBehaviour {
 [Tooltip("有効なら上面へ着地したプレイヤーを発射します。無効なら形状とColliderを保った景観用グミになります。")]
 public bool EnableBounce=true;
 [Min(.1f),Tooltip("発射時の足元から最高点までの追加高度（m）です。初速ではありません。Motorの重力を使って初速を計算します。")]
 public float JumpHeight=6.125f;
 [Min(0),Tooltip("同じプレイヤーを再発射できるまでの最小時間（秒）です。空中では再発射せず、次の上面着地が必要です。")]
 public float RetriggerDelay=.2f;
 [Range(.5f,1),Tooltip("着地面の法線とグミ上方向の一致度です。大きいほど水平に近い上面だけで発動します。側面・下面では発動しません。")]
 public float MinimumTopNormal=.75f;
 [Min(.01f),Tooltip("プレイヤーの足元と接触点の上下差の許容値（m）です。体や頭だけの接触を除外します。")]
 public float TopContactTolerance=.23f;
 [Tooltip("弾力変形させる表示モデルです。固定Colliderの親やルートを指定しないでください。")]
 public Transform Visual;
 [Range(0,.45f),Tooltip("着地直後に表示モデルを縦へ縮める割合です。大きいほど強くつぶれます。当たり判定は変形しません。")]
 public float SquashAmount=.24f;
 [Min(.1f),Tooltip("圧縮・反発・小さな揺れが収まるまでの時間（秒）です。発射自体は着地フレームに行います。")]
 public float AnimationDuration=.48f;
 [Tooltip("着地時に放出するカラフルな粒子です。未設定なら粒子演出を省略します。")]
 public ParticleSystem PopEffect;
 [Tooltip("発射音を再生するAudioSourceです。後から好みの効果音へ交換できます。")]
 public AudioSource PopAudio;
 [Tooltip("発射時に鳴らす音です。未設定なら無音です。試作には自作の短い合成音を使用します。")]
 public AudioClip BounceSound;
 [Range(0,1),Tooltip("発射効果音の音量です。0なら無音、1なら素材の音量で再生します。")]
 public float Volume=.35f;
 [Min(0),Tooltip("反発時の控えめな発光の強さです。0なら発光を追加しません。共有マテリアル自体は変更しません。")]
 public float FlashStrength=.45f;
 readonly Dictionary<PrototypePlayerMotor,float> lastLaunch=new Dictionary<PrototypePlayerMotor,float>();
 Vector3 initialScale;float animationTime=-1;Renderer[] renderers;MaterialPropertyBlock block;
 public int LaunchCount{get;private set;}public float LastLaunchHeight{get;private set;}
 void Awake(){if(Visual){initialScale=Visual.localScale;renderers=Visual.GetComponentsInChildren<Renderer>();}block=new MaterialPropertyBlock();}
 public bool TryLaunch(PrototypePlayerMotor motor,ControllerColliderHit hit,float dt){
  if(!EnableBounce||!motor||!motor.IsGrounded||motor.IsLedgeClimbing||motor.VerticalSpeed>0||Vector3.Dot(hit.normal,transform.up)<MinimumTopNormal)return false;
  var cc=motor.Controller;float foot=(motor.transform.TransformPoint(cc.center)-Vector3.up*cc.height*Mathf.Abs(motor.transform.lossyScale.y)*.5f).y;
  if(Mathf.Abs(foot-hit.point.y)>TopContactTolerance)return false;
  float previous;if(lastLaunch.TryGetValue(motor,out previous)&&Time.time-previous<RetriggerDelay)return false;
  // Finish the genuine incoming fall while the motor is still grounded, before launching.
  var tracker=motor.GetComponent<FallTracker>();if(tracker)tracker.Sample(true,motor.VerticalSpeed);
  var likes=motor.GetComponent<LikesSystem>();if(likes)likes.Tick(Mathf.Max(.001f,dt));
  if(!motor.LaunchToHeight(JumpHeight,dt))return false;
  if(tracker)tracker.Sample(false,motor.VerticalSpeed);
  lastLaunch[motor]=Time.time;LaunchCount++;LastLaunchHeight=JumpHeight;animationTime=0;Animate(0);
  if(PopEffect)PopEffect.Play(true);if(PopAudio&&BounceSound)PopAudio.PlayOneShot(BounceSound,Volume);return true;
 }
 void Update(){if(animationTime<0)return;animationTime+=Time.deltaTime;Animate(animationTime);if(animationTime>=AnimationDuration)animationTime=-1;}
 public void Animate(float elapsed){
  if(!Visual)return;float t=Mathf.Clamp01(elapsed/Mathf.Max(.1f,AnimationDuration));
  float squeeze=t<.14f?Mathf.Lerp(-SquashAmount,.12f,t/.14f):.12f*Mathf.Exp(-5*(t-.14f))*Mathf.Cos((t-.14f)*Mathf.PI*6);
  if(t>=1)squeeze=0;float y=1+squeeze,xz=1/Mathf.Sqrt(Mathf.Max(.4f,y));Visual.localScale=Vector3.Scale(initialScale,new Vector3(xz,y,xz));
  float flash=t<1?FlashStrength*Mathf.Exp(-t*7):0;if(renderers==null)return;
  foreach(var r in renderers){r.GetPropertyBlock(block);block.SetColor("_EmissionColor",new Color(.6f,.12f,.3f)*flash);r.SetPropertyBlock(block);}
 }
 void OnDisable(){if(Application.isPlaying&&Visual&&initialScale.sqrMagnitude>0){Visual.localScale=initialScale;Animate(AnimationDuration);}}
}
}

