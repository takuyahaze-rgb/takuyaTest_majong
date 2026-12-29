namespace Mahjong.Web.Game;

/// <summary>ヒロインモードで攻略できる女の子 1 人。</summary>
/// <param name="Id">保存用の ID(変えると好感度が引き継がれないので注意)。</param>
/// <param name="Name">表示名。</param>
/// <param name="Profile">選択画面の紹介文。</param>
/// <param name="Image">絵のパス(wwwroot からの相対パス)。</param>
/// <param name="Color">名前やハートの色。</param>
/// <param name="Reactions">好感度が 1〜5 になったときの一言(添字 0 がハート 1 個)。</param>
public sealed record Heroine(string Id, string Name, string Profile, string Image, string Color, IReadOnlyList<string> Reactions)
{
    /// <summary>好感度の最大値(ハートの数)。</summary>
    public const int MaxHearts = 5;

    /// <summary>ハートが <paramref name="hearts"/> 個になったときの一言。</summary>
    public string Reaction(int hearts) => Reactions[Math.Clamp(hearts, 1, Reactions.Count) - 1];
}

/// <summary>
/// 女の子の一覧。名前・紹介文・一言は仮のもの。ここを書き換えれば変えられる。
/// 絵は wwwroot/images/heroine/girls/ に置く(今は仮の SVG)。
/// </summary>
public static class HeroineCatalog
{
    public static readonly IReadOnlyList<Heroine> All =
    [
        new("hiyori", "桜井 ひより", "明るくて世話焼きな幼なじみ。麻雀は覚えたて。", "images/heroine/girls/hiyori.svg", "#e8799f",
        [
            "わっ、上がったの? すごいね!",
            "また上がった! ちょっと見直しちゃった。",
            "ねえ、今度コツ教えてよ。",
            "あなたが打ってるの見てると、楽しいな。",
            "……ずっと、隣で見ていてもいい?",
        ]),
        new("shizuku", "月城 しずく", "クールな生徒会長。牌効率には少しうるさい。", "images/heroine/girls/shizuku.svg", "#5a7bd8",
        [
            "……悪くない和了ね。",
            "今の待ち、私も考えていたわ。",
            "あなたの打ち筋、嫌いじゃないわ。",
            "次の対局も、私と打ってくれる?",
            "あなたとなら、どんな局でも楽しいわ。",
        ]),
        new("karen", "天野 かれん", "元気いっぱいの後輩。役満を夢見ている。", "images/heroine/girls/karen.svg", "#f0a040",
        [
            "先輩、ナイス和了です!",
            "さすが先輩! かっこいいです!",
            "先輩みたいに強くなりたいなぁ。",
            "先輩と打つ麻雀が、一番好きです!",
            "先輩……大好きです!",
        ]),
    ];

    public static Heroine? Find(string? id) => All.FirstOrDefault(h => h.Id == id);
}
