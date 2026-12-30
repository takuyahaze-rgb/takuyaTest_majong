# 掛け声・役の声・警告音

`tools/VoiceGen` が Windows の日本語音声合成(Haruka)の声に短い効果音を重ねて作った音です。アプリでは `src/Mahjong.Web/wwwroot/sounds/` に同じものを置いています(声を「標準」にしたときに使う)。

- `calls/` … リーチ・チー・ポン・カン・ロン・ツモ・流局・バトルスタートの掛け声
- `yaku/` … 役の読み上げ(点数計算の演出で使う。ファイル名は役の ID)
- `alerts/` … 対戦モードの持ち時間の警告音(`time_alert.wav` 持ち時間を使い始めたとき、`time_tick.wav` 残り 10 秒からの秒読み)

作り直すとき: `dotnet run --project tools/VoiceGen`(警告音だけなら `-- --alerts`、役 1 つだけなら `-- --only {ID}`。どれもこのフォルダにも書き出す)
