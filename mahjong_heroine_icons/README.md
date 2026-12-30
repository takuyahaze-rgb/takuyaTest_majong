# ヒロインとずんだもんのアイコン

管理者画面・URL 管理画面のヒロインの設定に出す女の子の顔のアイコンと、管理者が対局中の「詳細設定」で選んで自分の席の近くに出すアイコン(128×128 の PNG)です。アプリでは `src/Mahjong.Web/wwwroot/images/heroine/icons/` に同じものを置いています。

- 女の子(`rena`・`mitsuki`・`hiyori`・`miu`): 元の絵(`HerionImage/icon/icon_{名前}.png`)は丸の外が白く、丸の縁に色の線があるので、縁の線より内側の丸だけを切り抜き、丸の外は透明にしています。
- ずんだもん(`zundamon`): 立ち絵(`stamp/Zundamon/元画像（吹き出し加工OK）/zunmon030_こんにちは.png`)から顔のまわりを切り抜き、透明な背景に薄い緑を敷いて丸くしています。

作り直すとき: `dotnet run --project tools/ImagePrep -- --icons`(このフォルダにも書き出す)
