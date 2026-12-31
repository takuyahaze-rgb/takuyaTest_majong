# ページから離れたときに BGM を OFF にする(素材も CSS も無い動きだけの機能)

ページを閉じずに離れたとき(タブの切り替え・ほかのアプリに移った・画面を消した。PC でほかのウィンドウを押したときも)は BGM を止め、BGM のボタンも OFF にする。
戻ったら BGM のボタンを押せば流れる。離れただけなので、この端末に「OFF」は覚えない(開き直せば今までどおり流れる)。

- JavaScript は書かず、ブラウザに元からある関数だけを使う。BGM の `<audio>` に標準の `pause` を `handleEvent` として持たせ(`Object.defineProperty`)、その要素を document の `visibilitychange` と window の `blur` の受け手にする(`Components/SoundPlayer.razor` の `StopBgmWhenLeavingAsync`)
- スマホでは離れると C# の処理が止まることがあるので、止める動きはブラウザの中で済ませる。C# は流している部品の `pause` のイベントを受けて、画面に知らせる(`SoundBus.LeftPage`。自分で止めた・読み込み直した直後の 2 秒は除く)

## 見本

- `1_離れてBGMがOFFになったところ_PC.png`・`2_離れてBGMがOFFになったところ_スマホ横向き.png` … 離れたあと、キャラクター選択画面の「BGM」ボタンが OFF になったところ

確かめたのはパソコンのブラウザ(Playwright で window の blur を起こした)だけで、実機の iPhone・Android では確かめていない。
