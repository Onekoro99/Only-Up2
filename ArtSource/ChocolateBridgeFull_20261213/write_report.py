import pathlib,json,statistics
p=pathlib.Path('C:/Users/9shun/UnityProjects/Only-Up2');out=p/'Captures/ChocolateBridgeFull_20261206';dest=pathlib.Path('outputs/chocolate-bridge-full')
perf=json.loads((out/'PerformanceSummary.json').read_text())
rows=[]
for name in ['Entry','Middle','Exit']:
 k='Performance_'+name
 if k not in perf:continue
 a=perf[k]['approved_pilot'];b=perf[k]['full'];original=perf[k]['original']
 rows.append(f"{name}: 元橋 {original['fps']:.1f}FPS／代表区間 {a['fps']:.1f}FPS ({a['meanMs']:.2f}ms) → 全橋 {b['fps']:.1f}FPS ({b['meanMs']:.2f}ms)、DrawCalls {a['drawCalls']:,.0f}→{b['drawCalls']:,.0f}、三角形 {a['triangles']:,.0f}→{b['triangles']:,.0f}")
text='''Girls Fall｜チョコレート吊り橋 全区間展開
2026-12-06制作開始／2026-12-13最終確認

1. 展開した範囲
承認済みのモデル・色味・装飾を使用し、S2_Fork2_SAFEのContinuous_Roof_Ledge_Bridge全257.03mへ展開しました。
21スパン、板チョコ床215枚です。幅3.6m、入口(-345,85,-15)、出口(-177.656,103,83.690)、高度85〜103mと元の曲線を維持しています。
対象はこの橋だけです。他の同名の橋、S2_Fork1_SAFEのマシュマロ、RISK側の足場、既存の建物、プレイヤー性能やゲームシステムは変更していません。

2. 展開に合わせた調整
大型・小型支柱、編みロープ、クリーム、ハート、ランタンを再利用しました。追加の有料生成や外部素材は使っていません。
再生成時に頂点・インデックスの描画バッファを再設定する処理を追加し、CPU上の更新と実際の描画が一致するよう修正しました。再生成後およびPlay Modeで、遠景の床色とロープも確認しています。
近景のモデルは承認済みと同じです。遠景には3段階目のLODを追加し、遠くで判別しにくい細い編み目や小さなハートを簡略化しています。
マテリアル別・スパン別のメッシュ結合、低負荷の影用メッシュ、Emissionによるランタンの表現を継続しています。リアルタイムLightや実行中の生成処理は増やしていません。
隣接する既存足場への干渉を避けるため、支柱や手すりを外側へ調整しました。展望台入口と出口先の足場へつながる箇所は、飾りを開けて合流を塞がない構造にしています。出口の片側手すりが先に終わるのは、このための意図的な開口です。
支柱の配置候補170か所を確認し、開口として設置しない4か所を除く166か所に、既存Colliderとの残存競合はありませんでした。この検査は静止時の配置用空間の検査で、自由カメラ全角度や全ジャンプ軌道の網羅検査ではありません。

3. データ保護
全区間展開前のシーンと、承認済みアセット一式をバックアップしました。
承認済み代表区間はApproved_Pilot_Visualsとして非表示で保持し、全区間の生成メッシュは別のGeneratedFullフォルダへ保存しています。元の代表区間用メッシュを上書きしていません。
全区間展開前の承認済み代表区間シーンとの比較では、変更は対象のチョコ橋Hierarchy内の3件だけでした。その他の既存オブジェクト変更0、既存オブジェクト削除0、既存Collider変更0。
承認済みのMeshes・Materials・Prefabs・Generated各フォルダは、バックアップとのハッシュ差分0です。
元の床Colliderをそのまま使用し、新規装飾にColliderは追加していません。透明な壁や落下防止Colliderもありません。
本番シーンへの反映、Gitコミット・Pushはしていません。

4. 動作検証
Unity Play Modeで、実際のCharacterControllerと既存Motorへ自動入力して検証しました。
・入口から出口まで、中心線86区間を通常移動で連続通過：約73.40秒。
・同区間をダッシュで連続通過：約36.79秒。
・元の橋／代表区間のみの場合と同じ所要時間です。
・入口、傾斜、曲がり角、終盤の8地点で通常ジャンプと助走したダッシュジャンプを実施し、計16ケースで着地。
・出口から先の既存ジャンプ足場14区間も別途通過し、高度110mの既存合流地点へ到達。
・橋の側面へ進み、既存の下段ランプへ落下できることを確認。
人間がキーボード操作した検証ではありません。橋の連続通過と出口先のジャンプ区間は分けて検証しています。

5. Editor上の描画負荷
同じシーン・同じ視点で「元の橋」「承認済み代表区間」「全区間展開」を切り替え、各8秒、最初の2秒を除外して記録しました。
GTX 1660、i5-9400F、Unity 6000.3.25f1、URP High Fidelity、Gameビュー約1191×542、VSync 1です。
'''+'\n'.join(rows)+'''
フレーム時間は総フレーム間隔です。CPU単独時間、GPU Frame Time、ビルド版、フルHD以上の解像度は未測定です。
短時間のEditor計測には変動があります。元の橋よりFPSが上がった視点があっても、性能改善とは評価していません。代表区間のみと比べると全区間展開には追加の描画負荷があります。
入口は元の景観でも約1.1万DrawCallsがあり、中央より負荷が高い視点でした。他の景観アセットを無断で変更する最適化は行っていません。
メモリは表示切り替え時の記録で、新しいメッシュを含めてロード済みの状態です。アセット導入前後の総メモリ差ではありません。

6. ファイル
作業シーン：C:/Users/9shun/UnityProjects/Only-Up2/Assets/GirlsFall/MarshmallowPrototype_20261130/Scenes/CandyKingdom_MarshmallowPrototype.unity
生成コード：C:/Users/9shun/UnityProjects/Only-Up2/Assets/GirlsFall/ChocolateBridgePilot_20261206/Editor/ChocolateBridgeBuilder.cs
試遊・検証：C:/Users/9shun/UnityProjects/Only-Up2/Assets/GirlsFall/ChocolateBridgePilot_20261206/Editor/ChocolateBridgeChecks.cs
Inspector設定：C:/Users/9shun/UnityProjects/Only-Up2/Assets/GirlsFall/ChocolateBridgePilot_20261206/Runtime/ChocolateBridgeSettings.cs
全橋生成メッシュ：C:/Users/9shun/UnityProjects/Only-Up2/Assets/GirlsFall/ChocolateBridgePilot_20261206/GeneratedFull/
バックアップ：C:/Users/9shun/UnityProjects/Only-Up2/Backups/ChocolateBridgeFull_20261206/ApprovedPilot.unity
承認済みアセット一式：C:/Users/9shun/UnityProjects/Only-Up2/Backups/ChocolateBridgeFull_20261206/ApprovedPilotAssets/
検証JSON・撮影：C:/Users/9shun/UnityProjects/Only-Up2/Captures/ChocolateBridgeFull_20261206/

7. 試遊と表示切り替え
Tools → Girls Fall → Chocolate Suspension Pilot → 3 - Play from Bridge Entry
全橋の入口から試遊できます。
Play停止後、6 - Restore Approved Pilotで承認時の代表区間表示へ戻せます。
4 - Use Chocolate Pilotで全区間表示へ戻せます。
2 - Restore Original Visualはチョコ橋追加前の元の表示へ戻します。いずれも床Colliderは同じです。
現在は全区間のチョコ橋表示を有効にして保存しています。
追加の再開前バックアップ：C:/Users/9shun/UnityProjects/Only-Up2/Backups/ChocolateBridgeResume_20261213/BeforeFinalRefresh.unity

撮影画像：Before_ApprovedPilot.png（承認時の代表区間）、After_FullOverview.png（全景）、After_CentralCurve.png（中央）、After_ExitCurve.png（終盤）、Player_Entry_Final_20261213.png／Player_Middle_Final_20261213.png／Player_Exit_Final_20261213.png（実際のGameビュー）。
新しい全景とGameビューは2026-12-13の最終状態です。画像生成AIによる完成予想図ではありません。

8. 未検証・改善候補
手動プレイによる操作感、自由なカメラ操作の全角度、全ての落下先とショートカットの網羅確認、ビルド版の負荷は未検証です。
入口側を含む既存景観全体のDrawCalls削減は、今後の別範囲の改善候補です。今回追加した遠景LODについても、実際の試遊で切り替わりの見え方を確認するとさらに調整できます。
'''
(dest/'全区間展開・検証報告.txt').write_text(text,encoding='utf-8')
