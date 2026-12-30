# ずんだもんルート(ヒロインモードのゲスト)の素材

ヒロインモードにゲストとして出る「ずんだもん」の絵と声です。恋愛の相手ではなく、ハート 5 個で「相棒認定」の場面になります。
セリフは `HerionImage/ずんだもん シナリオ.txt` のとおりで(相棒認定のセリフは、声と絵に合わせて 7 行に分ける)、アプリでは `src/Mahjong.Web/Game/Heroine.cs` の `zundamon` にまとめています。

## images/

| ファイル | アプリでの置き場所 | 使う所 |
| --- | --- | --- |
| `zundamon.jpg` | `wwwroot/images/heroine/girls/zundamon.jpg` | 顔のアイコン(選択画面・紹介画面・対局中の女の子の欄・アルバムのタブ) |
| `zundamon_aibou_1〜5.jpg` | `wwwroot/images/heroine/confession/zundamon_1〜5.jpg` と `specials/zundamon_3〜7.jpg` | 相棒認定の場面の挿絵と、特別な画像 3〜7 |
| `zundamon_1.jpg` | `wwwroot/images/heroine/specials/zundamon_1.jpg` | 特別な画像 1(ずんだ餅のソフトクリーム) |
| `zundamon_2.jpg` | `wwwroot/images/heroine/specials/zundamon_2.jpg` | 特別な画像 2(ピース) |

相棒認定の場面の絵は `HerionImage/Zundamon/zundamon_aibou_{1〜5}.png`(用意してもらった絵)から、顔と特別な画像 1・2 はキャラクタースタンプの立ち絵(`stamp/Zundamon/`)から作ります。
`dotnet run --project tools/ImagePrep -- --zundamon` で作り直すと、アプリとこのフォルダの両方に書き出します。

場面ごとの絵(`HerionImage/Zundamon/相棒認定 画像とボイスの対応.txt` のとおり):

| 絵 | 場面 |
| --- | --- |
| 1 包みを隠して立つ | 地の文 2 つ、「先輩、ちょっといいのだ？ 大事な話があるのだ。」 |
| 2 慣れっこなのだ | 「ボク、いいことを言っても、だいたい誰も聞いてないのだ。」「もう慣れっこなのだ。」 |
| 3 嬉しかったのだ | 「でも先輩は、ちゃんとこっちを見て、うなずいてくれたのだ。」「……あれ、すごく嬉しかったのだ。」 |
| 4 はんぶんこ | (包みの中身は、ずんだ餅がふたつ。)「だから、はんぶんこなのだ。相棒のしるしなのだ！」 |
| 5 緑一色の約束 | 「いつか緑一色を上がったら、一番に先輩に見せるのだ。約束なのだ！」 |

## 声のそろえ方

アプリで使う声は、セリフの文とまったく同じ声です。どのファイルを使うかは `voice/セリフと声.txt`(対応表)に書いてあります。

- そろえる: VOICEVOX を起動して `dotnet run --project tools/VoiceGen -- --voicevox-heroine zundamon`。セリフごとに同じ文を読ませた声を作り、用意してもらった声(`HerionImage/Zundamon/voice/`)か、前に作った声(`HerionImage/ZundamonVoice/`)に同じものがあればそれを使い、無ければ新しく作って `voice/` に置きます。シナリオを直したら、`Heroine.cs` の文を直してからこれを実行します
- アプリに写す: `dotnet run --project tools/VoiceGen -- --voicevox`(対応表のとおり `wwwroot/sounds/voices/zundamon/zundamon/` に、前後の無音を削って写します)

いまの割り当て: 相棒認定のセリフ 1〜6 とハート 5 の一言は用意してもらった声(`voice_app/`)、ほかは VOICEVOX で作った声(`voice/`)です。相棒認定のセリフ 7 は、「緑一色」を「リューイーソー」と読ませた声にしています(用意してもらった 014 は「ミドリイッショク」と読んでいるため)。

## voice_app/

用意してもらった VOICEVOX のずんだもん(ノーマル)の声(`HerionImage/Zundamon/voice/` の写し。`-- --voicevox` で写します)。

## voice/

`--voicevox-heroine zundamon` で作った声(`HerionImage/ZundamonVoice/` と同じもの)と、対応表 `セリフと声.txt`。

- 標準の声(Windows の音声合成)は `dotnet run --project tools/VoiceGen -- --heroine-standard zundamon` で作ります(`wwwroot/sounds/heroine/zundamon_*.wav`・`sounds/confession/zundamon_*.wav`。このフォルダには置きません)

クレジット: VOICEVOX:ずんだもん。公開する前に、東北ずん子・ずんだもんプロジェクトのキャラクター利用の手引き(https://zunko.jp/guideline.html)と、VOICEVOX・ずんだもんの音声の利用規約を確かめてください。
