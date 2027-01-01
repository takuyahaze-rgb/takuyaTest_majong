# 勝敗の一言の声(おでかけモード)

おでかけモードの局の結果で、ヒロインが言う一言の声です。月城 玲奈・天野 ひより・ずんだもん・水無瀬 冬華・未羽(妹)に 5 つずつあり、ランダムに 1 つ流します(前の局と同じ一言は続けません)。

- **負けたとき**: 自分以外が和了した局(`Heroine.LossLines`。アプリの声は `loss_1〜5.wav`)
- **好感度 MAX で勝ったとき**: 好感度がすでにハート 5 個(告白済みも)のときに自分が和了した局。ハート 5 個の一言の代わりに言う(`Heroine.MaxWinLines`。アプリの声は `win_1〜5.wav`)

ハートがちょうど 5 個になった局は、これまでどおりハート 5 個の一言と告白の前触れです。流局のときは何も言いません。
声は VOICEVOX の声(玲奈は四国めたん、ひよりは春日部つむぎ、ずんだもんはずんだもん、冬華は冥鳴ひまり、未羽は猫使ビィ)を選んでいるときだけ流れます(ハートの一言と同じで、標準の声にはありません)。

## フォルダ

| フォルダ | 声 | アプリでの置き場所 |
| --- | --- | --- |
| `Rena/` | 四国めたん(あまあま) | `wwwroot/sounds/voices/metan/rena/` |
| `Hiyori/` | 春日部つむぎ(ノーマル) | `wwwroot/sounds/voices/tsumugi/hiyori/` |
| `Zundamon/` | ずんだもん(ノーマル) | `wwwroot/sounds/voices/zundamon/zundamon/` |
| `Mitsuki/` | 冥鳴ひまり(ノーマル。水無瀬 冬華) | `wwwroot/sounds/voices/himari/mitsuki/` |
| `Miu/` | 猫使ビィ(ノーマル。未羽(妹)) | `wwwroot/sounds/voices/bii/miu/` |

元の声は `HerionImage/{名前}Voice/勝敗ボイス/` に置いてあり、どのファイルがどのセリフかは各フォルダの `セリフと声.txt` のとおりです。
`dotnet run --project tools/VoiceGen -- --voicevox` で、セリフの文とまったく同じ声を前後の無音を削ってアプリに写し、このフォルダにも元の声を保管します。
セリフの文はアプリでは `src/Mahjong.Web/Game/Heroine.cs` の各ヒロインの `LossLines`・`MaxWinLines` にあります。

## screenshots/

局の結果に出た一言の見本です(1280×800 の画面。小さいスマホでは結果の画面を下へスクロールすると見えます)。
