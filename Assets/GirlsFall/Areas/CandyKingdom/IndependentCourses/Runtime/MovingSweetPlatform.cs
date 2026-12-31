using UnityEngine;
namespace GirlsFall.ParallelCourses {
[DefaultExecutionOrder(-160)] public sealed class MovingSweetPlatform:MonoBehaviour {
 [Tooltip("回転足場なら有効、水平移動足場なら無効にします。足場の性能設定で、キャラクターの移動速度は変わりません。")] public bool rotating;
 [Tooltip("回転速度（度/秒）です。絶対値が大きいほど速く回り、負にすると逆回転します。")] public float degreesPerSecond=35;
 [Tooltip("水平移動の向きです。Y成分は使用せず、長さは内部で正規化します。")] public Vector3 travelDirection=Vector3.right;
 [Range(.1f,.5f),Tooltip("往復移動の振幅（m）です。大きいほど基準位置から遠くへ動きます。初期値0.3mです。")] public float amplitude=.3f;
 [Min(2),Tooltip("往復にかかる時間（秒）です。大きいほどゆっくり移動します。初期値4秒です。")] public float period=4;
 Vector3 origin;Quaternion rotation;float elapsed;bool ready;
 void Awake(){Init();}
 void Init(){if(ready)return;origin=transform.position;rotation=transform.rotation;ready=true;}
 void Update(){Tick(Time.deltaTime);}
 public void Tick(float dt){Init();elapsed+=Mathf.Max(0,dt);if(rotating)transform.rotation=rotation*Quaternion.Euler(0,elapsed*degreesPerSecond,0);else{var d=travelDirection;d.y=0;transform.position=origin+d.normalized*Mathf.Sin(elapsed*Mathf.PI*2/Mathf.Max(2,period))*amplitude;}}
}
}
