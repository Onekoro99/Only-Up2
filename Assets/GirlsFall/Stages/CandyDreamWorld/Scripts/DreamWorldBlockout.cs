using UnityEngine;
namespace GirlsFall.DreamWorld {
public sealed class DreamWorldBlockout:MonoBehaviour {
[Tooltip("この仮配置を生成した設計アセットです。値を変えても自動再生成されません。")]public DreamWorldLayoutDefinition definition;
[Tooltip("開始地点の静止モデルです。寸法比較専用で、プレイヤー操作・セーブは接続していません。")]public Transform scaleReference;
[Tooltip("フェーズ2の仮配置であることを示す説明です。ゲームの会話データには使いません。")][TextArea]public string purpose="Phase 2: layout and scale approval only. Not a playable route.";
void OnDrawGizmosSelected(){if(!definition)return;Gizmos.color=new Color(1,.65f,.85f,.6f);Gizmos.DrawWireCube(new Vector3(0,definition.worldHeight*.5f,0),new Vector3(definition.worldSize.x,definition.worldHeight,definition.worldSize.y));}
}
}
