# スコアシートの演出(ペンで記録・合計の発表・総合 1 位)

対戦で同じ部屋の 2 戦目からの終局のあとに出す「スコアシート」(`mahjong_score_book/`)を開いたときの演出です。

1. ペンが今回の対局の行を左から右へ通り、ペンが通った列から(1P から順に)今回の点が書かれます(1 列 0.7 秒)。
2. ペンが通り終わると、合計の欄を **低い順に 1 秒ごと** に、発表の音と共に出します(同じ点なら左の列から)。
3. 全員の合計を出した 1 秒あとに、「👑 現在総合1位は〇〇です!」をファンファーレと共に出します(同じ点なら「A・B」のように全員)。

- 音は「声・効果音」が OFF のときは鳴らしません。
- 保存する画像・PDF には演出を付けません(全部書いた状態)。
- 動きを減らす設定(`prefers-reduced-motion`)の端末では、ペンを出さず、すぐに表示します。

## 素材

- `sounds/sheet_reveal.wav` … 合計を 1 人ずつ出すときの発表の音(明るい「ジャン!」。約 0.6 秒)
- `sounds/sheet_top.wav` … 「現在総合1位は〇〇です!」を出すときのファンファーレ(約 1.9 秒)
- アプリでは `src/Mahjong.Web/wwwroot/sounds/se/` に同じものを置いています。`tools/EffectGen -- --sheet` で作り直すと、両方に書き出します。

## 作り

- 表の SVG: `src/Mahjong.Web/Game/ScoreBook.cs` の `ToSvg(animate: true)`(ペンの絵と、点・合計の要素ごとの出す時刻 animation-delay を書く)
- 動き: `src/Mahjong.Web/wwwroot/css/app.css` の `.sheet-pen`・`.sheet-ink`・`.sheet-total`・`.score-book-leader`
- 音と「1位」の時刻: `src/Mahjong.Web/Components/ScoreBookView.razor`(`ScoreBook.TotalSeconds`・`LeaderSeconds` に合わせて鳴らす)

## 見本(screenshots/)

- `1_ペンが記録しているところ.png`
- `2_総合1位の発表.png`
- `3_スマホ.png`
