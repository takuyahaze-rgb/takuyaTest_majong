# 天野 ひよりルート(おでかけモード)の素材

おでかけモードの幼なじみ「天野 ひより」の告白の場面の絵・特別な画像と、セリフの声です。ずんだもんルート(`mahjong_zundamon_route/`)と同じ形にそろえています。
セリフはアプリでは `src/Mahjong.Web/Game/Heroine.cs` の `hiyori` にまとめています(告白セリフ 9 行と、途中の地の文 3 つ)。

## images/

元の絵は `HerionImage/HiyoriAmano/split_hiyori_{3〜14}.png`(用意してもらった絵)です。
`dotnet run --project tools/ImagePrep -- --hiyori` で作り直すと、アプリとこのフォルダの両方に書き出します(幅 700 以下の JPEG)。

| ファイル | アプリでの置き場所 | 使う所 |
| --- | --- | --- |
| `hiyori_3〜8.jpg` | `wwwroot/images/heroine/confession/hiyori_3〜8.jpg` と `specials/hiyori_3〜8.jpg` | 告白の場面の挿絵(「神社に咲く告白の瞬間」の 6 コマ。2×3 を左上から右へ)と、特別な画像 |
| `hiyori_9〜14.jpg` | `wwwroot/images/heroine/specials/hiyori_9〜14.jpg` | 特別な画像(「神社で出会う彼女の六つの表情」の 6 コマ) |

特別な画像は 3〜14 と、前からある 2 の 13 枚です(`Heroine.SpecialNumbers`)。

**告白の画像はあとで完成版に差し替える予定です。** 差し替えるときは `HerionImage/HiyoriAmano/split_hiyori_{3〜8}.png` を同じ名前で置き換えて、`tools/ImagePrep -- --hiyori` を実行し直してください。場面の並びを変えるときは `Heroine.cs` の `ConfessionSceneNumbers` を直します。

場面ごとの絵(`ConfessionSceneNumbers = [3, 3, 4, 5, 7, 6, 5, 7, 6, 8]`。呼び出しの地の文と告白セリフ 9 行に 1 つずつ。途中の地の文は、そのあとのセリフと同じ絵):

| 場面 | 絵 |
| --- | --- |
| (地の文)麻雀の対局が終わったあと…… | 3 話しかける |
| 1「ねえ、ちょっとだけ時間ある?」 | 3 話しかける |
| 2「私たちって、小さい頃からずーっと一緒だったよね。……」 | 4 笑う |
| 3「だからかな。……気づくのが遅くなっちゃった。」 | 5 胸に手を当てる |
| 4「私ね、昔からあなたといる時間が一番好きだったんだよ?」 | 7 袖をつかむ |
| 5「……でも最近、ほかの女の子と楽しそうにしてるのを見ると……」 | 6 顔を隠す |
| 6「幼なじみだからって、ずっと隣にいられるわけじゃないもんね。」 | 5 |
| 7「ねえ。これからは幼なじみとしてだけじゃなくて……」 | 7 |
| 8「私、あなたのことが大好き。」 | 6 照れて顔を隠す |
| 9「だから……これからもずっと、私の隣にいてね?」 | 8 肩に寄りかかる(ご褒美の画面も) |

## voice/

声は VOICEVOX の春日部つむぎ(ノーマル)で、元のファイルは `HerionImage/HiyoriVoice/` です。どのファイルがどのセリフかは `voice/セリフと声.txt` のとおり。
`dotnet run --project tools/VoiceGen -- --voicevox` で、セリフの文とまったく同じ声を `wwwroot/sounds/voices/tsumugi/hiyori/`(`intro`・`select`・`reaction_1〜5`・`confession_1〜9`)に写し、このフォルダにも元の声を保管します。
標準の声(Windows の音声合成)を選んだときの声は `dotnet run --project tools/VoiceGen -- --heroine-standard hiyori` で作ります(`sounds/heroine/hiyori_*`・`sounds/confession/hiyori_1〜9.wav`)。

## スタンプ・アイコンの配布

- スタンプ: 告白されると、ひよりのキャラクタースタンプ 4 つ(`hiyori_1〜4`。絵と声は `stamp/Hiyori/`)がもらえ、その端末ではどのモードの対局でも使えます(`Heroine.RewardStamps`)。
- アイコン: 好感度が 1 以上になると、ひよりの顔のアイコン(`wwwroot/images/heroine/icons/hiyori.png`)が手に入り、対局中に自分のアイコンとして選べます(`HeroineCatalog.EarnedIcons`)。

## screenshots/

告白の場面(呼び出し・途中・最後)、ご褒美の画面(スタンプと特別な画像)、アルバム、対戦モードのスタンプの一覧の見本です(幅 390 のスマホの大きさ)。
