using UnityEngine;using OnlyUpPrototype;
namespace GirlsFall.ParallelCourses {
[DefaultExecutionOrder(-120)] public sealed class SweetPlatformRider:MonoBehaviour {
 [Tooltip("動く足場に乗った際に運ぶ対象の既存Motorです。通常の移動・ジャンプ性能は変更しません。")] public PrototypePlayerMotor motor;
 MovingSweetPlatform support;Vector3 localPoint,oldWorld;readonly RaycastHit[] hits=new RaycastHit[16];
 void Awake(){if(!motor)motor=GetComponent<PrototypePlayerMotor>();}
 void Update(){Physics.SyncTransforms();Carry();}
 void LateUpdate(){Refresh();}
 public void Carry(){if(!motor||!support||!motor.IsGrounded||motor.IsLedgeClimbing||!motor.Controller.enabled)return;var next=support.transform.TransformPoint(localPoint);var delta=next-oldWorld;delta.y=0;if(delta.sqrMagnitude<1&&delta.sqrMagnitude>0.0000001f)motor.Controller.Move(delta+Vector3.down*.003f);}
 public void Refresh(){support=null;if(!motor||!motor.IsGrounded||motor.IsLedgeClimbing)return;int n=Physics.RaycastNonAlloc(motor.transform.position+Vector3.up*.2f,Vector3.down,hits,.7f,~0,QueryTriggerInteraction.Ignore);float nearest=float.MaxValue;for(int i=0;i<n;i++){if(hits[i].collider.transform.IsChildOf(motor.transform)||hits[i].distance>=nearest)continue;nearest=hits[i].distance;support=hits[i].collider.GetComponentInParent<MovingSweetPlatform>();}if(support){oldWorld=motor.transform.position;localPoint=support.transform.InverseTransformPoint(oldWorld);}}
}
}
