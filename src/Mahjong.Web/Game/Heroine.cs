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

    /// <summary>名前の読み方。</summary>
    public required string NameKana { get; init; }

    /// <summary>タイプ(例: 小悪魔・あざとい系)。</summary>
    public required string TypeLabel { get; init; }

    /// <summary>口ぐせ(選択画面に出す)。</summary>
    public required string Catchphrase { get; init; }

    /// <summary>好きな役と、その理由。</summary>
    public required string FavoriteYaku { get; init; }

    // ───── 紹介画面のプロフィール(HerionImage/ヒロイン プロフィール.txt から) ─────
    // 年齢・身長・誕生日の無い子(ゲストのずんだもん)は null にし、代わりに正体・夢を出す
    public string? Age { get; init; }
    public string? Height { get; init; }
    public string? Birthday { get; init; }

    /// <summary>正体(ゲストのずんだもんの「ずんだ餅の精」など。年齢の代わりに紹介画面に出す)。</summary>
    public string? Identity { get; init; }

    /// <summary>夢(紹介画面に出す。無ければ出さない)。</summary>
    public string? Dream { get; init; }

    /// <summary>ゲスト(恋愛対象ではない子)か。ハート 5 個の場面は告白ではなく <see cref="BondName"/>。</summary>
    public bool IsGuest { get; init; }

    /// <summary>ハート 5 個の場面の呼び方(ふつうは「告白」。ずんだもんは「相棒認定」)。アルバム・紹介画面の文字に使う。</summary>
    public string BondName { get; init; } = "告白";

    /// <summary>
    /// 先輩(自分)以外が和了したときの一言(局の結果に出す。ランダムに 1 つ。無い子は出さない)。
    /// 声は {声のフォルダ}/loss_{番号}.wav。
    /// </summary>
    public IReadOnlyList<string> LossLines { get; init; } = [];

    /// <summary>
    /// 好感度がすでに MAX(ハート 5 個)のときに先輩(自分)が和了したときの一言(ランダムに 1 つ。無い子はハート 5 個の一言のまま)。
    /// 声は {声のフォルダ}/win_{番号}.wav。
    /// </summary>
    public IReadOnlyList<string> MaxWinLines { get; init; } = [];

    /// <summary>
    /// 告白のセリフの前に出す地の文(セリフの番号 0 から → 文)。セリフの途中で場面が動くとき(包みを開けた など)に、そのセリフの上に小さく出す。
    /// </summary>
    public IReadOnlyDictionary<int, string>? ConfessionNarrations { get; init; }

    /// <summary>告白の <paramref name="index"/> 行目(0 から)のセリフの上に出す地の文(無ければ null)。</summary>
    public string? ConfessionNarration(int index) => ConfessionNarrations?.GetValueOrDefault(index);
    public required string Hobbies { get; init; }
    public required string ColorName { get; init; }

    /// <summary>麻雀の打ち方。</summary>
    public required string PlayStyle { get; init; }

    /// <summary>照れたときの仕草。</summary>
    public required string ShyHabit { get; init; }

    /// <summary>性格(箇条書き)。</summary>
    public required IReadOnlyList<string> Traits { get; init; }

    /// <summary>紹介画面を開いたときの自己紹介(音声は sounds/heroine/{Id}_intro.wav)。</summary>
    public required string SelfIntro { get; init; }

    /// <summary>攻略する子に選んだときのセリフ(音声は sounds/heroine/{Id}_select.wav)。</summary>
    public required string SelectLine { get; init; }

    /// <summary>自己紹介の音声のパス。</summary>
    public string IntroVoice => $"sounds/heroine/{Id}_intro.wav";

    /// <summary>選んだときのセリフの音声のパス。</summary>
    public string SelectVoice => $"sounds/heroine/{Id}_select.wav";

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
    /// 告白されると手に入る特別な画像の番号(images/heroine/specials/{Id}_{番号}.jpg)。並びの 1 枚目を告白の場面で使う。
    /// 画像は tools/ImagePrep で HerionImage/Nichijou から切り出す。切り出した絵に別の子が写っているものは、ここに入れない
    /// (美月の 1 番は「氷見 美桜」、ひよりの 1 番は「宮下 ひより」と書かれた別の子なので使わない)。
    /// </summary>
    public required IReadOnlyList<int> SpecialNumbers { get; init; }

    /// <summary>特別な画像の枚数。</summary>
    public int SpecialCount => SpecialNumbers.Count;

    /// <summary>ハートが <paramref name="hearts"/> 個になったときの一言。</summary>
    public string Reaction(int hearts) => Reactions[Math.Clamp(hearts, 1, Reactions.Count) - 1];

    /// <summary>小さなアイコン(管理者画面のヒロインの設定など)。HerionImage/icon/icon_{ID}.png の丸の内側だけを tools/ImagePrep で 128px の PNG に切り抜いたもの(丸の外は透明)。</summary>
    public string Icon => $"images/heroine/icons/{Id}.png";

    /// <summary>特別な画像のパス(1 枚目が告白の場面の絵)。</summary>
    public IReadOnlyList<string> Specials =>
        SpecialNumbers.Select(n => $"images/heroine/specials/{Id}_{n}.jpg").ToArray();

    /// <summary>告白の場面の絵。</summary>
    public string ConfessionImage => Specials[0];

    /// <summary>
    /// 告白の前の地の文を、何回に分けて出すか(タップで次へ)。null なら <see cref="ConfessionIntro"/> を 1 回で出す。
    /// 場面ごとに挿絵を変える子は、挿絵に合わせて分ける。
    /// </summary>
    public IReadOnlyList<string>? ConfessionIntroParts { get; init; }

    /// <summary>告白の前の地の文(タップで 1 つずつ出す)。</summary>
    public IReadOnlyList<string> ConfessionIntroSteps => ConfessionIntroParts ?? [ConfessionIntro];

    /// <summary>
    /// 告白の場面の挿絵の番号(地の文・セリフの順に 1 場面 1 枚。images/heroine/confession/{Id}_{番号}.jpg)。
    /// null なら、どの場面も <see cref="ConfessionImage"/>。画像は tools/ImagePrep で HerionImage/Nichijou/LoveSence_{名前} から作る。
    /// </summary>
    public IReadOnlyList<int>? ConfessionSceneNumbers { get; init; }

    /// <summary>告白の場面の数(地の文 + セリフ)。</summary>
    public int ConfessionSceneCount => ConfessionIntroSteps.Count + ConfessionLines.Count;

    /// <summary>告白の <paramref name="scene"/> 番目(0 から。地の文・セリフの順)の場面の挿絵。範囲の外は一番近い場面の絵。</summary>
    public string ConfessionPicture(int scene) => ConfessionSceneNumbers is { Count: > 0 } nums
        ? $"images/heroine/confession/{Id}_{nums[Math.Clamp(scene, 0, nums.Count - 1)]}.jpg"
        : ConfessionImage;


    /// <summary>
    /// 告白されると、どのモードの対局でも使えるようになるキャラクタースタンプの ID(Stamps の ID。無い子は空)。
    /// URL の stamps= で使えなくても使える(管理者が詳細設定で選んだときは、そちらが代わりになる)。
    /// </summary>
    public IReadOnlyList<string> RewardStamps { get; init; } = [];


    /// <summary>告白の場面で使う挿絵(重なりなし)。</summary>
    public IReadOnlyList<string> ConfessionPictures =>
        Enumerable.Range(0, ConfessionSceneCount).Select(ConfessionPicture).Distinct().ToArray();

    /// <summary>告白セリフ <paramref name="index"/> 行目(0 から)の音声のパス。</summary>
    public string ConfessionVoice(int index) => $"sounds/confession/{Id}_{index + 1}.wav";
}

/// <summary>
/// 女の子の一覧。性格は HerionImage/ヒロイン プロフィール.txt に合わせている(セリフを変えたらプロフィールも直す)。
/// 絵は tools/ImagePrep で HerionImage から切り抜いて wwwroot/images/heroine/ に置く。
/// </summary>
public static class HeroineCatalog
{
    /// <summary>女の子の中身(書いた順。並べる順は <see cref="DisplayOrder"/> で決める)。</summary>
    private static readonly IReadOnlyList<Heroine> Defined =
    [
        new()
        {
            Id = "rena",
            Name = "月城 玲奈",
            Profile = "小悪魔系の後輩。からかい上手で、実はかなりのやきもち焼き。",
            NameKana = "つきしろ れな",
            TypeLabel = "小悪魔・あざとい系",
            Catchphrase = "先輩って、ほんと分かりやすいですよね?",
            Age = "20歳",
            Height = "158cm",
            Birthday = "6月12日",
            Hobbies = "カフェ巡り、恋愛ドラマ、先輩をからかうこと",
            ColorName = "ダークパープル",
            PlayStyle = "相手の表情を読むのが得意。わざと迷うふりをして、先輩の反応を楽しむ",
            ShyHabit = "髪を指でくるくるして、話をそらす",
            Traits =
            [
                "人との距離が近くて、あざとかわいい",
                "相手の考えを察するのが得意",
                "本気で好きになると、急に余裕がなくなる",
                "実は4人の中でいちばんのやきもち焼き",
            ],
            SelfIntro = "はじめまして、月城玲奈です。……なーんて、先輩はもう私のこと知ってますよね? 好きなものはカフェ巡りと恋愛ドラマと……先輩をからかうこと、です♡",
            SelectLine = "私を選んでくれたんですか? ふふっ、先輩ってほんと分かりやすいですよね。……でも、ちょっとだけ嬉しいです。",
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
            LossLines =
            [
                "あーあ、負けちゃいましたね? ……そんな顔しないでください。ちゃんと慰めてあげますから。",
                "ふふっ、悔しがってる先輩も、けっこうかわいいですよ?",
                "今の、私に見とれてたからですよね? ……そういうことにしておいてあげます。",
                "負けた先輩には、罰ゲームです。……私とカフェ、付き合ってくださいね?",
                "次は勝ってくださいね? ……先輩のかっこいいところ、見たいんですから。",
            ],
            MaxWinLines =
            [
                "さすが、私の先輩です♡ ……ごほうび、何がいいですか?",
                "もう、かっこよすぎです。……これ以上好きにさせて、どうするつもりなんですか?",
                "勝ったときの顔、ほかの子には見せちゃだめですよ? ……私だけの、特別なんですから。",
                "ふふっ、ドキドキしちゃいました。……私の余裕がなくなるの、先輩のせいですよ?",
                "やっぱり先輩の隣は、私じゃなきゃだめですね。……異論は、認めません♡",
            ],
            ConfessionIntro = "対局のあと、玲奈に「ちょっとだけ、いいですか?」と袖を引かれた。いつもの余裕たっぷりの笑顔が、今日はなんだかぎこちない。",
            ConfessionIntroParts =
            [
                "対局のあと、玲奈に「ちょっとだけ、いいですか?」と袖を引かれた。",
                "いつもの余裕たっぷりの笑顔が、今日はなんだかぎこちない。",
            ],
            ConfessionLines =
            [
                "ねぇ、先輩。今日はちょっとだけ……真面目な話、してもいいですか?",
                "いつもからかってばっかりでしたけど……あれ、ぜんぶ先輩にかまってほしかったからなんですよ?",
                "……もう、こっち見ないでください。余裕ないの、バレちゃうじゃないですか。",
                "先輩のことが、好きです。……これからは、ほかの子によそ見しちゃ、だめですよ?",
            ],
            // 地の文 2 つ・セリフ 4 つの挿絵。吹き出しのない LoveSence_Rena の絵を使う
            ConfessionSceneNumbers = [14, 8, 15, 16, 17, 18],
            // 8〜18 は「rena、六つの表情」「renaの告白コラージュ」から切り出した絵(アルバム用は吹き出し入り)
            SpecialNumbers = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18],
            RewardStamps = ["rena_1", "rena_2"],
        },
        new()
        {
            Id = "mitsuki",   // 前の名前(白河 美月)のころの ID。名前を変えても好感度を引き継ぐため ID は変えない
            Name = "水無瀬 冬華",
            Profile = "行きつけの雀荘で出会った、毒舌な麻雀のライバル。あなたに勝つまで、ほかの人と打つ気がしない。",
            NameKana = "みなせ ふゆか",
            TypeLabel = "クール・毒舌ツンデレ系",
            Catchphrase = "……別に。あなたのためではないわ。",
            Age = "26歳",
            Height = "164cm",
            Birthday = "2月18日",
            Hobbies = "読書、映画鑑賞、夜の散歩",
            ColorName = "シルバー・ブルー",
            PlayStyle = "堅実な守備型。危ない牌は絶対に切らない",
            ShyHabit = "本で顔を半分隠して「……見ないでくれるかしら」",
            Traits =
            [
                "冷静で頭の回転が速く、丁寧な言葉でさらっと毒を吐く",
                "負けず嫌いで、どんな小さな勝負にも本気になる",
                "文句を言いながらも、困っている人を放っておけない",
                "実はかなりの甘えたがり。つないだ手は絶対に離さない",
            ],
            SelfIntro = "……水無瀬冬華よ。趣味は読書と映画、それから夜の散歩。……あなたに負けた日のことなら、一日も忘れていないわ。",
            SelectLine = "……私を選ぶの? いい度胸ね。……言っておくけれど、手加減はしないわよ。",
            FavoriteYaku = "平和(「静かで、無駄がなくて……落ち着くの」)",
            Image = "images/heroine/girls/mitsuki.jpg",
            Color = "#5a7bd8",
            Reactions =
            [
                "……今のは、たまたまでしょう。次も同じようにいくと思わないことね。",
                "悪くない和了だったわ。……あなたにしては、だけれど。",
                "あなたが勝つと、悔しいはずなのに。……どうして、目が離せないのかしら。",
                "次も、私と打ちなさい。……ほかの人では、物足りないのよ。",
                "勝ち逃げなんて、許さないわ。……だから、ずっと隣にいなさい。何度も言わせないで、ばか。",
            ],
            LossLines =
            [
                "……負けたの? あなたに勝つのは、私のはずなのだけれど。",
                "顔を上げなさい。今の打ち方、間違ってはいなかったわ。",
                "私以外に負けるなんて、認めないわよ。……次は、ちゃんと勝ちなさい。",
                "反省会が必要ね。……付き合ってあげてもいいわ。朝まででも。",
                "あなたの強さは、私が一番知っているわ。……だから、そんな顔をしないで。",
            ],
            MaxWinLines =
            [
                "……さすがね。私が好きになった人なだけあるわ。……今のは、忘れなさい。",
                "悔しいけれど、かっこよかったわ。……二度は言わないわよ。",
                "勝ったごほうび? ……手を、つないであげるわ。今日だけ、特別よ。",
                "今の一局も、ノートに書いておくわ。……あなたのページ、もう足りないの。",
                "そんなに強いと、追いつくのに一生かかりそうね。……覚悟しておきなさい。",
            ],
            // 告白「ノートの最後のページ」(HerionImage/ヒロイン プロフィール_変更版.txt の【2】)
            ConfessionIntro = "対局のあと。みんなが帰った雀荘で、冬華だけが席を立とうとしない。窓の外では、雪が静かに降り始めている。",
            ConfessionIntroParts =
            [
                "対局のあと。みんなが帰った雀荘で、冬華だけが席を立とうとしない。",
                "窓の外では、雪が静かに降り始めている。",
            ],
            ConfessionLines =
            [
                "……少し、時間をもらえるかしら。",
                "これは、あなたとの対局の記録。勝つために、つけ始めたものよ。",
                "……なのに、気づいたら、あなたが笑ったとか、そんなことばかり書いていたの。",
                "原因を、ずっと考えていたわ。……何度考えても、答えは一つしかなかった。",
                "あなたが好きよ。……勝負の約束がなくても、会いに来てほしいの。",
                "……もう、離さないわ。これだけは、絶対に負けないんだから。",
            ],
            ConfessionNarrations = new Dictionary<int, string>
            {
                [2] = "冬華がノートを開く。最後のほうのページには、牌のことがほとんど書かれていない。",
                [5] = "そっと手を差し出すと、冬華は顔をそらしたまま、ぎゅっと握り返した。",
            },
            // 告白の場面の挿絵(HerionImage/HuyukaMinase の雀荘とノートの 6 コマ = split_mitsuki_{21〜26}。tools/ImagePrep -- --fuyuka で作る。場面との対応は同じフォルダの「告白 画像とセリフの対応.txt」)。
            // 呼び出しの地の文 1「席を立とうとしない」は雀荘で頬づえをつく絵 21、2「雪が降り始めている」とセリフ 1「時間をもらえるかしら」は雪の窓辺の絵 22、
            // 2「対局の記録」はノートを差し出す絵 23、3「そんなことばかり書いていた」(ノートを開く地の文)と 4「答えは一つしかなかった」は開いたノートで口元を隠す絵 24、
            // 5「あなたが好きよ」はまっすぐ見つめる絵 25、6「もう、離さないわ」(手を握り返す地の文)は手を握る絵 26
            ConfessionSceneNumbers = [21, 22, 22, 23, 24, 24, 25, 26],
            // 特別な画像: 告白の 6 コマ(21〜26)、「桜色告白譚」(3〜8)、「六つの恋模様」(9〜14)、「冬景色ロマンス六景」(15〜20)、前からある Nichijou の絵(2)の順
            SpecialNumbers = [21, 22, 23, 24, 25, 26, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 2],
            RewardStamps = ["mitsuki_1", "mitsuki_2", "mitsuki_3", "mitsuki_4"],
        },
        new()
        {
            Id = "hiyori",
            Name = "天野 ひより",
            Profile = "元気いっぱいの幼なじみ。昔からずっと隣にいて、友達以上になりたいと願っている。",
            NameKana = "あまの ひより",
            TypeLabel = "天真爛漫・幼なじみ系",
            Catchphrase = "ねえねえ、今日も一緒に帰ろ? 昔からずーっと一緒なんだから、今さら遠慮なんていらないよね!",
            Age = "27歳",
            Height = "155cm",
            Birthday = "8月5日",
            Hobbies = "ショッピング、スイーツ、写真撮影",
            ColorName = "ミルクティーベージュ",
            PlayStyle = "とにかく鳴いて速攻。上がるたびに写真を撮りたがる。あなたと同卓すると、いつも以上に張り切る",
            ShyHabit = "顔が真っ赤になって「えへへ」とごまかす。いつもより距離が近くなる",
            Traits =
            [
                "天真爛漫で人懐っこく、嬉しいと全力で喜ぶ",
                "子どもの頃から一緒の幼なじみで、遠慮がなく自然体",
                "ほかの子と仲良くしていると、笑顔のまま嫉妬する",
                "本当は、一人の女性として見てほしい",
            ],
            SelfIntro = "天野ひよりだよ! ……って、今さら自己紹介なんて、なんだか照れちゃうね。スイーツと写真が大好きで、好きな役はタンヤオ! 昔みたいに、いーっぱい遊ぼうね!",
            SelectLine = "やったー! 私を選んでくれたんだ! えへへ、やっぱり昔から息ぴったりだよね。今日はずーっと一緒だよ!",
            FavoriteYaku = "タンヤオ(「すぐ上がれて、名前もかわいいから!」)",
            Image = "images/heroine/girls/hiyori.jpg",
            Color = "#e08040",
            Reactions =
            [
                "あはは! 昔から変わらないね!",
                "やっぱり一緒にいると落ち着くなぁ",
                "ねえ、私たちって結構お似合いだと思わない?",
                "最近、ほかの女の子と仲良くない? ……ちょっと妬いちゃうな",
                "もう幼なじみってだけじゃ、満足できないよ……?",
            ],
            LossLines =
            [
                "あちゃー、負けちゃったね。でも大丈夫、私がついてるよ!",
                "昔も負けると、そうやってむくれてたよね。……ふふ、変わってないなぁ。",
                "元気出して! 帰りに甘いもの食べに行こ? 今日は私のおごり!",
                "悔しい顔も、一枚撮っちゃおうかな? ……うそうそ、次は笑顔で撮ろうね!",
                "勝っても負けても、こうして一緒にいられるだけで、私はうれしいよ。",
            ],
            MaxWinLines =
            [
                "すごいすごい! ねえ、記念に写真撮ろう? もっとくっついて!",
                "えへへ、かっこよかったよ。……昔から、ずっとそう思ってたんだからね?",
                "勝ったごほうびに、二人っきりでお祝いしよう? ……あ、今、私の顔、赤くなってないよね?",
                "こんなにかっこいいと、ほかの子が放っておかないよ……。ちゃんと、私だけ見ててね?",
                "これからも一番近くで、あなたが勝つところ、見せてね。……大好きだよ!",
            ],
            ConfessionIntro = "麻雀の対局が終わったあと、ひよりがいつもより少しだけ真剣な顔で近づいてきた。",
            ConfessionLines =
            [
                "ねえ、ちょっとだけ時間ある?",
                "私たちって、小さい頃からずーっと一緒だったよね。昔は一緒に遊んだり、帰り道に寄り道したり……いっぱい思い出あるよね!",
                "だからかな。ずっと一緒にいるのが当たり前になっちゃって、気づくのが遅くなっちゃった。",
                "私ね、昔からあなたといる時間が一番好きだったんだよ?",
                "……でも最近、ほかの女の子と楽しそうにしてるのを見ると、なんだか嫌なの。",
                "幼なじみだからって、ずっと隣にいられるわけじゃないもんね。",
                "ねえ。これからは幼なじみとしてだけじゃなくて……一人の女の子として、私のことを見てほしいな。",
                "私、あなたのことが大好き。",
                "だから……これからもずっと、私の隣にいてね?",
            ],
            ConfessionNarrations = new Dictionary<int, string>
            {
                [1] = "いつものように笑っているけれど、どこか落ち着かない様子で、ひよりはそっと隣に並んだ。",
                [4] = "少し照れたように笑いながら、ひよりはあなたの袖をつまむ。",
                [6] = "いつもの明るい笑顔が、少しだけ不安そうに揺れる。",
            },
            // 告白の場面の挿絵(HerionImage/HiyoriAmano/split_hiyori_{3〜8}。「神社に咲く告白の瞬間」の 6 コマを tools/ImagePrep -- --hiyori で作る)。
            // 地の文・セリフ 1「時間ある?」は話しかける絵 3、思い出は笑う絵 4、「気づくのが遅くなった」は胸に手を当てる絵 5、
            // 「一番好きだった」(袖をつまむ地の文)は袖をつかむ絵 7、「なんだか嫌なの」は顔を隠す絵 6、「隣にいられるわけじゃない」は絵 5、
            // 「一人の女の子として」は絵 7、「大好き」は照れて顔を隠す絵 6、「隣にいてね」は肩に寄りかかる絵 8
            ConfessionSceneNumbers = [3, 3, 4, 5, 7, 6, 5, 7, 6, 8],
            // 特別な画像: 告白の 6 コマ(3〜8)、「神社で出会う彼女の六つの表情」の 6 コマ(9〜14)、前からある Nichijou の絵(2)の順
            SpecialNumbers = [3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 2],
            RewardStamps = ["hiyori_1", "hiyori_2", "hiyori_3", "hiyori_4"],
        },
        new()
        {
            Id = "miu",   // 前の名前(望月 美羽)のころの ID。名前を変えても好感度を引き継ぐため ID は変えない
            // 主人公の実の妹。恋愛の相手ではなく家族なので、ハート 5 個は告白ではなく「妹の本音」(感謝の場面)。苗字は公開しない(どこにも書かない)
            Name = "未羽（妹）",
            Profile = "引っ込み思案で、お兄ちゃんが大好きな実の妹。知らない人の前では、お兄ちゃんの後ろに隠れる。",
            NameKana = "みう",
            TypeLabel = "引っ込み思案・実の妹",
            Catchphrase = "お兄ちゃん……未羽のこと、置いていかないでね?",
            Age = "20歳",
            Height = "152cm",
            Birthday = "11月22日",
            Hobbies = "ぬいぐるみ集め、音楽、家でのんびりすること",
            ColorName = "ラベンダー",
            PlayStyle = "おそるおそる打つ、のんびりマイペース。でも一度決めた待ちは絶対に変えない",
            ShyHabit = "ぬいぐるみをぎゅっと抱きしめて、顔をうずめる",
            BondName = "妹の本音",
            Traits =
            [
                "引っ込み思案で人見知り。言いたいことがあると服の裾をそっと引っぱる",
                "家族の前では、よくしゃべって、よく笑う",
                "寂しがり屋で、すねると頬をふくらませる",
                "お兄ちゃんが悪く言われると、人見知りを忘れて言い返す",
            ],
            SelfIntro = "み、未羽……です。お兄ちゃんの、妹です。えっと……あとは、お兄ちゃんに聞いてください……。",
            SelectLine = "未羽でいいの……? えへへ……お兄ちゃんと一緒なら、こわくないよ。",
            FavoriteYaku = "七対子(「ふたつずつ寄りそってて、きょうだいみたいだから」)",
            Image = "images/heroine/girls/miu.jpg",
            Color = "#8a5cc8",
            Reactions =
            [
                "お兄ちゃん、すごい……。未羽、ちゃんと後ろで見てたよ。",
                "お兄ちゃんが勝つと、未羽もうれしいな。……えへへ。",
                "むぅ……さっきから、ほかの人とばっかり話してる。……未羽も、いるのに。",
                "あのね、さっき、自分からあいさつできたんだよ。……ほめて、お兄ちゃん。",
                "未羽のお兄ちゃんは、世界で一番のお兄ちゃんだよ。……これは、大きい声で言えるもん。",
            ],
            LossLines =
            [
                "お兄ちゃん、おつかれさま。……あったかいお茶、いれるね。",
                "負けちゃったね……。でも、未羽はお兄ちゃんの打ち方、好きだよ。",
                "元気がないときは、この子を貸してあげる。……ぎゅってすると、落ち着くよ?",
                "お、お兄ちゃんは、弱くないもん……! 今日は、ちょっと牌が意地悪だっただけだもん。",
                "昔、未羽が泣いてたとき、ずっとそばにいてくれたよね。今日は、未羽の番。",
            ],
            MaxWinLines =
            [
                "すごい、また勝ったね! ……あっ、大きい声出ちゃった。",
                "お兄ちゃん、かっこよかったよ。……妹の特等席で、ちゃんと見てたからね。",
                "今日はお祝いだね。ケーキ、未羽が買ってくる。……一人で、お店の人に言えるもん。",
                "あの人が、未羽のお兄ちゃんなんだよって……みんなに、自慢したくなっちゃった。",
                "未羽も、もっと上手になりたいな。……お兄ちゃん、また教えてくれる?",
            ],
            // 妹の本音「お兄ちゃんの前に出て」(HerionImage/ヒロイン プロフィール_変更版.txt の【4】)
            ConfessionIntro = "対局のあと。いつも背中に隠れている未羽が、今日は自分から、あなたの前に立った。古いぬいぐるみを抱いた腕が、少しだけ震えている。",
            ConfessionIntroParts =
            [
                "対局のあと。いつも背中に隠れている未羽が、今日は自分から、あなたの前に立った。",
                "古いぬいぐるみを抱いた腕が、少しだけ震えている。",
            ],
            ConfessionLines =
            [
                "お兄ちゃん……あのね。今日は、ちゃんと前から言いたいの。",
                "この子、覚えてる? 未羽が泣いてたとき、お兄ちゃんがくれたんだよ。",
                "未羽、ずっと後ろに隠れてばっかりで……お礼も、ちゃんと言えてなかったから。",
                "いつも守ってくれて、ありがとう。お兄ちゃんの妹で、よかった。大好き!",
                "これからは、隣を歩けるようにがんばるね。……でも、たまには、後ろに隠れてもいい?",
            ],
            ConfessionNarrations = new Dictionary<int, string>
            {
                [3] = "未羽は大きく息を吸って、まっすぐ顔を上げた。",
            },
            // 妹の本音の場面の挿絵(HerionImage/Miu_imouto のコマ。tools/ImagePrep -- --miu で作る。対応は同じフォルダの「妹の本音 画像とセリフの対応.txt」)。
            // 地の文 2 つは雀荘で向き合う絵 3、セリフ 1「前から言いたいの」はぬいぐるみを見せる絵 4、2「お兄ちゃんがくれたんだよ」は思い出の絵 5、
            // 3「お礼も言えてなかった」はぬいぐるみに顔をうずめる絵 10、4「ありがとう。大好き!」は笑顔の絵 7、5「隣を歩けるように」は夜道を隣で歩く絵 8
            ConfessionSceneNumbers = [3, 3, 4, 5, 10, 7, 8],
            // 特別な画像: 妹の本音の 6 コマ、「ぬいぐるみと歩む、温かな記憶」「うさぎと紡ぐ、紫髪少女の思い出」の残り(6・9・11〜14)、
            // 「夏色プールではしゃぐ少女 六景」(15〜20)、前からある絵(1・2)の順
            SpecialNumbers = [3, 4, 5, 10, 7, 8, 6, 9, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 1, 2],
            RewardStamps = ["miu_1", "miu_2", "miu_3", "miu_4"],
        },
        // ───── ゲスト: ずんだもん(HerionImage/ずんだもん シナリオ.txt。「東北ずん子・ずんだもんプロジェクト」のキャラクターで、セリフと設定は二次創作) ─────
        // 恋愛対象ではなく先輩の「相棒」。ハート 5 個は告白ではなく「相棒認定」。声は VOICEVOX のずんだもん(tools/VoiceGen -- --voicevox-heroine zundamon で作る)
        new()
        {
            Id = "zundamon",
            Name = "ずんだもん",
            Profile = "ずんだ餅の精。麻雀もずんだ餅もまかせてほしい、元気でちょっと不憫なゲスト。",
            NameKana = "ずんだもん",
            TypeLabel = "ゲスト・元気でちょっと不憫なマスコット系",
            Catchphrase = "麻雀も、ずんだ餅も、ボクにまかせるのだ！",
            Identity = "ずんだ餅の精",
            Dream = "ずんだ餅をもっと広めること",
            Hobbies = "ずんだ餅に関わることなら何でも",
            ColorName = "ずんだグリーン",
            PlayStyle = "緑の牌を集めたがる。手が遅くなって、よく先に上がられる",
            ShyHabit = "胸を張って、ずんだ餅の話でごまかす",
            Traits =
            [
                "一人称は「ボク」、先輩のことは「ぬし」と呼ぶ。口ぐせは「〜のだ」「〜なのだ」",
                "いいことを言った直後に、だいたい話を流される",
                "それでもめげない、元気なマスコット",
                "恋愛対象ではなく、先輩の「相棒」を目指している",
            ],
            SelfIntro = "ボクはずんだもん、ずんだ餅の精なのだ！ 好きな役は緑一色なのだ。……まだ一回も上がったことはないのだ。",
            SelectLine = "ボクを選んでくれたのだ!? 間違えて押したんじゃないのだ？ ……やったのだ！ 今日は大船に乗ったつもりでいるのだ！",
            FavoriteYaku = "緑一色(「全部ずんだ色なのだ！ 夢の役なのだ！」)",
            Image = "images/heroine/girls/zundamon.jpg",
            Color = "#4da832",
            IsGuest = true,
            BondName = "相棒認定",
            Reactions =
            [
                "おおっ、上がったのだ！ ボクの応援のおかげなのだ。……たぶん、そうなのだ。",
                "ぬし、なかなかやるのだ。ごほうびに、ずんだ餅の豆知識を聞かせて……あっ、もう次の局なのだ？",
                "ぬしはボクの話を最後まで聞いてくれるのだ。……けっこう、貴重な人なのだ。",
                "さっき發を引いたのだ！ 緑なのだ！ ぬしにも、この嬉しさを分けてあげるのだ！",
                "決めたのだ！ ぬしは今日から、ボクの一番の相棒なのだ！",
            ],
            LossLines =
            [
                "負けちゃったのだ……。こういうときは、ずんだ餅を食べて元気を出すのだ！",
                "ぬしは悪くないのだ。牌が、ちょっと照れてただけなのだ。",
                "ボクなんて、いつも先に上がられているのだ。……あれ、なぐさめになってないのだ？",
                "落ち込まなくていいのだ。ぬしがすごいのは、ボクがちゃんと知っているのだ！",
                "次こそ勝つのだ！ 作戦は……これから二人で考えるのだ！",
            ],
            MaxWinLines =
            [
                "やったのだ！ さすがはボクの相棒なのだ！ ボクも鼻が高いのだ！",
                "ぬしとボクがそろえば、無敵なのだ！ ……ボクは、応援してただけなのだ。",
                "お祝いのずんだ餅なのだ！ もちろん、はんぶんこなのだ！",
                "今の上がり、しびれたのだ！ ボクもいつか、緑一色で続くのだ！",
                "何回勝っても、ぬしと喜ぶのは飽きないのだ。……いま、いいことを言ったのだ。聞いてたのだ？",
            ],
            ConfessionIntro = "対局のあと。ずんだもんが、小さな包みを背中に隠して立っている。さっきから何か言いかけては、やめている。",
            ConfessionIntroParts =
            [
                "対局のあと。ずんだもんが、小さな包みを背中に隠して立っている。",
                "さっきから何か言いかけては、やめている。",
            ],
            ConfessionLines =
            [
                "先輩、ちょっといいのだ？ 大事な話があるのだ。",
                "ボク、いいことを言っても、だいたい誰も聞いてないのだ。",
                "もう慣れっこなのだ。",
                "でも先輩は、ちゃんとこっちを見て、うなずいてくれたのだ。",
                "……あれ、すごく嬉しかったのだ。",
                "だから、はんぶんこなのだ。相棒のしるしなのだ！",
                "いつか緑一色を上がったら、一番に先輩に見せるのだ。約束なのだ！",
            ],
            ConfessionNarrations = new Dictionary<int, string> { [5] = "包みの中身は、ずんだ餅がふたつ。" },
            // 相棒認定の場面の挿絵(HerionImage/Zundamon/zundamon_aibou_{番号}.png から tools/ImagePrep で作る。地の文 2 つ・セリフ 7 行の順)。
            // 1 包みを隠して立つ、2 慣れっこなのだ、3 嬉しかったのだ、4 はんぶんこ、5 緑一色の約束(「相棒認定 画像とボイスの対応.txt」のとおり)
            ConfessionSceneNumbers = [1, 1, 1, 2, 2, 3, 3, 4, 5],
            // 特別な画像: 3〜7 は相棒認定の場面の絵 1〜5、1 はソフトクリーム・2 はピースの立ち絵(stamp/Zundamon/元画像 から)
            SpecialNumbers = [3, 4, 5, 6, 7, 1, 2],
            RewardStamps = ["zundamon_1", "zundamon_2"],
        },
    ];

    /// <summary>
    /// 女の子を並べる順(管理者画面・URL 管理画面・おでかけモードのキャラクター選択・アルバム・アイコン・声など、どの画面もこの順)。
    /// ユーザーの指定で 1. ずんだもん 2. 天野 ひより 3. 月城 玲奈 4. 水無瀬 冬華(mitsuki) 5. 未羽(妹)(miu)。新しい子を足すときも、この並びに入れる。
    /// </summary>
    public static readonly IReadOnlyList<string> DisplayOrder = ["zundamon", "hiyori", "rena", "mitsuki", "miu"];

    /// <summary><see cref="DisplayOrder"/> での順番(0 から。並びに無い子は最後)。ほかの一覧(声・スタンプなど)を並べるときにも使う。</summary>
    public static int OrderOf(string heroineId)
    {
        for (int i = 0; i < DisplayOrder.Count; i++)
            if (DisplayOrder[i] == heroineId) return i;
        return int.MaxValue;
    }

    /// <summary>女の子の一覧(<see cref="DisplayOrder"/> の順)。</summary>
    public static readonly IReadOnlyList<Heroine> All = [.. Defined.OrderBy(h => OrderOf(h.Id))];

    public static Heroine? Find(string? id) => All.FirstOrDefault(h => h.Id == id);

    /// <summary>
    /// 手に入れたアイコン(女の子の顔)の ID。おでかけモードで好感度が 1 以上になった子(告白済みの子も)のアイコンが手に入る(並びは OwnerIcons の順)。
    /// </summary>
    public static IReadOnlyList<string> EarnedIcons(Func<string, int> hearts, Func<string, bool> isConfessed) =>
        All.Where(h => hearts(h.Id) >= 1 || isConfessed(h.Id)).Select(h => h.Id).ToArray();

    /// <summary>告白された子(<paramref name="isConfessed"/>)からもらえるキャラクタースタンプの ID。</summary>
    public static IReadOnlySet<string> RewardStamps(Func<string, bool> isConfessed) =>
        All.Where(h => isConfessed(h.Id)).SelectMany(h => h.RewardStamps).ToHashSet();

    /// <summary>管理者画面・URL 管理画面に並べる順(<see cref="All"/> と同じ <see cref="DisplayOrder"/> の順)。</summary>
    public static IReadOnlyList<Heroine> AdminOrder => All;

    /// <summary>管理者画面で、最初から解放しておく子(ゲストのずんだもんだけ)。</summary>
    public static IReadOnlyList<string> DefaultUnlocked { get; } = ["zundamon"];
}

/// <summary>ヒロインモードで使う絵(tools/ImagePrep で HerionImage から作る)。</summary>
/// <summary>局の結果の一言(負けたとき・好感度 MAX で勝ったとき)をランダムに選ぶ。</summary>
public static class HeroineLines
{
    /// <summary>
    /// <paramref name="count"/> 個の中から 1 つの番号(0 から)をランダムに選ぶ。2 個以上あれば、前の局と同じ番号(<paramref name="previous"/>)は続けない。
    /// 1 つも無ければ null。
    /// </summary>
    public static int? Pick(int count, int? previous, Random? random = null)
    {
        if (count <= 0) return null;
        random ??= Random.Shared;
        if (count == 1) return 0;
        int n = random.Next(previous is >= 0 && previous < count ? count - 1 : count);
        return previous is int p && p >= 0 && p < count && n >= p ? n + 1 : n;
    }
}

public static class HeroinePictures
{
    /// <summary>開始画面の背景。開くたびにランダムに 1 枚選ぶ。</summary>
    public static readonly IReadOnlyList<string> Backgrounds =
    [
        "images/heroine/backgrounds/deck.jpg",
        "images/heroine/backgrounds/deck_girls.jpg",
    ];

    /// <summary>
    /// 好感度が上がったときのご褒美の絵。ランダムに 1 枚選ぶ(前と同じ絵は続けて出さない)。
    /// memories_1〜6 は「桜灯りの四人、夕暮れの思い出」(2×3 の 6 コマ)をコマごとに分けたもの。
    /// </summary>
    public static readonly IReadOnlyList<string> Rewards =
    [
        "images/heroine/pictures/memories_1.jpg",   // 夕日を眺める四人の後ろ姿
        "images/heroine/pictures/memories_2.jpg",   // 四人で自撮り
        "images/heroine/pictures/memories_3.jpg",   // おしゃべりする二人
        "images/heroine/pictures/memories_4.jpg",   // 振り返る二人
        "images/heroine/pictures/memories_5.jpg",   // 四人で笑い合う
        "images/heroine/pictures/memories_6.jpg",   // 夕日の前の四人
        "images/heroine/pictures/sunset_deck.jpg",
    ];

    /// <summary>ずんだもんだけを解放したときの、キャラクター選択画面の背景(PC 用。スマホの縦長の画面では <see cref="ZundamonBackgroundPortrait"/>)。</summary>
    public const string ZundamonBackground = "images/heroine/backgrounds/zundamon_pc.webp";
    public const string ZundamonBackgroundPortrait = "images/heroine/backgrounds/zundamon_sp.webp";

    /// <summary>ずんだもんで勝ったときのご褒美の絵(立ち絵 2 枚と背景。相棒認定の場面の絵は、認定の前に見せないよう入れない)。</summary>
    public static readonly IReadOnlyList<string> ZundamonRewards =
    [
        "images/heroine/specials/zundamon_1.jpg",   // ずんだ餅を持った立ち絵
        "images/heroine/specials/zundamon_2.jpg",   // 手を振る立ち絵
        ZundamonBackground,
    ];

    /// <summary>その女の子で勝ったときのご褒美の絵(ずんだもんはずんだもんの絵だけ、ほかの子は <see cref="Rewards"/>)。</summary>
    public static IReadOnlyList<string> RewardsFor(string? heroineId) => heroineId == "zundamon" ? ZundamonRewards : Rewards;

    public static string Pick(IReadOnlyList<string> pictures) => pictures[Random.Shared.Next(pictures.Count)];

    /// <summary>ランダムに 1 枚選ぶ。<paramref name="previous"/>(前に出した絵)は、ほかに絵があれば選ばない。</summary>
    public static string Pick(IReadOnlyList<string> pictures, string? previous, Random? random = null)
    {
        var candidates = pictures.Where(p => p != previous).ToArray();
        if (candidates.Length == 0) candidates = [.. pictures];
        return candidates[(random ?? Random.Shared).Next(candidates.Length)];
    }
}
