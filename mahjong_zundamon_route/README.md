# ずんだもんルート(ヒロインモードのゲスト)の素材

ヒロインモードにゲストとして出る「ずんだもん」の絵と声です。恋愛の相手ではなく、ハート 5 個で「相棒認定」の場面になります。
セリフは `HerionImage/ずんだもん シナリオ.txt` に合わせ、アプリでは `src/Mahjong.Web/Game/Heroine.cs` の `zundamon` にまとめています。

## images/

| ファイル | アプリでの置き場所 | 使う所 |
| --- | --- | --- |
| `zundamon.jpg` | `wwwroot/images/heroine/girls/zundamon.jpg` | 顔のアイコン(選択画面・紹介画面・対局中の女の子の欄・アルバムのタブ) |
| `zundamon_1.jpg` | `wwwroot/images/heroine/specials/zundamon_1.jpg` | 特別な画像 1(ずんだ餅のソフトクリーム。相棒認定の場面の絵にも使う) |
| `zundamon_2.jpg` | `wwwroot/images/heroine/specials/zundamon_2.jpg` | 特別な画像 2(ピース) |

元の絵はキャラクタースタンプの立ち絵(`stamp/Zundamon/`)で、`dotnet run --project tools/ImagePrep -- --zundamon` で作り直すと、アプリとこのフォルダの両方に書き出します。

## voice/

VOICEVOX のずんだもん(ノーマル)の声です。番号の順に、自己紹介・選んだとき・ハートの一言 1〜5・負けたとき・相棒認定のセリフ 1〜5。

- 作る: VOICEVOX を起動して `dotnet run --project tools/VoiceGen -- --voicevox-heroine zundamon`(`HerionImage/ZundamonVoice/` とこのフォルダに置きます。すでにあるセリフは作り直しません。作り直したいセリフはファイルを消してから実行します)
- アプリに写す: `dotnet run --project tools/VoiceGen -- --voicevox`(`wwwroot/sounds/voices/zundamon/zundamon/` に、前後の無音を削って写します)
- 標準の声(Windows の音声合成)は `dotnet run --project tools/VoiceGen -- --heroine-standard zundamon` で作ります(`wwwroot/sounds/heroine/zundamon_*.wav`・`sounds/confession/zundamon_*.wav`。このフォルダには置きません)

クレジット: VOICEVOX:ずんだもん。公開する前に、東北ずん子・ずんだもんプロジェクトのキャラクター利用の手引き(https://zunko.jp/guideline.html)と、VOICEVOX・ずんだもんの音声の利用規約を確かめてください。
