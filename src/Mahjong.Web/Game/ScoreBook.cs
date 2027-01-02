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
        foreach (var e in entries)
            for (int seat = 0; seat < e.Names.Count; seat++)
            {
                string key = KeyOf(e, seat);
                if (!keys.Contains(key)) keys.Add(key);
                names[key] = e.Names[seat];   // 名前を変えていたら、最後の対局のときの名前にする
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
        Games = entries.Select(e =>
        {
            var points = new double?[keys.Count];
            for (int seat = 0; seat < e.Names.Count && seat < e.FinalScores.Count; seat++)
                points[keys.IndexOf(KeyOf(e, seat))] = (e.FinalScores[seat] - e.StartingPoints) / 1000.0;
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
    private const string Blue = "#1f5fbf", Line = "#6f9ade", Stripe = "#d7e5f8", Font = "'Hiragino Kaku Gothic ProN','Hiragino Sans','Yu Gothic','Meiryo',sans-serif";

    /// <summary>絵の幅(px)。</summary>
    public int Width => Margin * 2 + NumberWidth + Math.Max(Players.Count, 1) * HalfWidth * 2;

    /// <summary>絵の高さ(px)。</summary>
    public int Height => Margin * 2 + TitleHeight + NameHeight + SignHeight + (Rows + 1) * RowHeight;

    /// <summary>描く行の数(合計の行は除く)。</summary>
    public int Rows => Math.Max(MinRows, Games.Count);

    /// <summary>
    /// 紙のスコアシートに似せた絵を SVG で作る(画面に出し、画像・PDF にするときもこれを使う)。
    /// 左上に日付(<see cref="DateText"/>。<paramref name="now"/> は時刻が届いていないときの日付)、右上に「部屋番号：」(<paramref name="number"/>)を入れる。
    /// <paramref name="animate"/> なら画面用の演出を付ける: ペンが今回の対局の行を左から右へ通り、1P の列から順に点が書かれ、
    /// そのあと合計を低い順に 1 秒ごとに出す(動きは app.css の .sheet-pen・.sheet-ink・.sheet-total。出す時刻は要素ごとの animation-delay)。
    /// 保存する画像は演出なし(全部書いた状態)で作る。
    /// </summary>
    public string ToSvg(DateTime now, string? number, TimeZoneInfo? zone = null, bool animate = false)
    {
        int w = Width, h = Height;
        int left = Margin, top = Margin + TitleHeight, right = w - Margin;
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{w}\" height=\"{h}\" viewBox=\"0 0 {w} {h}\" font-family=\"{Font}\">");
        sb.Append(CultureInfo.InvariantCulture, $"<rect width=\"{w}\" height=\"{h}\" fill=\"#ffffff\"/>");

        // 見出し(スコアシート。その下の行の左に日付と時刻、右に部屋番号)
        sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{w / 2}\" y=\"{Margin + 32}\" text-anchor=\"middle\" font-size=\"28\" font-weight=\"bold\" fill=\"{Blue}\" letter-spacing=\"2\">スコアシート</text>");
        sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{left + 4}\" y=\"{Margin + 62}\" font-size=\"15\" font-weight=\"bold\" fill=\"{Blue}\">{DateText(now, zone)}</text>");
        sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{right - 4}\" y=\"{Margin + 62}\" text-anchor=\"end\" font-size=\"15\" font-weight=\"bold\" fill=\"{Blue}\">部屋番号：{Escape(number ?? "")}</text>");

        // 縞(奇数の対局の行を水色にする)と、合計の行
        int bodyTop = top + NameHeight + SignHeight;
        for (int r = 0; r < Rows; r++)
            if (r % 2 == 1) sb.Append(CultureInfo.InvariantCulture, $"<rect x=\"{left + NumberWidth}\" y=\"{bodyTop + r * RowHeight}\" width=\"{right - left - NumberWidth}\" height=\"{RowHeight}\" fill=\"{Stripe}\"/>");
        sb.Append(CultureInfo.InvariantCulture, $"<rect x=\"{left}\" y=\"{bodyTop + Rows * RowHeight}\" width=\"{right - left}\" height=\"{RowHeight}\" fill=\"#b9d1f2\"/>");

        // 外枠と横線
        sb.Append(CultureInfo.InvariantCulture, $"<rect x=\"{left}\" y=\"{top}\" width=\"{right - left}\" height=\"{h - Margin - top}\" fill=\"none\" stroke=\"{Blue}\" stroke-width=\"2\"/>");
        HLine(sb, left, right, top + NameHeight, 1);
        HLine(sb, left, right, bodyTop, 1.5);
        for (int r = 1; r <= Rows; r++) HLine(sb, left, right, bodyTop + r * RowHeight, r == Rows ? 2 : 1);

        // 左の欄(氏名・回数・1〜・合計)
        sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{left + NumberWidth / 2}\" y=\"{top + 28}\" text-anchor=\"middle\" font-size=\"14\" font-weight=\"bold\" fill=\"{Blue}\">氏名</text>");
        sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{left + NumberWidth / 2}\" y=\"{top + NameHeight + 18}\" text-anchor=\"middle\" font-size=\"12\" font-weight=\"bold\" fill=\"{Blue}\">回数</text>");
        for (int r = 0; r < Rows; r++)
            sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{left + NumberWidth / 2}\" y=\"{bodyTop + r * RowHeight + 28}\" text-anchor=\"middle\" font-size=\"20\" font-weight=\"bold\" fill=\"{Blue}\">{r + 1}</text>");
        sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{left + NumberWidth / 2}\" y=\"{bodyTop + Rows * RowHeight + 27}\" text-anchor=\"middle\" font-size=\"17\" font-weight=\"bold\" fill=\"{Blue}\">合計</text>");
        VLine(sb, left + NumberWidth, top, h - Margin, 2);

        // 人ごとの列(名前・+・−)
        for (int p = 0; p < Players.Count; p++)
        {
            int x = left + NumberWidth + p * HalfWidth * 2;
            if (p > 0) VLine(sb, x, top, h - Margin, 2);
            VLine(sb, x + HalfWidth, top + NameHeight, h - Margin, 1);
            sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{x + HalfWidth}\" y=\"{top + 29}\" text-anchor=\"middle\" font-size=\"{NameFontSize(Players[p])}\" font-weight=\"bold\" fill=\"#1d2b4a\">{Escape(Players[p])}</text>");
            sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{x + HalfWidth / 2}\" y=\"{top + NameHeight + 19}\" text-anchor=\"middle\" font-size=\"16\" font-weight=\"bold\" fill=\"{Blue}\">+</text>");
            sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{x + HalfWidth * 3 / 2}\" y=\"{top + NameHeight + 19}\" text-anchor=\"middle\" font-size=\"16\" font-weight=\"bold\" fill=\"{Blue}\">−</text>");
            for (int g = 0; g < Games.Count; g++)
                if (Games[g][p] is double v)
                    Cell(sb, x, bodyTop + g * RowHeight, v, bold: false,
                        animate && g == Games.Count - 1 ? Anim("sheet-ink", InkSeconds(p)) : "");
            Cell(sb, x, bodyTop + Rows * RowHeight, Totals[p], bold: true, animate ? Anim("sheet-total", TotalSeconds(p)) : "");
        }
        if (animate && Games.Count > 0)
        {
            // ペン(先を今回の行の左端に置き、CSS で右へ動かす。外の g で場所を決め、中の g を動かす)
            int penY = bodyTop + (Games.Count - 1) * RowHeight + 30;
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

    /// <summary>合計がいちばん多い人(同じ点なら全員。並びは列の順)。</summary>
    public IReadOnlyList<string> Leaders =>
        Players.Count == 0 ? [] : Enumerable.Range(0, Players.Count).Where(p => Totals[p] == Totals.Max()).Select(p => Players[p]).ToArray();

    private static string Anim(string cls, double seconds) =>
        string.Create(CultureInfo.InvariantCulture, $"class=\"{cls}\" style=\"animation-delay:{seconds:0.##}s\" ");

    /// <summary>点を「+」か「−」の欄に書く(0 は「+」の欄)。<paramref name="attrs"/> は画面の演出の class・style。</summary>
    private static void Cell(StringBuilder sb, int x, int y, double v, bool bold, string attrs = "")
    {
        int cx = v >= 0 ? x + HalfWidth - 10 : x + HalfWidth * 2 - 10;
        string color = v >= 0 ? "#1d2b4a" : "#d2384f";
        sb.Append(CultureInfo.InvariantCulture, $"<text {attrs}x=\"{cx}\" y=\"{y + 27}\" text-anchor=\"end\" font-size=\"{(bold ? 19 : 18)}\" {(bold ? "font-weight=\"bold\" " : "")}fill=\"{color}\">{Format(v)}</text>");
    }

    /// <summary>長い名前は字を小さくして欄に収める。</summary>
    private static int NameFontSize(string name) => name.Length <= 6 ? 17 : name.Length <= 9 ? 14 : name.Length <= 12 ? 11 : 9;   // 名前は 12 文字まで。同じ名前の (2) が付くと 15 文字になる

    private static void HLine(StringBuilder sb, int x1, int x2, int y, double width) =>
        sb.Append(CultureInfo.InvariantCulture, $"<line x1=\"{x1}\" y1=\"{y}\" x2=\"{x2}\" y2=\"{y}\" stroke=\"{Line}\" stroke-width=\"{width}\"/>");

    private static void VLine(StringBuilder sb, int x, int y1, int y2, double width) =>
        sb.Append(CultureInfo.InvariantCulture, $"<line x1=\"{x}\" y1=\"{y1}\" x2=\"{x}\" y2=\"{y2}\" stroke=\"{Line}\" stroke-width=\"{width}\"/>");

    private static string Escape(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    /// <summary>画面の SVG を画像にしたときのファイル名(score_20270102_1234.png など)。</summary>
    public static string FileName(DateTime date, string? number, string extension) =>
        $"score_{date:yyyyMMdd}{(string.IsNullOrEmpty(number) ? "" : "_" + number)}.{extension}";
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
    public static byte[] FromJpeg(byte[] jpeg, int width, int height)
    {
        // 余白を残して、縦横の比を保ったままページに収める(真ん中に置く)
        double scale = Math.Min((PageWidth - PageMargin * 2) / width, (PageHeight - PageMargin * 2) / height);
        double w = width * scale, h = height * scale;
        double x = (PageWidth - w) / 2, y = (PageHeight - h) / 2;
        string content = string.Create(CultureInfo.InvariantCulture, $"q {w:0.##} 0 0 {h:0.##} {x:0.##} {y:0.##} cm /Im0 Do Q");

        using var ms = new MemoryStream();
        var offsets = new List<long>();
        void Write(string s) { var b = Encoding.Latin1.GetBytes(s); ms.Write(b, 0, b.Length); }
        void Begin() { offsets.Add(ms.Position); Write($"{offsets.Count} 0 obj\n"); }

        Write("%PDF-1.4\n%\u00e2\u00e3\u00cf\u00d3\n");   // 2 行目はバイナリを含む印(ふつうの PDF と同じ)
        Begin(); Write("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Begin(); Write("<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
        Begin(); Write(string.Create(CultureInfo.InvariantCulture, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageWidth} {PageHeight}] /Resources << /XObject << /Im0 5 0 R >> >> /Contents 4 0 R >>\nendobj\n"));
        Begin(); Write($"<< /Length {content.Length} >>\nstream\n{content}\nendstream\nendobj\n");
        Begin(); Write($"<< /Type /XObject /Subtype /Image /Width {width} /Height {height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {jpeg.Length} >>\nstream\n");
        ms.Write(jpeg, 0, jpeg.Length);
        Write("\nendstream\nendobj\n");

        long xref = ms.Position;
        Write($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) Write($"{o:D10} 00000 n \n");
        Write($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return ms.ToArray();
    }
}
