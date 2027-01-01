# 未羽(妹)ルート(おでかけモード)の素材

おでかけモードの「未羽（妹）」(みう。引っ込み思案でお兄ちゃんが大好きな実の妹。20 歳)の声と見本です。前は「望月 美羽」だった子で、好感度を引き継ぐため ID は前と同じ `miu` のままです。苗字は公開しません。
設定とセリフは `HerionImage/ヒロイン プロフィール_変更版.txt` の【4】のとおりで、アプリでは `src/Mahjong.Web/Game/Heroine.cs` の `miu` にまとめています。天野 ひより(`mahjong_hiyori_route/`)と同じ作りです。

実の妹なので恋愛の相手ではありません。ハート 5 個の場面は告白ではなく「妹の本音」(`Heroine.BondName`。家族への感謝の場面)で、アルバム・紹介画面・管理者の設定などの文字もこの呼び方になります。

## voice/

声は VOICEVOX の猫使ビィ(ノーマル)で、元のファイルは `HerionImage/MiuVoice/` です。どのファイルがどのセリフかは `voice/セリフと声.txt` のとおり(ファイル名には前の表記「美優」が残っていますが、対応表で正しいセリフに合わせています)。
`dotnet run --project tools/VoiceGen -- --voicevox` で、セリフの文とまったく同じ声を `wwwroot/sounds/voices/bii/miu/`(`intro`・`select`・`reaction_1〜5`・`confession_1〜5`)に写し、このフォルダにも元の声を保管します。
負けたとき・好感度 MAX で勝ったときの一言の声(`loss_1〜5`・`win_1〜5`)は `mahjong_win_lose_voice/Miu/` に保管しています。
標準の声(Windows の音声合成)は `dotnet run --project tools/VoiceGen -- --heroine-standard miu` で作ります。

同じ声の掛け声・役の声(声の ID `bii`)は、`mahjong_effects/voice/`・`mahjong_yaku_effects/voice/` の「猫使ビィ_ノーマル（美優）」です(フォルダ名は前の表記のまま)。

## 妹の本音「お兄ちゃんの前に出て」

呼び出しの地の文 2 つのあと、セリフ 5 行。4 行目の前に地の文が 1 つ入ります(大きく息を吸って顔を上げる)。

**まだ用意していないもの**
- 妹の本音の場面の絵: いまは特別な画像の 1 枚目(前からある絵 `specials/miu_1.jpg`)をどの場面にも出します。絵ができたら、ひよりと同じように `tools/ImagePrep` に書き出しを足し、`Heroine.cs` の `ConfessionSceneNumbers`・`SpecialNumbers` を決めます。
- スタンプ: 声(`stamp/Miu/voice/`)と文言(`stamp/Miu/スタンプの文言.txt`)はあります。絵ができたら `Stamps.cs` に足し、`RewardStamps` に入れます。
- 顔のアイコン・立ち絵は、前からある絵のままです。

## screenshots/

選択画面・紹介画面・妹の本音の呼び出しの見本です(幅 390 のスマホの大きさ)。
