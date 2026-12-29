namespace Mahjong.Web.Game;

/// <summary>ヒロインモードで攻略できる女の子 1 人。</summary>
/// <remarks>
/// このファイルは tools/VoiceGen からも読み込んで、告白セリフの音声を作る(セリフを変えたら VoiceGen を実行し直す)。
/// そのため System 以外の名前空間は使わないこと。
/// </remarks>
public sealed record Heroine
{
    /// <summary>好感度の最大値(ハートの数)。ここまで貯まると告白される。</summary>
    public const int MaxHearts = 5;

    /// <summary>保存用の ID(変えると好感度が引き継がれないので注意)。画像・音声のファイル名にも使う。</summary>
    public required string Id { get; init; }

    /// <summary>表示名。</summary>
    public required string Name { get; init; }

    /// <summary>選択画面の紹介文。</summary>
    public required string Profile { get; init; }

    /// <summary>口ぐせ(選択画面に出す)。</summary>
    public required string Catchphrase { get; init; }

    /// <summary>好きな役と、その理由。</summary>
    public required string FavoriteYaku { get; init; }

    /// <summary>顔の絵のパス(wwwroot からの相対パス)。</summary>
    public required string Image { get; init; }

    /// <summary>名前やハートの色。</summary>
    public required string Color { get; init; }

    /// <summary>好感度が 1〜5 になったときの一言(添字 0 がハート 1 個)。</summary>
    public required IReadOnlyList<string> Reactions { get; init; }

    /// <summary>告白の前に出す、呼び出されたときの地の文。</summary>
    public required string ConfessionIntro { get; init; }

    /// <summary>告白のセリフ(1 行ずつタップで進む。音声は sounds/confession/{Id}_{番号}.wav)。</summary>
    public required IReadOnlyList<string> ConfessionLines { get; init; }

    /// <summary>
    /// 告白されると手に入る特別な画像の枚数(images/heroine/specials/{Id}_1.jpg 〜)。
    /// 1 枚目は告白の場面で使う。画像は tools/ImagePrep で HerionImage/Nichijou から切り出す。
    /// </summary>
    public required int SpecialCount { get; init; }

    /// <summary>ハートが <paramref name="hearts"/> 個になったときの一言。</summary>
    public string Reaction(int hearts) => Reactions[Math.Clamp(hearts, 1, Reactions.Count) - 1];

    /// <summary>特別な画像のパス(1 枚目が告白の場面の絵)。</summary>
    public IReadOnlyList<string> Specials =>
        Enumerable.Range(1, SpecialCount).Select(n => $"images/heroine/specials/{Id}_{n}.jpg").ToArray();

    /// <summary>告白の場面の絵。</summary>
    public string ConfessionImage => Specials[0];

    /// <summary>告白セリフ <paramref name="index"/> 行目(0 から)の音声のパス。</summary>
    public string ConfessionVoice(int index) => $"sounds/confession/{Id}_{index + 1}.wav";
}

/// <summary>
/// 女の子の一覧。性格は HerionImage/ヒロイン プロフィール.txt に合わせている(セリフを変えたらプロフィールも直す)。
/// 絵は tools/ImagePrep で HerionImage から切り抜いて wwwroot/images/heroine/ に置く。
/// </summary>
public static class HeroineCatalog
{
    public static readonly IReadOnlyList<Heroine> All =
    [
        new()
        {
            Id = "rena",
            Name = "月城 玲奈",
            Profile = "小悪魔系の後輩。からかい上手で、実はかなりのやきもち焼き。",
            Catchphrase = "先輩って、ほんと分かりやすいですよね?",
            FavoriteYaku = "一発(「一発で落としてあげます♡」)",
            Image = "images/heroine/girls/rena.jpg",
            Color = "#b0508f",
            Reactions =
            [
                "あれ、上がったんですか? ふーん……ちょっとだけ、やるじゃないですか。",
                "もしかして……私にいいとこ見せたかったんですか? 顔に書いてありますよ?",
                "先輩さぁ……私のこと、好きでしょ? ……冗談ですよ、たぶん。",
                "さっき、ほかの子のこと見てましたよね? ……べつに、怒ってませんけど?",
                "先輩の隣は、ずーっと私の席ですからね? 予約済みです♡",
            ],
            ConfessionIntro = "対局のあと、玲奈に「ちょっとだけ、いいですか?」と袖を引かれた。いつもの余裕たっぷりの笑顔が、今日はなんだかぎこちない。",
            ConfessionLines =
            [
                "ねぇ、先輩。今日はちょっとだけ……真面目な話、してもいいですか?",
                "いつもからかってばっかりでしたけど……あれ、ぜんぶ先輩にかまってほしかったからなんですよ?",
                "……もう、こっち見ないでください。余裕ないの、バレちゃうじゃないですか。",
                "先輩のことが、好きです。……これからは、ほかの子によそ見しちゃ、だめですよ?",
            ],
            SpecialCount = 7,
        },
        new()
        {
            Id = "mitsuki",
            Name = "白河 美月",
            Profile = "クールな後輩。ツンとした態度の裏で、本当は甘えたい。",
            Catchphrase = "……別に。先輩のためじゃないですから。",
            FavoriteYaku = "平和(「静かで、無駄がなくて……落ち着くんです」)",
            Image = "images/heroine/girls/mitsuki.jpg",
            Color = "#5a7bd8",
            Reactions =
            [
                "……別に。たまたまでしょう。",
                "まあ、悪くない和了だったんじゃないですか。……少しだけ。",
                "……先輩のこと、ちょっとだけ見直しました。ちょっとだけ、です。",
                "次も……私と打ってくれますか。……べ、別に深い意味はないです。",
                "……ずっと隣にいてください。何度も言わせないでください、ばか。",
            ],
            ConfessionIntro = "帰り道、美月が珍しく自分から隣に並んできた。本を抱えた指先が、少しだけ震えている。",
            ConfessionLines =
            [
                "……先輩。少し、時間ありますか。",
                "別に、大した話じゃないです。ただ……先輩が勝つと、なぜか私まで嬉しくて。",
                "……こういうの、慣れてないんです。だから、一回しか言いません。",
                "好きです、先輩。……手、つないでくれたら……もう、離しませんから。",
            ],
            SpecialCount = 2,
        },
        new()
        {
            Id = "hiyori",
            Name = "天野 ひより",
            Profile = "元気いっぱいの後輩。甘え上手で、気持ちがぜんぶ顔に出る。",
            Catchphrase = "せんぱーい! 今日も一緒に帰りましょ!",
            FavoriteYaku = "タンヤオ(「すぐ上がれて、名前もかわいいから!」)",
            Image = "images/heroine/girls/hiyori.jpg",
            Color = "#e08040",
            Reactions =
            [
                "わーい、上がったー! 先輩すごーい! 写真撮っていいですか?",
                "ねぇねぇ、今のどうやったんですか? ひよりにも教えてください!",
                "先輩と打つの、ほんっとにたのしいっ! 毎日打ちたいです!",
                "ねぇ先輩、次の休みの予定、ひよりに一番に教えてくださいね?",
                "先輩、だーいすき! ……えへへ、言っちゃった!",
            ],
            ConfessionIntro = "「せんぱーい!」いつもの元気な声。でも駆け寄ってきたひよりは、なぜか目を合わせてくれない。",
            ConfessionLines =
            [
                "せんぱーい! 見てました? 今のアガリ、ほんっとにかっこよかったです!",
                "あのね、あのね……ずっと、言いたかったことがあるんです!",
                "ひより、先輩と毎日会いたいし……先輩の予定も、ぜーんぶ知りたいんです!",
                "先輩のことが、だーいすきです! ……ひよりのこと、一番にしてくれますか?",
            ],
            SpecialCount = 2,
        },
        new()
        {
            Id = "miu",
            Name = "望月 美羽",
            Profile = "おっとりした癒やし系の後輩。寂しがりやで、誰よりも一途。",
            Catchphrase = "先輩……もう少しだけ、一緒にいてもいいですか?",
            FavoriteYaku = "七対子(「ふたつずつ、ぴったり寄りそってるから」)",
            Image = "images/heroine/girls/miu.jpg",
            Color = "#8a5cc8",
            Reactions =
            [
                "先輩……上がれて、よかったですね。",
                "先輩が勝つと、美羽もうれしいです。……えへへ。",
                "ねぇ、先輩……今は、美羽だけ見ててくれますか?",
                "……先輩の手、あったかいですね。もう少し、このままがいいな。",
                "ずっと一緒ですよ、先輩。……ずっと、ずーっと。",
            ],
            ConfessionIntro = "みんなが帰ったあとの部室。美羽はぬいぐるみをぎゅっと抱いたまま、帰ろうとしない。",
            ConfessionLines =
            [
                "先輩……あの、もう少しだけ、一緒にいてもいいですか?",
                "先輩からの連絡、何回も読み返しちゃうんです。……変、ですよね。",
                "美羽、ずっと先輩の隣にいたいです。……ほかの人には、譲りたくないです。",
                "先輩のことが、好きです。……ぎゅって、してもいいですか?",
            ],
            SpecialCount = 2,
        },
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
        "images/heroine/pictures/sunset_memories.jpg",
        "images/heroine/pictures/sunset_deck.jpg",
    ];

    public static string Pick(IReadOnlyList<string> pictures) => pictures[Random.Shared.Next(pictures.Count)];
}
