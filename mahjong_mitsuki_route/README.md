# 水無瀬 冬華ルート(おでかけモード)の素材

おでかけモードの「水無瀬 冬華」(みなせ ふゆか。毒舌な麻雀のライバル。26 歳)の声と見本です。前は「白河 美月」だった子で、好感度を引き継ぐため ID は前と同じ `mitsuki` のままです。
設定とセリフは `HerionImage/ヒロイン プロフィール_変更版.txt` の【2】のとおりで、アプリでは `src/Mahjong.Web/Game/Heroine.cs` の `mitsuki` にまとめています。天野 ひより(`mahjong_hiyori_route/`)と同じ作りです。

## voice/

声は VOICEVOX の冥鳴ひまり(ノーマル)で、元のファイルは `HerionImage/MitsukiVoice/` です。どのファイルがどのセリフかは `voice/セリフと声.txt` のとおり。
`dotnet run --project tools/VoiceGen -- --voicevox` で、セリフの文とまったく同じ声を `wwwroot/sounds/voices/himari/mitsuki/`(`intro`・`select`・`reaction_1〜5`・`confession_1〜6`)に写し、このフォルダにも元の声を保管します。
負けたとき・好感度 MAX で勝ったときの一言の声(`loss_1〜5`・`win_1〜5`)は `mahjong_win_lose_voice/Mitsuki/` に保管しています。
標準の声(Windows の音声合成)は `dotnet run --project tools/VoiceGen -- --heroine-standard mitsuki` で作ります。

同じ声の掛け声・役の声(声の ID `himari`)は、`mahjong_effects/voice/`・`mahjong_yaku_effects/voice/` の「冥鳴ひまり_ノーマル（水無瀬冬華）」です。

## 告白「ノートの最後のページ」

呼び出しの地の文 2 つのあと、セリフ 6 行。途中に地の文が 2 つ入ります(ノートを開く、手を握り返す)。

場面ごとの絵(`ConfessionSceneNumbers = [3, 4, 3, 4, 5, 6, 7, 8]`。「銀髪少女の桜色告白譚」の 6 コマ。途中の地の文は、そのあとのセリフと同じ絵):

| 場面 | 絵 |
| --- | --- |
| (地の文)対局のあと。……冬華だけが席を立とうとしない。 | 3 頬づえをついて話しかける |
| (地の文)窓の外では、雪が静かに降り始めている。 | 4 振り向いて笑う |
| 1「……少し、時間をもらえるかしら。」 | 3 |
| 2「これは、あなたとの対局の記録。……」 | 4 |
| 3「……なのに、気づいたら、……書いていたの。」 | 5 照れて笑う |
| 4「原因を、ずっと考えていたわ。……」 | 6 胸に手を当てて寄りかかる |
| 5「あなたが好きよ。……」 | 7 手を差し出す |
| 6「……もう、離さないわ。……」 | 8 肩に寄りそう(ご褒美の画面も) |

## images/

元の絵は `HerionImage/HuyukaMinase/` の 6 コマの絵 4 枚です。`dotnet run --project tools/ImagePrep -- --fuyuka` で、コマの間の白い線を探して切り分け(`HerionImage/HuyukaMinase/split_mitsuki_{3〜26}.png`。元の絵は残す)、アプリとこのフォルダに書き出します(幅 700 以下の JPEG)。

| 番号 | 元の絵 | 使う所 |
| --- | --- | --- |
| 3〜8 | 銀髪少女の桜色告白譚(2×3) | 告白の場面の挿絵(`confession/mitsuki_3〜8.jpg`)と特別な画像 |
| 9〜14 | 水無瀬冬華、六つの恋模様(2×3) | 特別な画像 |
| 15〜20 | 銀髪少女の冬景色ロマンス六景(3×2) | 特別な画像 |
| 21〜26 | e9ebb3f1-….png(雀荘とノート。3×2) | 特別な画像 |

特別な画像は 3〜26 と、前からある 2 の 25 枚です(`Heroine.SpecialNumbers`)。告白の絵を差し替えるときは、元の絵を同じ名前で置き換えて `--fuyuka` を実行し直します。

## スタンプ

告白されると、冬華のキャラクタースタンプ 4 つ(`mitsuki_1〜4`)がもらえ、その端末ではどのモードの対局でも使えます(`Heroine.RewardStamps`)。
絵は `tools/ImagePrep -- --fuyuka` が、上のコマから作ります(ひよりのスタンプと同じ形: コマを角の丸い四角に切り抜き、上に 2 行の文字、白いフチ、星の飾り。文字は HG創英角ポップ体、強調する言葉はピンク)。
`stamp/Mitsuki/mitsuki_stamp_{番号}.png`(370×320)と `_large.png`(740×640)に書き出し、同じものを `HerionImage/Stamp/` にも置きます。アプリには `tools/EffectGen -- --stamps` で写し、声(`stamp/Mitsuki/voice/`)は `tools/VoiceGen -- --voicevox` で写します。

| スタンプ | 文言 | 使うコマ |
| --- | --- | --- |
| 1 | 受けて立つわ! | 21 雀卓で頬づえ |
| 2 | ……やるじゃない。 | 17 横目で見る |
| 3 | 勘違いしないで。 | 24 ノートを読みながら口元を隠す |
| 4 | 次は、負けないわよ。 | 25 まっすぐこちらを見る |

顔のアイコン・立ち絵は、前からある絵のままです。

## screenshots/

選択画面・紹介画面・告白の場面・ご褒美の画面(スタンプと特別な画像)・対戦のスタンプの一覧の見本です(幅 390 のスマホの大きさ)。
