# Girls Fall：お菓子の崖ステージ制作結果

## 実装したステージ
新規Scene：C:/Users/9shun/UnityProjects/Only-Up2/Assets/GirlsFall/Stages/CandyCliff/Scenes/CandyCliff_200m.unity

高さ200m、崖本体の幅100m・奥行き80m。崖の正面・側面・背面を巡って登る本線252足場と、外側へ張り出して合流する6本の分岐を制作しました。分岐の追加足場30個、頂上テラス1個を含む足場総数は283個、ジャンプ接続は288区間です。

チョコレート岩盤、スポンジの地層、色の異なるクリーム、ケーキ・クッキー・チョコ岩棚・マカロンの足場、イチゴ、ホイップ、キャンディ、下方の雲海、浮遊島、虹、頂上と遠景の城を配置しました。背景は衝突のない装飾として分離しています。全景画像は Overview.png、中間の接写は MidCliff.png です。

5エリアは約40mごと。クリーム層の色とAREA標識で区別します。

| エリア | 上昇量/ジャンプ | 通常足場の歩ける幅 | 足場の端同士の隙間 |
|---|---:|---:|---:|
| 導入 | 0.72m | 2.8m | 0.50m |
| 基本 | 0.78m | 2.5m | 0.58m |
| 中難度 | 0.83m | 2.2m | 0.66m |
| 高難度 | 0.88m | 1.8m | 0.78m |
| 頂上 | 0.80m | 2.1m | 0.68m |

途中には幅3.5m以上の広い足場を置いています。分岐の足場は幅1.4m。足場の中心からではなく、端から跳ぶ設計です。

## 起動・プレイ方法
Unityメニューの Tools > Girls Fall > Candy Cliff > 3 - Play Preview Safely を実行してください。
既存セーブを保護するため、タイトル経由で検証専用の保存先へ切り替えてから新ステージを開きます。通常のPlayボタンは従来どおりタイトル画面から起動します。

- WASD：既存のカメラ基準移動
- Space：既存のジャンプ
- マウス：既存のカメラ回転
- ホイール：既存のズーム
- Esc：既存のポーズメニュー

プレビュー中も既存のADV・オートセーブ・落下復元・タイトル復帰を使用します。プレビュー開始メニューは新規開始です。同じ実行中にタイトルへ戻って「続きから」を押すと、直前の崖ステージ状態に戻れます。

タイトルの「はじめから」が開始する従来ステージは変更していません。ステージ選択UIや、旧ステージのゴールから新ステージへ自動移行する進行イベントは今回追加していません。

## 調査・再利用
Unity 6000.3.25f1 / URP、Blender 3.6.1。
既存Motorは移動3.5m/s、ジャンプ初速7m/s、重力-20m/s²、空中制御0.75。理論上のジャンプ上昇量1.225m、同高度への滞空時間0.7秒、水平距離の目安2.45mです。数値は変更していません。

CharacterControllerは高さ約1.889m、半径約0.264m、Step Offset 0.25m、Skin Width 0.02m、Slope Limit 45度を維持しました。元のモデル、Animator、Animation Clip、移動・カメラ・落下処理のスクリプトは変更していません。
新Scene内のプレイヤー・カメラ・ADV・ポーズメニュー・オートセーブ・ゴールの参照を明示的につなぎ直しました。初期カメラの向きだけを、新ルートに沿う向きに設定しています。

## Blender制作物
ArtSource/Blender/CandyCliff/ 以下：
- CandyCliffKit.blend：16種類のモジュール、素材、パックした画像、生成Python
- GenerateCandyCliffKit.py：モデル生成ソース
- BeforeCandyCliff.blend：作業前バックアップ
- MeshBudget.json：モジュールごとのポリゴン数

16種類：
ChocolateRock_A / B / C、SpongeLayer、CreamLayer、ChocolateLedge、CakePlatform、CookiePlatform、MacaronPlatform、WhippedCream、Strawberry、CandyTree、CloudCluster、FloatingIsland、RainbowBridge、SugarCastle。

既存BlenderシーンのCube・Camera・Lightは保持しました。UnityのPrimitiveを最終背景モデルには使用していません。

## Unityの新規ファイル
以下は Assets/GirlsFall/Stages/CandyCliff/ 以下です。

- Models/CandyCliffKit.fbx：Blender出力。約807KB
- Prefabs/：16種類の再利用用Prefab、各2段階LOD
- Meshes/：FBXから座標・スケールを正規化した表示用メッシュと、足場用の簡略Colliderメッシュ
- Textures/CC_Chocolate_BaseColor.png
- Textures/CC_Chocolate_Normal.png
- Textures/CC_Sponge_BaseColor.png
- Textures/CC_Sponge_Normal.png
- Materials/：URP Lit素材、エリア別クリーム色、地面素材、専用Skybox素材
- Materials/SunsetSky.shader：ピンク・青の夕景用シェーダー
- Data/CandyCliff_200m.asset：ステージ生成設定
- Data/Portrait_crying.asset、Portrait_angry.asset：既存の主人公テクスチャを参照するSpriteラッパー
- Scripts/CandyCliffStageDefinition.cs：生成設定
- Scripts/CandyCliffStageLayout.cs：スタート・ゴール・生成された足場と接続情報
- Editor/CandyCliffBuilder.cs：インポートとシーン生成
- Editor/CandyCliffChecks.cs：安全なプレビュー起動と到達検証
- Scenes/CandyCliff_200m.unity

主人公画像2枚は現在の原本がDefault Texture扱いで、継承したSprite参照が欠落していました。元画像とインポート設定は変更せず、新Sceneで使うSprite参照だけを作成しています。別のキャラクター画像や仮画像は作成していません。

## 変更した既存ファイル
- Assets/GirlsFall/Runtime/GameSession.cs：新Scene名の定数を追加
- Assets/GirlsFall/Runtime/PlayerSaveState.cs：既存形式のまま新Scene名を許可
- Assets/GirlsFall/Runtime/TitleMenuController.cs：「続きから」の保存先が崖なら崖をロード。それ以外は従来の処理
- ProjectSettings/EditorBuildSettings.asset：新Sceneを末尾へ追加。起動Sceneと既存の順序は維持
- Assets/GirlsFall/Fonts/GirlsFallJapaneseSDF.asset
- Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset

SDFフォント2件はTextMeshPro使用・アセット保存に伴う更新をハッシュ比較で検出しました。それ以外の保護対象アセットは変更なしでした。既存Scene・モデル・マテリアル・Prefab・操作・Animator・Clipのファイルは変更していません。Git変更を破棄する操作は行っていません。

実際の girls-fall-progress.json と girls-fall-options.json は、作業前バックアップとの比較で内容が一致しています。検証用セーブは Library/CandyCliff/PreviewStorage/ に分離しています。通常ゲームの保存先・1スロット仕様・データ形式は従来どおりです。新ステージのstage値は2です。

バックアップ：
Backups/CandyCliff_20261027_012524/
Backups/CandyCliffRegenerations/

再生成の前にはSceneコピーを残し、未保存のScene変更も保全コピーを作成します。

## Colliderと落下
- 足場の表示メッシュと、平らな天面を持つ16角形の簡略MeshColliderを分離
- イチゴ・クリームの飾りには不要なColliderを追加しない
- 崖本体には段ごとのBoxColliderを使用し、クリームの張り出しを含む衝突範囲を確保
- 下層は約196m四方の連続したCollider付き地面
- 外周は見えるチョコレート地形と高さ7mの衝突範囲で囲む
- 雲・浮遊島などの遠景にはColliderなし
- 通常の落下は下の足場や地面へ着地。落下後も移動可能
- 緊急復帰の既存コードは維持し、新Sceneだけ地面より十分低いY=-20mに設定

## 生成・調整
CandyCliff_200m.asset を選択し、Inspectorで高さ・幅・奥行き・Seed・装飾密度・分岐の張り出し・5区間の上昇量・足場幅・隙間を編集します。新しい設定項目は日本語Tooltip付きです。

Tools > Girls Fall > Candy Cliff > 2 - Regenerate Current Cliff で再生成します。対象Scene以外では停止します。再生成による重複は発生しません。
個々のモジュールはHierarchyから位置・回転・スケールを編集できます。再生成すると生成物は設定アセットから作り直されるため、手作業の変更を続けたい場合は先にSceneを複製してください。
高さ300m・500mへ生成できる範囲を用意しましたが、その高さでの通し検証と遠景調整は未実施です。

## 動作確認
最終結果は303項目すべて成功（303/303）です。
Checks.json に自動検証結果を記録しています。Unity Playモードで既存Motorと実際のColliderを使い、本線・分岐・頂上への288区間を検証しました。
各足場の踏み切り位置へ移動をセットしてジャンプを検証する方式で、人間が最初から最後まで連続操作したプレイテストではありません。

確認内容：
- 5表情を参照したADVと終了後の操作復帰
- 200m・5エリアのルート構成
- 全288区間のジャンプ・着地
- 頂上の既存ゴールイベントと完了状態
- 120m地点からの落下状態保存・速度復元
- 高所から下層へ着地し、リスポーンせずに移動を継続
- タイトルの「続きから」で新Sceneと進行状態を復元
- 元のステージのセーブ形式との互換性
- 3D用の全4画像が元ファイル・Unityインポートとも512×512px

画像はUnity Cameraから同じSceneを描画して撮影したものです。Gameビュー全画面の直接キャプチャではありません。

## 最適化と未検証
3D用テクスチャは共有の4枚、すべて512px。256pxや512pxを超える新規背景テクスチャは使用していません。UI用の既存主人公画像はこの3Dテクスチャ数に含みません。

16モジュールの固有三角形数はLOD0合計17,998、LOD1合計7,542。
全配置物をすべて同時に最高LODで描くと約884,000三角形、最低LODでは約370,000三角形です。実際は視錐台カリングとLODで切り替わります。
LOD切り替えは画面内の相対高さ0.10、0.003未満で非表示。素材は共有し、GPU Instancingを有効にしています。雲は影を落としません。
新規ステージのソースアセットは約8.7MiBです。Blender制作データ・バックアップ・Unity Libraryを除き、ビルド容量やGPUメモリ使用量を示す数値ではありません。

未検証：
- 実機ビルドのFPS・GPU時間・長時間プレイ
- キーボードとマウスでの全ルート通しプレイ
- 300m・500m設定での到達検証
- 任意の高さ・幅・難易度の組み合わせ

参考画像の高密度な装飾やボリューム雲そのものの再現ではなく、Blender製の軽量モジュールと共有テクスチャで構成したプレイ可能ステージです。今後は実機プロファイリング、手動プレイによる難易度調整、岩盤の配置バリエーションや雲の見せ方、旧ステージからの進行導線を改善できます。
