# EventTimeKeeper v1.1.0

EventTimeKeeper は PC 版 Beat Saber 用のアラーム機能付きストップウォッチです。選曲中もプレイ中も計測が続き、スタートから指定した時間が経つとアラームが鳴ります。ゲーム内パネルはメニューで操作でき、設定でプレイ中やポーズ中にも使えます。ゲームウインドウには経過時間を表示できます。

**[操作マニュアルを開く](docs/manual.md)**　｜　[アラームの設定](docs/manual.md#alarms)　｜　[配信での使い方](docs/manual.md#streaming)　｜　[困ったとき](docs/manual.md#help)　｜　[アンインストール](docs/manual.md#uninstall)

## 導入

[配布 ZIP をダウンロード](https://github.com/haseryuu0378/EventTimeKeeper/releases/download/v1.1.0/EventTimeKeeper-1.1.0.zip)　｜　[リリース一覧](https://github.com/haseryuu0378/EventTimeKeeper/releases)

導入には DLL と音声を同梱した `EventTimeKeeper-1.1.0.zip` を使ってください。GitHub の「Source code」には DLL と音声が含まれません。

Windows 版 Beat Saber 用の Mod です。

- **動作確認済み**　Beat Saber **1.40.8**、**1.44.1**
- **ビルドに使用した Mod**　[BSIPA](https://github.com/nike4613/BeatSaber-IPA-Reloaded) 4.3.6 と [BeatSaberMarkupLanguage（BSML）](https://github.com/monkeymanboy/BeatSaberMarkupLanguage) 1.12.5

1. BSIPA と BSML を導入し、ゲームを終了します。
2. 配布 ZIP を展開し、中の `Plugins` と `UserData` を `Beat Saber.exe` と同じ階層へコピーします。同梱音声を自分の音声に差し替えている場合は、同名のファイルを上書きしないでください。
3. ゲームを起動して、メインメニューの左前方、床の近くにあるパネルを確認します。

## 基本操作

![上段に Next 10:00 10min.mp3、中央に経過時間、右下に ON 3/3 を表示したゲーム内パネル](docs/images/panel.png)

上段の `Next 10:00 10min.mp3` は、計測開始から10分で `10min.mp3` が鳴ることを示します。右下の **ON 3/3** は、登録した3件すべてが有効という意味です。

| やりたいこと | パネルの操作 |
| --- | --- |
| 計測を始める・止める | **START** で開始、同じボタンの **STOP** で一時停止。再度 **START** で続きから再開します。 |
| アラームを鳴らす | 右端の **ALARM OFF** を押します。初期の3件が有効なら **ON 3/3** と表示されます。 |
| ゼロから計り直す | **STOP → RESET → START** の順に押します。同じアラームをもう一度使えます。 |
| 誤操作を防ぐ | 左下の **LOCK** でボタン操作をロックします。**UNLOCK** で解除します。 |
| パネルを動かす | 経過時間の右にある鍵を解除し、黄色に変わった時間表示をトリガーでつかんで移動します。離してから鍵を押すと固定できます。 |

**初期状態ではアラームの一括スイッチが OFF です。** ON にすると、開始から10分・12分・15分に音声が流れます。15分を過ぎても計測は続きます。時間だけ確認したい場合は OFF のまま使えます。

ボタンを大きく表示するには **Main → ゲーム内パネル → パネルサイズ (%)** を115%または130%にします。画像は130%、初期値は100%です。

## 設定を開く

メインメニュー左側の **MODS → EventTimeKeeper** を開きます。**Mod Settings** からも同じ設定を変更できます。

### Main

**次のアラームを表示** は初期設定で ON です。**アラームを鳴らす** を ON にすると、[パネルの上段](docs/manual.md#next-alarm)に次のアラームの設定時間と音声ファイル名が表示されます。

表示を切り替えるには、**Main** を下にスクロールし、**ゲーム内パネル** の **プレイ中** のすぐ下にある **次のアラームを表示** を使います。

曲の途中でも操作するには、**ゲーム内パネル → プレイ中** を ON にします。初期設定では **メニュー中** が ON、**プレイ中** が OFF です。曲をポーズしても計測は続くので、計測も止めたいときはパネルの **STOP** を押してください。

![Main のゲーム内パネル設定。メニュー中・プレイ中・次のアラームを表示が ON、パネルサイズが130%、配信カメラに表示が OFF、位置を固定が ON](docs/images/game-panel-settings.png)

ゲームウインドウに表示する経過時間は **ウインドウに時間を表示** で別に設定します。文字色や背景の見え方は [表示サンプル](docs/manual.md#window-style) で確認できます。

### アラーム

一覧上部の **アラームを鳴らす** は、Main の同名の設定とパネル右端のスイッチに連動します。各行の **ON / OFF** で鳴らすアラームを選び、中央の時間を押すと分・秒、音声、個別音量を変更できます。

下の例では10分の通知を切り、12分と15分にだけ音が鳴ります。

![10分をOFF、12分と15分をONにしたアラーム一覧](docs/images/alarms.png)

読み上げ3本とチャイム3種類の[計6種類の音](docs/manual.md#presets)を同梱しています。

好きな音声や効果音を使うには、`UserData\EventTimeKeeper` 直下に `.mp3`、`.wav`（PCM 推奨）、`.ogg`（Ogg Vorbis）のファイルを置きます。アラームの個別設定で **音声リロード** を押し、**アラーム音** からファイル名を選びます。

[ストップウォッチの使い方](docs/manual.md#stopwatch)　｜　[自分の音声を追加する](docs/manual.md#sounds)

## 音声クレジット

初期設定のアラーム音声（10分・12分・15分）には [AivisSpeech: まお](https://hub.aivis-project.com/aivm-models/a59cb814-0083-4369-8542-f51a29e72af7) を使用しています。

音声合成モデルのライセンスと関連ソフトウェアは [CREDITS.md](CREDITS.md) に記載しています。

## ライセンス

EventTimeKeeper © 2026 haseryuu0378

- **Mod 本体**（ソースコード・DLL）には [MIT ライセンス](LICENSE) を適用します。
- **同梱のアラーム音6本**（まおの読み上げ3本とチャイム3種類）には[音声の利用条件](AUDIO-LICENSE.md)を適用します。配信・動画で使用できます。音声単体での再配布は禁止します。

ゲーム本体と依存 Mod は配布 ZIP に含まれません。
