# 終局の画面(順位表)

対局が終わったときに出す順位表です。

## 見た目
- 金色の「終局」の見出しと、「あなたが 1 位!」(2 位以下は「あなたは N 位」)を出す。
- 1〜3 位にはメダル 🥇🥈🥉 と金・銀・銅の色を付け、1 位の札を光らせる。
- 点数は棒グラフでも見せる(いちばん多い人を 100%)。
- 札は 4 位から順に飛び出し、最後に 1 位が出る。
- 自分が 1 位なら紙吹雪が降る。自分の札は水色の枠で囲む。

画像や音のファイルは使わず、CSS とメダルの絵文字だけで作っている。

## 見本
- `final_1600x900.png` … パソコンの横長の画面
- `final_844x390.png` … スマホの横向きの画面
- `final_844x390_appearing.png` … 出てくる途中(札が順に飛び出しているところ)

## プログラムの場所
- `src/Mahjong.Web/Components/FinalResultView.razor` … 順位表の部品
- `src/Mahjong.Web/wwwroot/css/app.css` の「終局の順位表(FinalResultView)」… 見た目と動き
- `tests/Mahjong.Web.Tests/FinalResultViewTests.cs` … メダルと棒の長さのテスト
- 設計書: `docs/design.md` の「終局の順位表」
