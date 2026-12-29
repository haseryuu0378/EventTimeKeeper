# EventTimeKeeper 1.0.0

PC 版 Beat Saber で、イベントの持ち時間を計るストップウォッチです。曲のプレイ中も選曲中も計測が続きます。VR ではメニューから操作でき、PC 画面には経過時間だけを表示できます。

**[操作マニュアルを開く](docs/manual.md)**　｜　[アラームの設定](docs/manual.md#alarms)　｜　[配信での使い方](docs/manual.md#streaming)　｜　[困ったとき](docs/manual.md#help)

## 導入

[配布 ZIP をダウンロード](https://github.com/haseryuu0378/EventTimeKeeper/releases/download/v1.0.0/EventTimeKeeper-1.0.0.zip)　｜　[リリース一覧](https://github.com/haseryuu0378/EventTimeKeeper/releases)

導入には DLL と音声を同梱した `EventTimeKeeper-1.0.0.zip` を使ってください。GitHub の「Source code」には DLL と音声が含まれません。

対象は Windows 版 Beat Saber **1.40.8** です。ビルドには [BSIPA](https://github.com/nike4613/BeatSaber-IPA-Reloaded) 4.3.6 と [BeatSaberMarkupLanguage（BSML）](https://github.com/monkeymanboy/BeatSaberMarkupLanguage) 1.12.5 を使用しています。

1. BSManager で使うインスタンスに BSIPA と BSML を導入し、ゲームを終了します。
2. 配布 ZIP を展開し、中の `Plugins` と `UserData` を `Beat Saber.exe` と同じ階層へコピーします。更新する場合は先に[設定と音声をバックアップ](docs/manual.md#update)してください。
3. ゲームを起動して、メインメニューの左前方、床の近くにあるパネルを確認します。

## 基本操作

![ゲーム内パネルの位置固定用の鍵と、LOCK・START・RESET・ALARM OFF の4ボタン](docs/images/panel.png)

| やりたいこと | パネルの操作 |
| --- | --- |
| 計測を始める・止める | **START** で開始、同じボタンの **STOP** で一時停止。再度 **START** で続きから再開します。 |
| アラームを鳴らす | 右端の **ALARM OFF** を押します。初期の3件が有効なら **ON 3/3** と表示されます。 |
| 次の出演者に交代する | **STOP → RESET → START** の順に押します。時間と通知済みの状態がリセットされます。 |
| 誤操作を防ぐ | 左下の **LOCK** でボタン操作をロックします。**UNLOCK** で解除します。 |
| パネルを動かす | 右上の鍵を解除し、数字をトリガーでつかんで移動します。離してから鍵を押すと固定できます。 |

**初期状態ではアラームの一括スイッチが OFF です。** ON にすると、開始から10分・12分・15分に音声が流れます。15分を過ぎても計測は続きます。時間だけ確認したい場合は OFF のまま使えます。

ボタンを大きく表示するには **Main → パネルサイズ (%)** を115%または130%にします。画像は130%、初期値は100%です。

## 設定を開く

メインメニュー左側の **MODS → EventTimeKeeper** を開きます。**Mod Settings** からも同じ設定を変更できます。

- **Main** で全機能の ON/OFF、通知方法、音量、ゲーム内パネルや PC の表示を設定します。
- **アラーム** で各行を選び、分・秒、音声、個別音量、有効／無効を変更します。

[15分枠の運用例から順に読む](docs/manual.md#event)　｜　[自分の音声を追加する](docs/manual.md#sounds)

## 音声クレジット

初期設定のアラーム音声（10分・12分・15分）には [AivisSpeech: まお](https://hub.aivis-project.com/aivm-models/a59cb814-0083-4369-8542-f51a29e72af7) を使用しています。

音声合成モデルのライセンスと関連ソフトウェアは [CREDITS.md](CREDITS.md) に記載しています。

## ライセンス

EventTimeKeeper © 2026 haseryuu0378

- **Mod 本体**（ソースコード・DLL）には [MIT ライセンス](LICENSE) を適用します。
- **同梱 MP3 9本**には[音声の利用条件](AUDIO-LICENSE.md)を適用します。配信・動画で使用できます。音声単体での再配布は禁止します。

ゲーム本体、依存 Mod、Windows の通知音は配布 ZIP に含まれません。
