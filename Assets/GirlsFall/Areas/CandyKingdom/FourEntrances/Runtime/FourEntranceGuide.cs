using UnityEngine;using OnlyUpPrototype;
namespace GirlsFall.FourEntrances {
public sealed class FourEntranceGuide:MonoBehaviour {
 [Tooltip("4つの登り口を記録した生成データです。プレイヤー位置の保存・ロードは行いません。")] public FourEntranceLayout layout;
 [Tooltip("近くの入口を案内する対象プレイヤーです。移動性能を変更しません。")] public PrototypePlayerMotor player;
 [Tooltip("日本語の案内表示に使用する既存フォントです。")] public Font japaneseFont;
 [Range(1,8),Tooltip("この高さ（m）以下では近くの地上入口を表示します。大きいほど低い空中でも案内が表示されます。初期値3mです。")] public float groundGuideHeight=3;
 [Tooltip("入口案内を画面に表示するかどうかです。無効にしても登り口や地形は残ります。")] public bool showGuide=true;
 [Tooltip("カメラ側を向ける入口の看板です。看板の表示向きだけを変更し、地形やColliderは回転させません。")] public Transform[] worldSigns;
 GUIStyle style;
 void LateUpdate(){var cam=Camera.main;if(!cam||worldSigns==null)return;foreach(var sign in worldSigns){if(!sign)continue;var d=sign.position-cam.transform.position;d.y=0;if(d.sqrMagnitude>.01f)sign.rotation=Quaternion.LookRotation(d);}}

 void OnGUI(){if(!showGuide||!layout||!player)return;if(style==null){style=new GUIStyle(GUI.skin.label){font=japaneseFont,fontSize=17,wordWrap=true};style.normal.textColor=Color.white;}
  string text="4つの登り口 / 地上から登り直せます（ワープなし）";
  if(player.transform.position.y<=groundGuideHeight){EntranceRoute best=null;float distance=float.MaxValue;foreach(var route in layout.routes){float d=Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(route.ground.x,route.ground.z));if(d<distance){best=route;distance=d;}}if(best!=null)text="近くの登り口："+best.letter+" "+best.displayName+"  約"+Mathf.CeilToInt(distance)+"m（直線距離）";}
  var rect=new Rect(16,Screen.height-79,Mathf.Min(620,Screen.width-32),63);GUI.Box(rect,GUIContent.none);GUI.Label(new Rect(rect.x+12,rect.y+8,rect.width-24,48),text,style);
 }
}

}
