using System.Globalization;
using System.Text;
using Mahjong.Online;

namespace Mahjong.Web.Game;

/// <summary>
/// 対戦で同じ部屋で続けて対局したときの「スコアシート」。サーバーが終局のたびに足す記録(<see cref="ScoreBookEntry"/>)を、
/// 人ごとの列・対局ごとの行の表にする。点は持ち点の初期値からの増減を 1000 点単位にしたもの(+12.3 など。全員の合計は 0)。
/// 途中で人が入れ替わっても分かるよう、列は人ごとに分ける(初めて出てきた順。サーバーが付ける印 <see cref="ScoreBookEntry.Keys"/> で見分け、
/// 無ければ名前で分ける)。列の名前は最後の対局のときの名前で、違う人が同じ名前なら後ろに (2) などを付ける。
/// </summary>
public sealed class ScoreBook
{
    /// <summary>2 戦目から、終局のあとにスコアシートを出す。</summary>
    public const int ShowFromGames = 2;

    /// <summary>空の行も含めて、少なくともこの数の行を描く(紙のスコアシートのように 5 行。画面で大きく見えるよう、行は少なめにする)。</summary>
    public const int MinRows = 5;

    public ScoreBook(IReadOnlyList<ScoreBookEntry> entries)
    {
        StartedUtc = entries.Select(e => e.StartedUtc).FirstOrDefault(t => t is not null);
        EndedUtc = entries.Select(e => e.EndedUtc).LastOrDefault(t => t is not null);
        // 席の人を見分ける印(サーバーが付けていなければ名前)
        static string KeyOf(ScoreBookEntry e, int seat) =>
            e.Keys is { } keys && seat < keys.Count && !string.IsNullOrEmpty(keys[seat]) ? keys[seat] : "name:" + e.Names[seat];
        var keys = new List<string>();
        var names = new Dictionary<string, string>();
        // 部屋主が手で入れた行(IsManual)の人は名前で分け、あとの対局で同じ名前の人が初めて出てきたら、その列につなげる
        var manualKeys = new HashSet<string>();
        var claimed = new HashSet<string>();
        var alias = new Dictionary<string, string>();
        var seatKeys = new List<string[]>();
        foreach (var e in entries)
        {
            var row = new string[e.Names.Count];
            for (int seat = 0; seat < e.Names.Count; seat++)
            {
                string key = KeyOf(e, seat);
                if (alias.TryGetValue(key, out var a)) key = a;
                else if (e.IsManual) manualKeys.Add(key);
                else if (!keys.Contains(key) && manualKeys.Contains("name:" + e.Names[seat]) && claimed.Add("name:" + e.Names[seat]))
                    key = alias[key] = "name:" + e.Names[seat];
                row[seat] = key;
                if (!keys.Contains(key)) keys.Add(key);
                names[key] = e.Names[seat];   // 名前を変えていたら、最後の対局のときの名前にする
            }
            seatKeys.Add(row);
        }
        // 違う人が同じ名前なら、2 人目から (2)・(3)… を付けて見分けられるようにする
        var players = new List<string>();
        foreach (var key in keys)
        {
            string name = names[key];
            int same = keys.TakeWhile(k => k != key).Count(k => names[k] == name);
            players.Add(same == 0 ? name : $"{name}({same + 1})");
        }
        Players = players;
        Games = entries.Select((e, i) =>
        {
            var points = new double?[keys.Count];
            for (int seat = 0; seat < e.Names.Count && seat < e.FinalScores.Count; seat++)
                points[keys.IndexOf(seatKeys[i][seat])] = (e.FinalScores[seat] - e.StartingPoints) / 1000.0;
            return (IReadOnlyList<double?>)points;
        }).ToList();
        Totals = Enumerable.Range(0, keys.Count).Select(p => Math.Round(Games.Sum(g => g[p] ?? 0), 1)).ToList();
    }

    /// <summary>1 戦目を始めた時刻(UTC。古いサーバーからは届かないので null のことがある)。</summary>
    public DateTime? StartedUtc { get; }

    /// <summary>最後の対局が終わった時刻(UTC。null のことがある)。</summary>
    public DateTime? EndedUtc { get; }

    /// <summary>
    /// スコアシートの日付(「2027年1月2日 9:05～10:30」。1 戦目を始めた時刻から最後の対局が終わった時刻まで)。
    /// 時刻は <paramref name="zone"/>(省略するとこの端末のタイムゾーン)に直す。時刻が届いていなければ <paramref name="now"/> の日付だけにする。
    /// </summary>
    public string DateText(DateTime now, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Local;
        DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
        var day = StartedUtc is DateTime s0 ? Local(s0) : now;
        string text = string.Create(CultureInfo.InvariantCulture, $"{day.Year}年{day.Month}月{day.Day}日");
        if (StartedUtc is DateTime s && EndedUtc is DateTime e)
        {
            DateTime ls = Local(s), le = Local(e);
            // 日をまたいだら、終わりにも日付を付ける(「23:30～1月3日 0:40」)
            string endDay = le.Date != ls.Date ? string.Create(CultureInfo.InvariantCulture, $"{le.Month}月{le.Day}日 ") : "";
            text += string.Create(CultureInfo.InvariantCulture, $" {ls:H:mm}～{endDay}{le:H:mm}");
        }
        return text;
    }

    /// <summary>列の名前(初めて出てきた順。違う人が同じ名前なら (2) などを付けたもの)。</summary>
    public IReadOnlyList<string> Players { get; }

    /// <summary>対局ごとの、列の順の点(その対局にいなかった人は null)。</summary>
    public IReadOnlyList<IReadOnlyList<double?>> Games { get; }

    /// <summary>列の順の合計。</summary>
    public IReadOnlyList<double> Totals { get; }

    /// <summary>点を「12.3」の形にする(符号は付けない。「+」「−」の欄で分ける)。</summary>
    public static string Format(double points) => Math.Abs(points).ToString("0.0", CultureInfo.InvariantCulture);

    // ───── 紙のスコアシートのような絵(SVG) ─────

    private const int NumberWidth = 64, HalfWidth = 78, TitleHeight = 70, NameHeight = 44, SignHeight = 26, RowHeight = 40, Margin = 16;
    private const string Blue = "#1f5fbf", Line = "#6f9ade", Stripe = "#d7e5f8";

    /// <summary>絵の幅(px)。</summary>
    public int Width => Margin * 2 + NumberWidth + Math.Max(Players.Count, 1) * HalfWidth * 2;

    /// <summary>絵の高さ(px)。</summary>
    public int Height => Margin * 2 + TitleHeight + NameHeight + SignHeight + (Rows + 1) * RowHeight;

    /// <summary>1 ページに描く対局の行の数。これを超えたら次のページに入る(紙のスコアシートの 1 枚分)。</summary>
    public const int RowsPerPage = 8;

    /// <summary>ページの数(8 行ごとに 1 ページ。対局が無くても 1)。</summary>
    public int PageCount => Math.Max(1, (Games.Count + RowsPerPage - 1) / RowsPerPage);

    /// <summary>いちばん新しい対局の行があるページ(0 から)。</summary>
    public int LastPage => PageCount - 1;

    /// <summary>描く行の数(合計の行は除く。1 ページなら対局の数(5 行より少なければ 5 行)、2 ページ以上ならどのページも 8 行)。</summary>
    public int Rows => PageCount == 1 ? Math.Max(MinRows, Games.Count) : RowsPerPage;

    /// <summary>そのページの終わりまでの列の順の合計(最後のページなら <see cref="Totals"/> と同じ)。</summary>
    public IReadOnlyList<double> PageTotals(int page)
    {
        int end = Math.Min(Games.Count, (Math.Clamp(page, 0, LastPage) + 1) * RowsPerPage);
        return Enumerable.Range(0, Players.Count).Select(p => Math.Round(Games.Take(end).Sum(g => g[p] ?? 0), 1)).ToList();
    }

    /// <summary>
    /// 紙のスコアシートに似せた絵を SVG で作る(画面に出し、画像・PDF にするときもこれを使う)。
    /// 左上に日付(<see cref="DateText"/>。<paramref name="now"/> は時刻が届いていないときの日付)、右上に「部屋番号：」(<paramref name="number"/>)を入れる。
    /// <paramref name="animate"/> なら画面用の演出を付ける: ペンが今回の対局の行を左から右へ通り、1P の列から順に点が書かれ、
    /// そのあと合計を低い順に 1 秒ごとに出す(動きは app.css の .sheet-pen・.sheet-ink・.sheet-total。出す時刻は要素ごとの animation-delay)。
    /// 保存する画像は演出なし(全部書いた状態)で作る。
    /// </summary>
    public string ToSvg(DateTime now, string? number, TimeZoneInfo? zone = null, bool animate = false, int page = -1)
    {
        page = page < 0 ? LastPage : Math.Min(page, LastPage);
        animate &= page == LastPage;   // 演出は、いちばん新しい対局の行があるページだけ
        int w = Width, h = Height;
        int left = Margin, top = Margin + TitleHeight, right = w - Margin;
        int bodyTop = top + NameHeight + SignHeight;
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{w}\" height=\"{h}\" viewBox=\"0 0 {w} {h}\" font-family=\"{Font}\">");
        foreach (var shape in Shapes(now, number, zone, animate, page)) shape.AppendSvg(sb);
        if (animate && Games.Count > 0)
        {
            // 合計を出すときに、その欄から光がはじける(総合 1 位の人は大きく金色に)
            int totalY = bodyTop + Rows * RowHeight + RowHeight / 2;
            var leaders = LeaderColumns;
            for (int p = 0; p < Players.Count; p++)
            {
                int x = left + NumberWidth + p * HalfWidth * 2;
                int cx = Totals[p] >= 0 ? x + HalfWidth / 2 : x + HalfWidth * 3 / 2;
                bool big = leaders.Contains(p);
                sb.Append(CultureInfo.InvariantCulture, $"<g transform=\"translate({cx},{totalY})\"><g {Anim(big ? "sheet-burst big" : "sheet-burst", TotalSeconds(p))}>");
                sb.Append($"<polygon points=\"{StarPoints(12, big ? 46 : 30, big ? 14 : 10)}\" fill=\"{(big ? "#ffc400" : "#ffe27a")}\" fill-opacity=\"0.85\"/>");
                sb.Append($"<circle r=\"{(big ? 16 : 10)}\" fill=\"#ffffff\" fill-opacity=\"0.55\"/>");
                sb.Append("</g></g>");
            }
            // 総合 1 位の人の名前の左上に王冠
            foreach (int p in leaders)
            {
                int x = left + NumberWidth + p * HalfWidth * 2;
                sb.Append(CultureInfo.InvariantCulture, $"<g transform=\"translate({x + 17},{top + 15}) rotate(-18)\"><g {Anim("sheet-crown", LeaderSeconds)}>");
                sb.Append("<polygon points=\"-13,7 -14,-7 -6,0 0,-11 6,0 14,-7 13,7\" fill=\"#ffc400\" stroke=\"#a06a00\" stroke-width=\"1.4\" stroke-linejoin=\"round\"/>");
                sb.Append("<circle cx=\"0\" cy=\"2\" r=\"2.2\" fill=\"#d2384f\"/>");
                sb.Append("</g></g>");
            }
            // ペン(先を今回の行の左端に置き、CSS で右へ動かす。外の g で場所を決め、中の g を動かす)
            int penY = bodyTop + (Games.Count - 1 - page * RowsPerPage) * RowHeight + 30;
            int dx = right - (left + NumberWidth);
            sb.Append(CultureInfo.InvariantCulture, $"<g transform=\"translate({left + NumberWidth},{penY})\"><g class=\"sheet-pen\" style=\"--pen-dx:{dx}px;--pen-dur:{PenSeconds:0.##}s;animation-delay:{PenStartSeconds:0.##}s\">");
            sb.Append("<polygon points=\"0,0 5,-15 15,-5\" fill=\"#1d2b4a\"/>");
            sb.Append("<polygon points=\"5,-15 35,-45 45,-35 15,-5\" fill=\"#f2b233\" stroke=\"#8a5a00\" stroke-width=\"1.2\"/>");
            sb.Append($"<polygon points=\"35,-45 46,-56 56,-46 45,-35\" fill=\"{Blue}\"/>");
            sb.Append("</g></g>");
        }
        sb.Append("</svg>");
        return sb.ToString();
    }

    /// <summary>
    /// 表の絵を、四角・線・字の並びにしたもの(描く順)。SVG(<see cref="ToSvg"/>)と、保存する画像を canvas に直接描くとき(ScoreBookView)の両方で使う
    /// (SVG を画像の部品に読み込んで canvas に描くと、iPhone などのブラウザで点の字が抜けた画像になることがあったため、保存する画像は canvas に直接描く)。
    /// <paramref name="animate"/> なら、今回の行の点と合計に画面の演出の class・style を付ける。
    /// </summary>
    public IReadOnlyList<SheetShape> Shapes(DateTime now, string? number, TimeZoneInfo? zone = null, bool animate = false, int page = -1)
    {
        page = page < 0 ? LastPage : Math.Min(page, LastPage);
        animate &= page == LastPage;
        int first = page * RowsPerPage;   // このページの 1 行目の対局
        int latestRow = Games.Count - 1 - first;   // 今回の対局の行(このページの中の番号)
        var totals = PageTotals(page);
        int w = Width, h = Height;
        int left = Margin, top = Margin + TitleHeight, right = w - Margin;
        var list = new List<SheetShape> { new SheetRect(0, 0, w, h, "#ffffff") };

        // 見出し(スコアシート。2 ページ以上なら「(1/2)」を付ける。その下の行の左に日付と時刻、右に部屋番号)
        string title = PageCount > 1 ? $"スコアシート ({page + 1}/{PageCount})" : "スコアシート";
        list.Add(new SheetText(w / 2, Margin + 32, title, 28, true, Blue, SheetAnchor.Middle, LetterSpacing: 2));
        list.Add(new SheetText(left + 4, Margin + 62, DateText(now, zone), 15, true, Blue));
        list.Add(new SheetText(right - 4, Margin + 62, "部屋番号：" + (number ?? ""), 15, true, Blue, SheetAnchor.End));

        // 縞(奇数の対局の行を水色にする)と、合計の行
        int bodyTop = top + NameHeight + SignHeight;
        for (int r = 0; r < Rows; r++)
            if (r % 2 == 1) list.Add(new SheetRect(left + NumberWidth, bodyTop + r * RowHeight, right - left - NumberWidth, RowHeight, Stripe));
        list.Add(new SheetRect(left, bodyTop + Rows * RowHeight, right - left, RowHeight, "#b9d1f2"));
        if (animate && Games.Count > 0)
        {
            // 画面の演出: ペンが通る今回の行を光らせる帯と、総合 1 位の人の列を金色に光らせる帯(字の下に敷く)
            list.Add(new SheetRect(left + NumberWidth, bodyTop + latestRow * RowHeight, right - left - NumberWidth, RowHeight, "#fff1a8",
                Attrs: Anim("sheet-row-glow", PenStartSeconds)));
            foreach (int p in LeaderColumns)
                list.Add(new SheetRect(left + NumberWidth + p * HalfWidth * 2, top, HalfWidth * 2, h - Margin - top, "#ffd54a",
                    Attrs: Anim("sheet-gold", LeaderSeconds - RevealIntervalSeconds)));
        }

        // 外枠と横線
        list.Add(new SheetRect(left, top, right - left, h - Margin - top, null, Blue, 2));
        list.Add(new SheetLine(left, top + NameHeight, right, top + NameHeight, Line, 1));
        list.Add(new SheetLine(left, bodyTop, right, bodyTop, Line, 1.5));
        for (int r = 1; r <= Rows; r++) list.Add(new SheetLine(left, bodyTop + r * RowHeight, right, bodyTop + r * RowHeight, Line, r == Rows ? 2 : 1));

        // 左の欄(氏名・回数・1〜・合計)
        list.Add(new SheetText(left + NumberWidth / 2, top + 28, "氏名", 14, true, Blue, SheetAnchor.Middle));
        list.Add(new SheetText(left + NumberWidth / 2, top + NameHeight + 18, "回数", 12, true, Blue, SheetAnchor.Middle));
        for (int r = 0; r < Rows; r++)
            list.Add(new SheetText(left + NumberWidth / 2, bodyTop + r * RowHeight + 28, (first + r + 1).ToString(CultureInfo.InvariantCulture), 20, true, Blue, SheetAnchor.Middle));
        list.Add(new SheetText(left + NumberWidth / 2, bodyTop + Rows * RowHeight + 27, "合計", 17, true, Blue, SheetAnchor.Middle));
        list.Add(new SheetLine(left + NumberWidth, top, left + NumberWidth, h - Margin, Line, 2));

        // 人ごとの列(名前・+・−)
        for (int p = 0; p < Players.Count; p++)
        {
            int x = left + NumberWidth + p * HalfWidth * 2;
            if (p > 0) list.Add(new SheetLine(x, top, x, h - Margin, Line, 2));
            list.Add(new SheetLine(x + HalfWidth, top + NameHeight, x + HalfWidth, h - Margin, Line, 1));
            list.Add(new SheetText(x + HalfWidth, top + 29, Players[p], NameFontSize(Players[p]), true, "#1d2b4a", SheetAnchor.Middle));
            list.Add(new SheetText(x + HalfWidth / 2, top + NameHeight + 19, "+", 16, true, Blue, SheetAnchor.Middle));
            list.Add(new SheetText(x + HalfWidth * 3 / 2, top + NameHeight + 19, "−", 16, true, Blue, SheetAnchor.Middle));
            for (int r = 0; r < RowsPerPage && first + r < Games.Count; r++)
                if (Games[first + r][p] is double v)
                    list.Add(Cell(x, bodyTop + r * RowHeight, v, bold: false,
                        animate && r == latestRow ? Anim("sheet-ink", InkSeconds(p)) : null));
            list.Add(Cell(x, bodyTop + Rows * RowHeight, totals[p], bold: true, animate ? Anim("sheet-total", TotalSeconds(p)) : null));
        }
        return list;
    }

    /// <summary>字に使うフォント(SVG の font-family と canvas の font)。</summary>
    public const string Font = "'Hiragino Kaku Gothic ProN','Hiragino Sans','Yu Gothic','Meiryo',sans-serif";

    // ───── 画面の演出の時刻(秒。スコアシートを開いてから) ─────

    /// <summary>ペンが動き始める時刻。</summary>
    public const double PenStartSeconds = 0.5;

    /// <summary>ペンが 1 人分の列を通る時間。</summary>
    public const double PenColumnSeconds = 0.7;

    /// <summary>合計を 1 人ずつ出す間。</summary>
    public const double RevealIntervalSeconds = 1.0;

    /// <summary>ペンが左から右まで通る時間。</summary>
    public double PenSeconds => Math.Max(Players.Count, 1) * PenColumnSeconds;

    /// <summary>今回の行の p 番目の列の点を書く時刻(ペンがその列の真ん中を通ったとき)。</summary>
    public double InkSeconds(int p) => PenStartSeconds + (p + 0.5) * PenColumnSeconds;

    /// <summary>合計を出す順(低い順。同じ点なら左の列から)。</summary>
    public IReadOnlyList<int> RevealOrder => Enumerable.Range(0, Players.Count).OrderBy(p => Totals[p]).ThenBy(p => p).ToArray();

    /// <summary>p 番目の列の合計を出す時刻(ペンが通り終わってから 1 秒ごと)。</summary>
    public double TotalSeconds(int p) => PenStartSeconds + PenSeconds + RevealIntervalSeconds * (1 + RevealOrder.ToList().IndexOf(p));

    /// <summary>「現在総合1位は〇〇です!」を出す時刻(最後の合計を出してから 1 秒あと)。</summary>
    public double LeaderSeconds => PenStartSeconds + PenSeconds + RevealIntervalSeconds * (Players.Count + 1);

    /// <summary>ペンが書き終わり、合計の発表の前のドラムロールを鳴らす時刻。</summary>
    public double DrumSeconds => PenStartSeconds + PenSeconds;

    /// <summary>合計がいちばん多い人の列(同じ点なら全員。人がいなければ空)。</summary>
    public IReadOnlyList<int> LeaderColumns =>
        Players.Count == 0 ? [] : Enumerable.Range(0, Players.Count).Where(p => Totals[p] == Totals.Max()).ToArray();

    /// <summary>光がはじける形(尖りが n 本の星。外の半径 r1、内の半径 r2)の点の並び。</summary>
    private static string StarPoints(int n, double r1, double r2) =>
        string.Join(" ", Enumerable.Range(0, n * 2).Select(i =>
        {
            double a = Math.PI * i / n, r = i % 2 == 0 ? r1 : r2;
            return string.Create(CultureInfo.InvariantCulture, $"{Math.Sin(a) * r:0.#},{-Math.Cos(a) * r:0.#}");
        }));

    /// <summary>合計がいちばん多い人(同じ点なら全員。並びは列の順)。</summary>
    public IReadOnlyList<string> Leaders =>
        Players.Count == 0 ? [] : Enumerable.Range(0, Players.Count).Where(p => Totals[p] == Totals.Max()).Select(p => Players[p]).ToArray();

    private static string Anim(string cls, double seconds) =>
        string.Create(CultureInfo.InvariantCulture, $"class=\"{cls}\" style=\"animation-delay:{seconds:0.##}s\" ");

    /// <summary>点を「+」か「−」の欄に書く(0 は「+」の欄)。<paramref name="attrs"/> は画面の演出の class・style。</summary>
    private static SheetText Cell(int x, int y, double v, bool bold, string? attrs)
    {
        int cx = v >= 0 ? x + HalfWidth - 10 : x + HalfWidth * 2 - 10;
        string color = v >= 0 ? "#1d2b4a" : "#d2384f";
        return new SheetText(cx, y + 27, Format(v), bold ? 19 : 18, bold, color, SheetAnchor.End, Attrs: attrs);
    }

    /// <summary>長い名前は字を小さくして欄に収める。</summary>
    private static int NameFontSize(string name) => name.Length <= 6 ? 17 : name.Length <= 9 ? 14 : name.Length <= 12 ? 11 : 9;   // 名前は 12 文字まで。同じ名前の (2) が付くと 15 文字になる

    internal static string Escape(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>画面の SVG を画像にしたときのファイル名(score_20270102_1234.png など)。</summary>
    public static string FileName(DateTime date, string? number, string extension, int? page = null) =>
        $"score_{date:yyyyMMdd}{(string.IsNullOrEmpty(number) ? "" : "_" + number)}{(page is int p ? $"_p{p + 1}" : "")}.{extension}";
}

/// <summary>スコアシートの絵の部品(四角・線・字)。</summary>
public abstract record SheetShape
{
    /// <summary>SVG の要素として書き足す。</summary>
    public abstract void AppendSvg(StringBuilder sb);
}

/// <summary>四角(<see cref="Fill"/> が null なら塗らない。<see cref="Stroke"/> が null なら枠を描かない)。</summary>
public sealed record SheetRect(double X, double Y, double W, double H, string? Fill, string? Stroke = null, double StrokeWidth = 0, string? Attrs = null) : SheetShape
{
    public override void AppendSvg(StringBuilder sb) =>
        sb.Append(CultureInfo.InvariantCulture, $"<rect {Attrs}x=\"{X}\" y=\"{Y}\" width=\"{W}\" height=\"{H}\" fill=\"{Fill ?? "none"}\"{(Stroke is null ? "" : string.Create(CultureInfo.InvariantCulture, $" stroke=\"{Stroke}\" stroke-width=\"{StrokeWidth}\""))}/>");
}

/// <summary>線。</summary>
public sealed record SheetLine(double X1, double Y1, double X2, double Y2, string Stroke, double Width) : SheetShape
{
    public override void AppendSvg(StringBuilder sb) =>
        sb.Append(CultureInfo.InvariantCulture, $"<line x1=\"{X1}\" y1=\"{Y1}\" x2=\"{X2}\" y2=\"{Y2}\" stroke=\"{Stroke}\" stroke-width=\"{Width}\"/>");
}

/// <summary>字の横の位置の基準(左端・真ん中・右端)。</summary>
public enum SheetAnchor { Start, Middle, End }

/// <summary>字(<see cref="Y"/> は字の下の線の位置)。<see cref="Attrs"/> は画面の演出の class・style(SVG だけ)。</summary>
public sealed record SheetText(double X, double Y, string Text, int Size, bool Bold, string Fill, SheetAnchor Anchor = SheetAnchor.Start, double LetterSpacing = 0, string? Attrs = null) : SheetShape
{
    public override void AppendSvg(StringBuilder sb)
    {
        string anchor = Anchor switch { SheetAnchor.Middle => " text-anchor=\"middle\"", SheetAnchor.End => " text-anchor=\"end\"", _ => "" };
        sb.Append(CultureInfo.InvariantCulture, $"<text {Attrs}x=\"{X}\" y=\"{Y}\"{anchor} font-size=\"{Size}\"{(Bold ? " font-weight=\"bold\"" : "")} fill=\"{Fill}\"{(LetterSpacing > 0 ? string.Create(CultureInfo.InvariantCulture, $" letter-spacing=\"{LetterSpacing}\"") : "")}>{ScoreBook.Escape(Text)}</text>");
    }
}

/// <summary>
/// JPEG の画像 1 枚だけを A4 横の 1 ページに載せた PDF を作る(スコアシートの PDF 用)。
/// 文字は画像の中にあるので、PDF のフォントは使わない。
/// </summary>
public static class ImagePdf
{
    /// <summary>A4 横の大きさ(ポイント)。</summary>
    public const double PageWidth = 842, PageHeight = 595;

    private const double PageMargin = 28;

    /// <summary>JPEG のバイト列と、その画像の幅・高さ(px)から PDF を作る。</summary>
    public static byte[] FromJpeg(byte[] jpeg, int width, int height) => FromJpegs([(jpeg, width, height)]);

    /// <summary>JPEG ごとに 1 ページにした PDF を作る(スコアシートが 2 ページ以上のとき)。</summary>
    public static byte[] FromJpegs(IReadOnlyList<(byte[] Jpeg, int Width, int Height)> images)
    {
        using var ms = new MemoryStream();
        var offsets = new List<long>();
        void Write(string s) { var b = Encoding.Latin1.GetBytes(s); ms.Write(b, 0, b.Length); }
        void Begin() { offsets.Add(ms.Position); Write($"{offsets.Count} 0 obj\n"); }

        // 1 カタログ、2 ページの並び、そのあと 1 ページごとに ページ・中身・画像 の 3 つ
        int n = images.Count;
        Write("%PDF-1.4\n%\u00e2\u00e3\u00cf\u00d3\n");   // 2 行目はバイナリを含む印(ふつうの PDF と同じ)
        Begin(); Write("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Begin(); Write($"<< /Type /Pages /Kids [{string.Join(" ", Enumerable.Range(0, n).Select(i => $"{3 + i * 3} 0 R"))}] /Count {n} >>\nendobj\n");
        for (int i = 0; i < n; i++)
        {
            var (jpeg, width, height) = images[i];
            int pageObj = 3 + i * 3;
            // 余白を残して、縦横の比を保ったままページに収める(真ん中に置く)
            double scale = Math.Min((PageWidth - PageMargin * 2) / width, (PageHeight - PageMargin * 2) / height);
            double w = width * scale, h = height * scale;
            double x = (PageWidth - w) / 2, y = (PageHeight - h) / 2;
            string content = string.Create(CultureInfo.InvariantCulture, $"q {w:0.##} 0 0 {h:0.##} {x:0.##} {y:0.##} cm /Im0 Do Q");
            Begin(); Write(string.Create(CultureInfo.InvariantCulture, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth} {PageHeight}] /Resources << /XObject << /Im0 {pageObj + 2} 0 R >> >> /Contents {pageObj + 1} 0 R >>\nendobj\n"));
            Begin(); Write($"<< /Length {content.Length} >>\nstream\n{content}\nendstream\nendobj\n");
            Begin(); Write($"<< /Type /XObject /Subtype /Image /Width {width} /Height {height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {jpeg.Length} >>\nstream\n");
            ms.Write(jpeg, 0, jpeg.Length);
            Write("\nendstream\nendobj\n");
        }

        long xref = ms.Position;
        Write($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) Write($"{o:D10} 00000 n \n");
        Write($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return ms.ToArray();
    }
}
