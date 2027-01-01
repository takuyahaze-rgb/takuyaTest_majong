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

**まだ用意していないもの**
- 告白の場面の絵: いまは特別な画像の 1 枚目(前からある絵 `specials/mitsuki_2.jpg`)をどの場面にも出します。絵ができたら、ひよりと同じように `tools/ImagePrep` に書き出しを足し、`Heroine.cs` の `ConfessionSceneNumbers`・`SpecialNumbers` を決めます。
- スタンプ: 声(`stamp/Mitsuki/voice/`)と文言(`stamp/Mitsuki/スタンプの文言.txt`)はあります。絵ができたら `Stamps.cs` に足し、`RewardStamps` に入れます。
- 顔のアイコン・立ち絵は、前からある絵のままです。

## screenshots/

選択画面・紹介画面・告白の呼び出しの見本です(幅 390 のスマホの大きさ)。
