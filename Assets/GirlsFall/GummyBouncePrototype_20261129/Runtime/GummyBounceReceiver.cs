using UnityEngine;
using OnlyUpPrototype;
namespace GirlsFall.GummyBounce {
[DisallowMultipleComponent,RequireComponent(typeof(PrototypePlayerMotor))]
public sealed class GummyBounceReceiver:MonoBehaviour {
 PrototypePlayerMotor motor;
 void Awake(){motor=GetComponent<PrototypePlayerMotor>();}
 void OnEnable(){if(!motor)motor=GetComponent<PrototypePlayerMotor>();motor.GroundContact+=OnGroundContact;}
 void OnDisable(){if(motor)motor.GroundContact-=OnGroundContact;}
 void OnGroundContact(ControllerColliderHit hit,float dt){var pad=hit.collider.GetComponentInParent<GummyBouncePad>();if(pad)pad.TryLaunch(motor,hit,dt);}
}
}
