using System.Text;
using System.Xml.Linq;
using Mahjong.Online;
using Mahjong.Web.Components;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

public class ScoreBookTests
{
    private static ScoreBookEntry Entry(string[] names, int[] scores, int start = 25000) => new(names, scores, start, 4);

    [Fact]
    public void 列は名前ごとに初めて出てきた順で_点は持ち点からの増減を1000点単位にし_合計を出す()
    {
        var book = new ScoreBook([
            Entry(["A", "B", "CPU1", "CPU2"], [40000, 20000, 25000, 15000]),
            Entry(["B", "A", "CPU1", "C"], [32300, 18700, 30000, 19000]),   // 席が入れ替わり、CPU2 の代わりに C が入った
        ]);
        Assert.Equal(["A", "B", "CPU1", "CPU2", "C"], book.Players);
        Assert.Equal([15.0, -5.0, 0.0, -10.0, null], book.Games[0]);
        Assert.Equal([-6.3, 7.3, 5.0, null, -6.0], book.Games[1]);
        Assert.Equal([8.7, 2.3, 5.0, -10.0, -6.0], book.Totals);
        Assert.Equal("6.3", ScoreBook.Format(-6.3));
        Assert.Equal(ScoreBook.MinRows, book.Rows);   // 5 戦までは 5 行の紙のように描く
    }

    [Fact]
    public void サーバーの印で人を見分け_抜けた人と同じ名前の人が入っても別の列にし_名前を変えた人は同じ列にする()
    {
        var book = new ScoreBook([
            Entry(["ゲスト", "B", "CPU1", "CPU2"], [40000, 20000, 25000, 15000]) with { Keys = ["p1", "p2", "cpu:CPU1", "cpu:CPU2"] },
            // p1 が抜けて、新しく入った p3 も「ゲスト」。p2 は名前を「ビー」に変えた
            Entry(["ゲスト", "ビー", "CPU1", "CPU2"], [30000, 30000, 20000, 20000]) with { Keys = ["p3", "p2", "cpu:CPU1", "cpu:CPU2"] },
        ]);
        Assert.Equal(["ゲスト", "ビー", "CPU1", "CPU2", "ゲスト(2)"], book.Players);
        Assert.Equal([null, 5.0, -5.0, -5.0, 5.0], book.Games[1]);
        Assert.Equal([15.0, 0.0, -5.0, -15.0, 5.0], book.Totals);
    }

    [Fact]
    public void 三人打ちは持ち点35000点からの増減にする()
    {
        var book = new ScoreBook([Entry(["A", "B", "C"], [50000, 30000, 25000], start: 35000)]);
        Assert.Equal([15.0, -5.0, -10.0], book.Games[0]);
    }

    [Fact]
    public void 絵はSVGとして読め_見出し_名前_点が入り_名前の記号は書き換える()
    {
        var book = new ScoreBook([
            Entry(["<A&B>", "B", "CPU1", "CPU2"], [40000, 20000, 25000, 15000]),
            Entry(["<A&B>", "B", "CPU1", "CPU2"], [30000, 30000, 20000, 20000]),
        ]);
        string svg = book.ToSvg(new DateTime(2027, 1, 2), "1234");
        var doc = XDocument.Parse(svg);   // 正しい XML(名前の < & > が書き換えてある)
        string text = string.Concat(doc.Descendants().Where(e => e.Name.LocalName == "text").Select(e => e.Value + "|"));
        Assert.Contains("スコアシート|", text);
        Assert.Contains("2027年1月2日|", text);   // 古いサーバーで時刻が届かないときは日付だけ
        Assert.Contains("部屋番号：1234|", text);
        Assert.Contains("<A&B>|", text);
        Assert.Contains("合計|", text);
        Assert.Contains("20.0|", text);   // <A&B> の合計 +20.0
        Assert.Equal(book.Width.ToString(), doc.Root!.Attribute("width")!.Value);
        Assert.Equal(book.Height.ToString(), doc.Root!.Attribute("height")!.Value);
    }

    [Fact]
    public void 日付は1戦目を始めた時刻から最後の対局が終わった時刻までを_端末のタイムゾーンで書く()
    {
        var tokyo = TimeZoneInfo.CreateCustomTimeZone("JST", TimeSpan.FromHours(9), "JST", "JST");
        var book = new ScoreBook([
            Entry(["A", "B", "C", "D"], [25000, 25000, 25000, 25000]) with { StartedUtc = new DateTime(2027, 1, 2, 0, 5, 0, DateTimeKind.Utc), EndedUtc = new DateTime(2027, 1, 2, 0, 50, 0, DateTimeKind.Utc) },
            Entry(["A", "B", "C", "D"], [25000, 25000, 25000, 25000]) with { StartedUtc = new DateTime(2027, 1, 2, 0, 52, 0, DateTimeKind.Utc), EndedUtc = new DateTime(2027, 1, 2, 1, 30, 0, DateTimeKind.Utc) },
        ]);
        Assert.Equal("2027年1月2日 9:05～10:30", book.DateText(new DateTime(2030, 5, 5), tokyo));
        string svg = book.ToSvg(new DateTime(2030, 5, 5), "1234", tokyo);
        Assert.Contains(">2027年1月2日 9:05～10:30<", svg);
        var overnight = new ScoreBook([Entry(["A", "B", "C", "D"], [25000, 25000, 25000, 25000]) with { StartedUtc = new DateTime(2027, 1, 2, 14, 30, 0, DateTimeKind.Utc), EndedUtc = new DateTime(2027, 1, 2, 15, 40, 0, DateTimeKind.Utc) }]);
        Assert.Equal("2027年1月2日 23:30～1月3日 0:40", overnight.DateText(new DateTime(2030, 5, 5), tokyo));   // 日をまたいだら終わりにも日付
        Assert.Equal("2030年5月5日", new ScoreBook([Entry(["A", "B", "C"], [35000, 35000, 35000], 35000)]).DateText(new DateTime(2030, 5, 5), tokyo));
    }

    [Fact]
    public void 画面の演出は_ペンが今回の行を左から書き_合計を低い順に1秒ごとに出し_最後に総合1位を出す()
    {
        var book = new ScoreBook([
            Entry(["A", "B", "C", "D"], [40000, 20000, 25000, 15000]),
            Entry(["A", "B", "C", "D"], [20000, 40000, 25000, 15000]),
        ]);   // 合計 A +10.0・B +10.0・C 0.0・D −20.0
        Assert.Equal([3, 2, 0, 1], book.RevealOrder);   // 低い順(同じ点なら左の列から)
        Assert.Equal(["A", "B"], book.Leaders);   // 同じ点の 1 位は全員
        Assert.True(book.InkSeconds(0) < book.InkSeconds(1));   // 1P から書く
        double afterPen = ScoreBook.PenStartSeconds + book.PenSeconds;
        Assert.Equal(afterPen + 1, book.TotalSeconds(3), 3);
        Assert.Equal(afterPen + 4, book.TotalSeconds(1), 3);
        Assert.Equal(afterPen + 5, book.LeaderSeconds, 3);
        string animated = book.ToSvg(new DateTime(2027, 1, 2), "1", animate: true);
        XDocument.Parse(animated);
        Assert.Contains("class=\"sheet-pen\"", animated);
        Assert.Equal(4, System.Text.RegularExpressions.Regex.Matches(animated, "class=\"sheet-ink\"").Count);   // 今回(2 戦目)の行だけ
        Assert.Equal(4, System.Text.RegularExpressions.Regex.Matches(animated, "class=\"sheet-total\"").Count);
        string saved = book.ToSvg(new DateTime(2027, 1, 2), "1");
        Assert.DoesNotContain("sheet-", saved);   // 保存する画像は演出なし
    }

    [Fact]
    public void 多く対局すると行を増やす()
    {
        var entries = Enumerable.Range(0, 11).Select(_ => Entry(["A", "B", "C", "D"], [25000, 25000, 25000, 25000])).ToList();
        Assert.Equal(11, new ScoreBook(entries).Rows);
    }

    [Fact]
    public void ファイル名は日付と部屋番号から作る()
    {
        Assert.Equal("score_20270102_1234.png", ScoreBook.FileName(new DateTime(2027, 1, 2), "1234", "png"));
        Assert.Equal("score_20270102.pdf", ScoreBook.FileName(new DateTime(2027, 1, 2), null, "pdf"));
    }

    [Fact]
    public void PDFはJPEGを1ページに載せ_相互参照の位置が合っている()
    {
        byte[] jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 0xFF, 0xD9];
        byte[] pdf = ImagePdf.FromJpeg(jpeg, 1200, 600);
        string s = Encoding.Latin1.GetString(pdf);
        Assert.StartsWith("%PDF-1.4", s);
        Assert.EndsWith("%%EOF\n", s);
        Assert.Contains("/Width 1200 /Height 600", s);
        Assert.Contains($"/Filter /DCTDecode /Length {jpeg.Length}", s);
        Assert.Contains(Encoding.Latin1.GetString(jpeg), s);   // 画像はそのまま入っている
        // startxref が xref の位置を指し、各オブジェクトの位置が「n 0 obj」を指している
        int startxref = int.Parse(s[(s.LastIndexOf("startxref\n") + 10)..].Split('\n')[0]);
        Assert.StartsWith("xref\n0 6\n", s[startxref..]);
        var offsets = s[startxref..].Split('\n').Skip(3).Take(5).Select(l => int.Parse(l[..10])).ToList();
        for (int i = 0; i < offsets.Count; i++) Assert.StartsWith($"{i + 1} 0 obj", s[offsets[i]..]);
    }

    [Fact]
    public void 案内文つきのコピーは案内文の下にURLを付ける()
    {
        string text = ShareMessage.With("https://example.com/?t=abc");
        Assert.StartsWith("アプリのインストールもログインもいらない、無料の麻雀アプリです。", text);
        Assert.Contains("自由にご使用ください。", text);
        Assert.EndsWith("\nhttps://example.com/?t=abc", text);
    }

    [Theory]
    [InlineData("https://x.github.io/app/admin", true)]
    [InlineData("https://x.github.io/app/admin/links", true)]
    [InlineData("https://x.github.io/app/admin?from=credits", true)]
    [InlineData("https://x.github.io/app/", false)]
    [InlineData("https://x.github.io/app/?t=abc&mode=battle", false)]
    [InlineData("https://x.github.io/app/administrator", false)]
    public void 管理者画面では画面を黒くしない(string uri, bool admin)
    {
        Assert.Equal(admin, ScreenShield.IsAdminPage(uri, "https://x.github.io/app/"));
    }
}

public class MeetupTests
{
    [Fact]
    public void 管理者が選んだときだけURLにmeetupを付け_URL管理画面で付け外しできる()
    {
        string on = GameModes.ShareUrl("https://x/", [GameMode.Normal, GameMode.Battle], meetup: true);
        string off = GameModes.ShareUrl("https://x/", [GameMode.Normal, GameMode.Battle]);
        Assert.EndsWith("&meetup=1", on);
        Assert.DoesNotContain("meetup", off);
        Assert.True(GameModes.ParseMeetup("1"));
        Assert.False(GameModes.ParseMeetup(null));
        Assert.False(GameModes.ParseMeetup("0"));

        var link = new ShareLink("abc", DateTimeOffset.UtcNow, true, "modes=normal,battle");
        Assert.False(ShareLinks.MeetupOf(link));
        var list = new ShareLinkList([link]).SetMeetup("abc", true);
        Assert.True(ShareLinks.MeetupOf(list.Links[0]));
        Assert.Equal("modes=normal,battle&meetup=1", list.Links[0].Query);
        Assert.Equal("modes=normal,battle", list.SetMeetup("abc", false).Links[0].Query);
        Assert.StartsWith("https://atsumaru-curo.onrender.com", GameModes.MeetupUrl);
    }
}
