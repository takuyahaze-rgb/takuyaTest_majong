# 雀卓の画像

管理者画面で選べる雀卓の背景(1280×720 の JPEG)です。アプリでは `src/Mahjong.Web/wwwroot/images/tables/` に同じものを置いています。

- `green.jpg` 緑の羅紗 / `blue.jpg` 紺の羅紗 / `wine.jpg` ワインレッド / `pink.jpg` さくら色 / `black.jpg` 漆黒 … `tools/EffectGen` がグラデーションと細かいノイズで描いたもの
- `sunset.jpg` 夕暮れのデッキ(既定) … ヒロインモードの背景(`deck.jpg`)をぼかして暗くしたもの

作り直すとき: `dotnet run --project tools/EffectGen`(このフォルダにも書き出す)
