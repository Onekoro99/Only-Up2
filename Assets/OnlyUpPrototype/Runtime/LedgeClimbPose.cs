
using UnityEngine;
namespace OnlyUpPrototype {
[DefaultExecutionOrder(200)]
[RequireComponent(typeof(LedgeClimbController))]
public sealed class LedgeClimbPose:MonoBehaviour {
 [SerializeField,Tooltip("左右の手を縁へ合わせる補正の強さです。0でClipのみ、1で縁へ合わせます。姿勢を保つため引き上げ途中で補正を緩めます。")] [Range(0,1)] float handAlignment=1;
 LedgeClimbController ledge;PrototypePlayerMotor motor;Transform hips,la,lb,lc,ra,rb,rc;
 void Awake(){ledge=GetComponent<LedgeClimbController>();motor=GetComponent<PrototypePlayerMotor>();foreach(var t in GetComponentsInChildren<Transform>()){switch(t.name){case "Hips":hips=t;break;case "LeftArm":la=t;break;case "LeftForeArm":lb=t;break;case "LeftHand":lc=t;break;case "RightArm":ra=t;break;case "RightForeArm":rb=t;break;case "RightHand":rc=t;break;}}}
 static void Arm(Transform a,Transform b,Transform c,Vector3 target,Vector3 pole,float weight){if(!a||!b||!c)return;var aq=a.rotation;var bq=b.rotation;var start=a.position;float l1=Vector3.Distance(start,b.position),l2=Vector3.Distance(b.position,c.position);var delta=target-start;float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.002f,l1+l2-.003f);var f=delta.normalized;var bend=Vector3.ProjectOnPlane(pole-start,f).normalized;float x=(l1*l1-l2*l2+d*d)/(2*d);var elbow=start+f*x+bend*Mathf.Sqrt(Mathf.Max(0,l1*l1-x*x));a.rotation=Quaternion.FromToRotation(b.position-start,elbow-start)*a.rotation;b.rotation=Quaternion.FromToRotation(c.position-b.position,target-b.position)*b.rotation;var endA=a.rotation;var endB=b.rotation;a.rotation=Quaternion.Slerp(aq,endA,weight);b.rotation=Quaternion.Slerp(bq,endB,weight);}
 public void Apply(){if(!ledge||!ledge.IsActive)return;float w=handAlignment*(1-Mathf.SmoothStep(0,1,(ledge.Progress-.32f)/.26f));if(hips&&la&&ra){float difference=(la.position.y+ra.position.y)/2-ledge.Edge.y;hips.position-=Vector3.up*Mathf.Clamp(difference-.30f,0,.55f)*w;}var right=transform.right;var e=ledge.Edge+Vector3.up*.025f+ledge.WallNormal*.025f;Arm(la,lb,lc,e-right*ledge.HandSpacing/2,transform.position-right*.7f+Vector3.up*1.1f-transform.forward*.3f,w);Arm(ra,rb,rc,e+right*ledge.HandSpacing/2,transform.position+right*.7f+Vector3.up*1.1f-transform.forward*.3f,w);}
 void LateUpdate(){if(Time.deltaTime>0&&motor&&motor.enabled)Apply();}
}
}
