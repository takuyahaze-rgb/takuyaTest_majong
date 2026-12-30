# ヒロインのアイコン

管理者画面・URL 管理画面のヒロインの設定に出す、女の子の顔のアイコン(128×128 の PNG)です。アプリでは `src/Mahjong.Web/wwwroot/images/heroine/icons/` に同じものを置いています。

元の絵(`HerionImage/icon/icon_{名前}.png`)は丸の外が白く、丸の縁に色の線があるので、縁の線より内側の丸だけを切り抜き、丸の外は透明にしています。

作り直すとき: `dotnet run --project tools/ImagePrep -- --icons`(このフォルダにも書き出す)
