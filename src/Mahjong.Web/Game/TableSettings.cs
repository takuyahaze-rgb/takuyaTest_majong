namespace Mahjong.Web.Game;

/// <summary>雀卓の見た目 1 種類。</summary>
/// <param name="Id">URL の table= に書く値。</param>
/// <param name="Name">管理者画面に出す名前。</param>
/// <param name="Image">卓の画像(wwwroot からの相対パス)。tools/EffectGen・tools/ImagePrep で作る。</param>
public sealed record TableStyle(string Id, string Name, string Image);

/// <summary>
/// 雀卓の画像。管理者画面でモードごとに選び、遊ぶ URL の ?table=… に入れる。
/// 指定が無い・知らない値なら夕暮れのデッキ。
/// </summary>
public static class TableSettings
{
    /// <summary>選べる雀卓(管理者画面に並べる順)。</summary>
    public static readonly IReadOnlyList<TableStyle> All =
    [
        new("green", "緑の羅紗", "images/tables/green.jpg"),
        new("blue", "紺の羅紗", "images/tables/blue.jpg"),
        new("wine", "ワインレッド", "images/tables/wine.jpg"),
        new("pink", "さくら色", "images/tables/pink.jpg"),
        new("black", "漆黒", "images/tables/black.jpg"),
        new("sunset", "夕暮れのデッキ", "images/tables/sunset.jpg"),
        // 素材フォルダ mahjong_tables/ の絵から作ったもの(tools/EffectGen -- --tables。一覧は tools/EffectGen/Tables.cs の Photos と合わせる)
        new("snow_park", "雪の公園", "images/tables/snow_park.jpg"),
        new("sunrise_sea", "初日の出の海", "images/tables/sunrise_sea.jpg"),
        new("sunrise_fuji", "初日の出と富士山", "images/tables/sunrise_fuji.jpg"),
        new("sunrise_snow", "初日の出と雪の雲海", "images/tables/sunrise_snow.jpg"),
        new("station_day", "雪の駅前(昼)", "images/tables/station_day.jpg"),
        new("station_dusk", "雪の駅前(夕方)", "images/tables/station_dusk.jpg"),
        new("city_sunset", "夕焼けのビル街", "images/tables/city_sunset.jpg"),
        new("neon", "ネオン街", "images/tables/neon.jpg"),
        new("sakura_garden", "桜の庭園", "images/tables/sakura_garden.jpg"),
        new("snowfield_sunset", "雪原の夕暮れ", "images/tables/snowfield_sunset.jpg"),
        new("kamakura_night", "かまくらの夜", "images/tables/kamakura_night.jpg"),
        new("memories_1", "思い出 1", "images/tables/memories_1.jpg"),
        new("memories_2", "思い出 2", "images/tables/memories_2.jpg"),
        new("memories_3", "思い出 3", "images/tables/memories_3.jpg"),
        new("memories_4", "思い出 4", "images/tables/memories_4.jpg"),
        new("memories_5", "思い出 5", "images/tables/memories_5.jpg"),
        new("memories_6", "思い出 6", "images/tables/memories_6.jpg"),
        new("rainbow_paradise", "虹の空の楽園", "images/tables/rainbow_paradise.jpg"),
        new("night_meadow", "夜の草原", "images/tables/night_meadow.jpg"),
        new("lantern_deck", "桜と灯籠のデッキ", "images/tables/lantern_deck.jpg"),
    ];

    /// <summary>
    /// URL で指定がないときの卓。オリジナルの絵から作った「夕暮れのデッキ」を既定にする
    /// (緑の羅紗などにしたい URL には table=green などを付ける)。
    /// </summary>
    public static TableStyle Default => All.First(t => t.Id == "sunset");

    /// <summary>URL の table= の値から卓を決める。</summary>
    public static TableStyle Parse(string? value) =>
        All.FirstOrDefault(t => string.Equals(t.Id, value, StringComparison.OrdinalIgnoreCase)) ?? Default;

    public static bool IsDefault(TableStyle table) => table.Id == Default.Id;
}
