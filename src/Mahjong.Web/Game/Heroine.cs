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
/// 女の子の一覧。名前・性格は HerionImage のキャラクターシートから。一言は仮のもの。ここを書き換えれば変えられる。
/// 絵は tools/ImagePrep で HerionImage から切り抜いて wwwroot/images/heroine/ に置く。
/// </summary>
public static class HeroineCatalog
{
    public static readonly IReadOnlyList<Heroine> All =
    [
        new("rena", "月城 玲奈", "小悪魔系。からかい上手で、独占欲強め。", "images/heroine/girls/rena.jpg", "#b0508f",
        [
            "先輩、上がったの? ふーん、やるじゃん。",
            "もしかして……私にいいとこ見せたかった?",
            "先輩さぁ……私のこと、好き?",
            "ほかの子と打っちゃ、だめだからね?",
            "先輩はずーっと、私のものだよ?",
        ]),
        new("mitsuki", "白河 美月", "クール系。ツンデレ気味で、実は甘えたい。", "images/heroine/girls/mitsuki.jpg", "#5a7bd8",
        [
            "……別に。たまたまでしょ。",
            "ま、悪くない和了だったんじゃない?",
            "……あんたのこと、ちょっとだけ見直した。",
            "次も……私と打ってくれる?",
            "……ずっと隣にいて。言わせないでよ、ばか。",
        ]),
        new("hiyori", "天野 ひより", "元気系。甘え上手で、天真爛漫。", "images/heroine/girls/hiyori.jpg", "#e08040",
        [
            "わーい、上がった! 先輩すごーい!",
            "ねぇねぇ、今のどうやったの?",
            "先輩と打つの、たのしいっ!",
            "ねぇ、一緒にいこ? どこまでも!",
            "先輩、だーいすき!",
        ]),
        new("miu", "望月 美羽", "甘えた後輩。ちょっとヤンデレで、ずっと一緒がいい。", "images/heroine/girls/miu.jpg", "#8a5cc8",
        [
            "先輩……上がれて、よかったね。",
            "先輩が勝つと、美羽もうれしい。",
            "ねぇ……私だけ見ててくれる?",
            "……もう、放さないからね?",
            "ずっと一緒だよ……ずっと。",
        ]),
    ];

    public static Heroine? Find(string? id) => All.FirstOrDefault(h => h.Id == id);
}

/// <summary>ヒロインモードで使う絵(tools/ImagePrep で HerionImage から作る)。</summary>
public static class HeroinePictures
{
    /// <summary>開始画面の背景。開くたびにランダムに 1 枚選ぶ。</summary>
    public static readonly IReadOnlyList<string> Backgrounds =
    [
        "images/heroine/backgrounds/deck.jpg",
        "images/heroine/backgrounds/deck_girls.jpg",
    ];

    /// <summary>好感度が上がったときのご褒美の絵。ランダムに 1 枚選ぶ。</summary>
    public static readonly IReadOnlyList<string> Rewards =
    [
        "images/heroine/pictures/character_sheet.jpg",
        "images/heroine/pictures/rena_expressions.jpg",
        "images/heroine/pictures/after_school.jpg",
        "images/heroine/pictures/sunset_memories.jpg",
        "images/heroine/pictures/sunset_deck.jpg",
    ];

    public static string Pick(IReadOnlyList<string> pictures) => pictures[Random.Shared.Next(pictures.Count)];
}
