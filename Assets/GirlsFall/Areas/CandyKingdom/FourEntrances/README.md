# 4つの登り口：プレイと元に戻す手順

通常のPlay開始Scene・タイトルの遷移先は変更していません。以下の専用メニューで目的のマップを起動してください。

## 新しいマップ

Playを停止し、**Tools → Girls Fall → Four Entrances → 2 - Play New Map (A)**。

通常の初期位置はAです。B・C・Dは落下後に歩いて利用する地上の登り口です。ゲーム中のワープやチェックポイントではありません。

入口ごとの確認は **Test Start B / C / D (Editor Only)** で行えます。これはEditorでの検証用の開始位置選択です。ゲーム内にワープ機能は追加していません。

## 元のマップですぐ遊ぶ

Playを停止し、**Tools → Girls Fall → Four Entrances → 5 - Play Original Map**。

元の `CandyKingdom_Area01_Graybox` を開き、そのマップでPlayを開始します。新しいマップを削除したり、Gitを戻したりする必要はありません。

元のSceneを開くだけなら **3 - Return To Original Map** を使います。

未保存のSceneがある場合は、安全のため停止します。必要な変更を先に保存してください。

## ファイル

- 元のScene：Assets/GirlsFall/Areas/CandyKingdom/Scenes/CandyKingdom_Area01_Graybox.unity
- 新しいScene：Assets/GirlsFall/Areas/CandyKingdom/FourEntrances/Scenes/CandyKingdom_FourEntrances.unity
- 設定：Assets/GirlsFall/Areas/CandyKingdom/FourEntrances/Data/FourEntranceSettings.asset
- バックアップ：Backups/FourEntrances_20261103_192038

元のSceneと参照アセットは変更せず、新規ファイルだけで作成しています。

## 再生成

設定を編集してから **1 - Build New Map**。新マップは元のGrayboxから再作成されます。新Scene上で手動変更した内容は、必要なら再生成前に別名保存してください。再生成前の新SceneもBackups/FourEntrancesRebuild_*へ保存します。

設定変更後は **4 - Validate New And Existing Routes** で到達確認してください。
