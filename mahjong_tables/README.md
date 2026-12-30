# 雀卓の画像

管理者画面で選べる雀卓の背景(1280×720 の JPEG)です。アプリでは `src/Mahjong.Web/wwwroot/images/tables/` に同じものを置いています。

- `green.jpg` 緑の羅紗 / `blue.jpg` 紺の羅紗 / `wine.jpg` ワインレッド / `pink.jpg` さくら色 / `black.jpg` 漆黒 … `tools/EffectGen` がグラデーションと細かいノイズで描いたもの
- `sunset.jpg` 夕暮れのデッキ(既定) … ヒロインモードの背景(`deck.jpg`)をぼかして暗くしたもの
- そのほかの JPEG(`snow_park.jpg` など 20 種類) … このフォルダに置いた元の絵(PNG)を、絵が分かる程度に弱くぼかして暗くしたもの(牌が見やすいように)

| 元の絵 | JPEG | 管理者画面の名前 |
|---|---|---|
| daily_1_park_full.png | snow_park.jpg | 雪の公園 |
| hatsuhinode_jinja_umi_kaku.png | sunrise_sea.jpg | 初日の出の海 |
| hatsuhinode_yokogao_unkai.png | sunrise_fuji.jpg | 初日の出と富士山 |
| hatsuhinode_yokogao_yuki.png | sunrise_snow.jpg | 初日の出と雪の雲海 |
| iidabashi_day_full.png | station_day.jpg | 雪の駅前(昼) |
| iidabashi_dusk_full.png | station_dusk.jpg | 雪の駅前(夕方) |
| shinjuku_1_夕焼け.png | city_sunset.jpg | 夕焼けのビル街 |
| shinjuku_2_ネオン街.png | neon.jpg | ネオン街 |
| shinjuku_3_桜の庭園.png | sakura_garden.jpg | 桜の庭園 |
| snow_2_sunset_full.png | snowfield_sunset.jpg | 雪原の夕暮れ |
| snow_3_night_full.png | kamakura_night.jpg | かまくらの夜 |
| split_memories_1〜6.png | memories_1〜6.jpg | 思い出 1〜6 |
| ちび4人_虹の空の楽園.png | rainbow_paradise.jpg | 虹の空の楽園 |
| ちび4人_夜の草原.png | night_meadow.jpg | 夜の草原 |
| 桜と灯籠の夕映えデッキ.png | lantern_deck.jpg | 桜と灯籠のデッキ |

作り直すとき: `dotnet run --project tools/EffectGen`(全部)、または `dotnet run --project tools/EffectGen -- --tables`(雀卓だけ。このフォルダにも書き出す)

絵を足すとき: このフォルダに PNG を置き、`tools/EffectGen/Tables.cs` の `Photos` と `src/Mahjong.Web/Game/TableSettings.cs` の一覧に足してから、上のコマンドで作る。
