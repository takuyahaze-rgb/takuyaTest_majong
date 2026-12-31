# 対局中のスタンプ(仮の画像)

対局画面の右上の 💬 ボタンから選んで出すスタンプの画像です。いまは文字だけの仮のスタンプです。

- アプリで使う場所: `src/Mahjong.Web/wwwroot/images/stamps/{ID}.png`(このフォルダと同じもの)
- スタンプの一覧(ID・文字・色・並び順): `src/Mahjong.Web/Game/Stamps.cs`
- 作り直し: 麻雀フォルダで `dotnet run --project tools/EffectGen -- --stamps`(このフォルダとアプリの両方に書き出す)

| ID | 文字 |
|---|---|
| hello | よろしく！ |
| nice | ナイス！ |
| thanks | ありがとう |
| sorry | ごめんね |
| yay | やったー！ |
| oops | えぇ… |
| fight | がんばる！ |
| gg | おつかれさま |

## 絵のスタンプに差し替えるとき

同じ名前の透過 PNG(正方形でなくてもよい。縦横の比を保って 14cqh の枠に収める)を、このフォルダと `wwwroot/images/stamps/` の両方に置きます。
スタンプを増やすときは `Stamps.cs` の一覧に足します(ID は英小文字・数字・_ だけ)。
差し替えたあとに `-- --stamps` を動かすと仮の画像で上書きするので注意してください。

## 動き

- 選ぶと、出した人の席の近くに 3 秒出ます(`Stamps.ShowMs`)。続けて出せるのは 4 秒あとから(`Stamps.CooldownMs`)。
- 通常・ヒロイン・対戦のどのモードでも出せます。対戦では部屋の全員の画面に出ます(対戦サーバーも 4 秒の間を守らせる)。CPU は出しません。

## キャラクタースタンプ(絵と声)

キャラクタースタンプの素材は、麻雀フォルダ直下の `stamp/{キャラ}/` にあります(このフォルダではありません)。

- 絵: `stamp/Rena/rena_stamp_1.png` など(スマホに合う 370×320 の方を使う。`_large` は使わない)
- 声: `stamp/Rena/voice/001_….wav` など(番号が絵の番号と同じもの)
- 絵は `dotnet run --project tools/EffectGen -- --stamps` で `wwwroot/images/stamps/{キャラ}_{番号}.png` に、声は前後の無音を削るので `dotnet run --project tools/VoiceGen -- --voicevox` で `wwwroot/sounds/stamps/{キャラ}_{番号}.wav` に写す
- 使えるかは管理者画面の「スタンプ」で 1 つずつ選ぶ(URL の `stamps=`)。足すときは `Stamps.cs` の一覧にも足す

## 一覧の見た目(見本)

- `一覧_吹き出し_PC.png` … 1 ページ目の吹き出しのスタンプ(4 列 × 2 段。押しやすいよう 16cqh)
- `一覧_キャラ_スマホ横向き.png` … 2 ページ目のキャラクタースタンプ(1 段に 3 個まで。4 個目からは次の段)
- 一覧が鳴き・リーチのポップアップにかかるときは、ポップアップの方を上に出す
