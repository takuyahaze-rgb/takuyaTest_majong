// 和了したときの「WIN」(和了した人)と「LOSE」(放銃した人・ツモで払った人)の演出の画像と効果音。
// 画像はほかの演出と同じ「黒い筆の帯 + 縁取りした太い文字」の調子、効果音は簡単な音を足し合わせて作る(声ではない)。
// 素材フォルダ mahjong_result_effects/ に保存し、アプリ用に wwwroot/images/effects/・wwwroot/sounds/se/ に写す。
//
// 使い方(麻雀フォルダで): dotnet run --project tools/EffectGen -- --result

using System.Drawing;

static class ResultEffects
{
    /// <summary>青と灰色(LOSE)。</summary>
    public static readonly Palette Lose = new(
        Color.FromArgb(24, 80, 140, 255),
        Color.FromArgb(255, 10, 20, 50),
        [Color.FromArgb(255, 235, 242, 255), Color.FromArgb(255, 160, 185, 230), Color.FromArgb(255, 95, 120, 180), Color.FromArgb(255, 60, 70, 120)],
        [0f, 0.35f, 0.7f, 1f],
        [Color.FromArgb(0, 80, 120, 220), Color.FromArgb(255, 120, 160, 240), Color.FromArgb(255, 210, 225, 255), Color.FromArgb(255, 120, 160, 240), Color.FromArgb(0, 80, 120, 220)],
        Color.FromArgb(200, 215, 255));


    /// <summary>
    /// 名札の横に小さく出すので、帯の演出画像より文字を大きくした札を描く(600×240 の透過 PNG)。
    /// 黒い札に色の縁、太い英字に縁取り・グラデーション・つや。WIN は周りにきらめきを散らす。
    /// </summary>
    public static Bitmap DrawBadge(string label, Palette p, Color border, bool sparkle)
    {
        const int W = 600, H = 240;
        var bmp = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        // 札(角の丸い黒。縁は色)
        var card = new RectangleF(30, 40, W - 60, H - 80);
        using (var path = RoundRect(card, 36))
        {
            using var bg = new System.Drawing.Drawing2D.LinearGradientBrush(card, Color.FromArgb(235, 30, 30, 36), Color.FromArgb(235, 8, 8, 12), 90f);
            g.FillPath(bg, path);
            using var pen = new Pen(border, 8);
            g.DrawPath(pen, path);
        }

        // 文字
        var family = new[] { "Arial Black", "Impact", "Segoe UI Black", "Arial" }
            .Select(n => FontFamily.Families.FirstOrDefault(f => f.Name == n)).First(f => f is not null)!;
        using var text = new System.Drawing.Drawing2D.GraphicsPath();
        text.AddString(label, family, (int)FontStyle.Bold, 140, new PointF(0, 0), StringFormat.GenericTypographic);
        var b = text.GetBounds();
        using (var m = new System.Drawing.Drawing2D.Matrix())
        {
            float k = Math.Min((card.Width - 90) / b.Width, (card.Height - 4) / b.Height);
            m.Translate(W / 2f, H / 2f);
            m.Scale(k, k);
            m.Translate(-(b.X + b.Width / 2), -(b.Y + b.Height / 2));
            text.Transform(m);
        }
        b = text.GetBounds();
        for (int w = 40; w >= 18; w -= 5)
        {
            using var glow = new Pen(Color.FromArgb(Math.Min(255, p.Glow.A * 2), p.Glow), w) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
            g.DrawPath(glow, text);
        }
        using (var dark = new Pen(p.Edge, 16) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round }) g.DrawPath(dark, text);
        using (var white = new Pen(Color.FromArgb(255, 255, 250, 235), 7) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round }) g.DrawPath(white, text);
        using (var fill = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(b.X, b.Y - 2, b.Width, b.Height + 4), Color.Empty, Color.Empty, 90f))
        {
            fill.InterpolationColors = new System.Drawing.Drawing2D.ColorBlend
            {
                Colors = p.Fill,
                Positions = Enumerable.Range(0, p.Fill.Length).Select(i => p.FillPositions?[i] ?? i / (float)(p.Fill.Length - 1)).ToArray(),
            };
            g.FillPath(fill, text);
        }
        using (var shine = new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(b.X, b.Y, b.Width, b.Height / 2 + 1),
                   Color.FromArgb(120, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
        {
            g.SetClip(text);
            g.FillRectangle(shine, b.X, b.Y, b.Width, b.Height / 2);
            g.ResetClip();
        }
        if (sparkle)
            foreach (var (x, y, r) in new[] { (52f, 46f, 26f), (552f, 60f, 20f), (560f, 196f, 28f), (70f, 200f, 16f), (300f, 28f, 14f) })
                Sparkle(g, x, y, r, p.Chip);
        return bmp;
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        float d = radius * 2;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>十字のきらめき。</summary>
    private static void Sparkle(Graphics g, float x, float y, float r, Color color)
    {
        using var brush = new SolidBrush(Color.FromArgb(240, color));
        PointF[] star = [new(x, y - r), new(x + r * 0.22f, y - r * 0.22f), new(x + r, y), new(x + r * 0.22f, y + r * 0.22f),
                         new(x, y + r), new(x - r * 0.22f, y + r * 0.22f), new(x - r, y), new(x - r * 0.22f, y - r * 0.22f)];
        g.FillPolygon(brush, star);
        using var core = new SolidBrush(Color.FromArgb(255, 255, 255, 255));
        g.FillEllipse(core, x - r * 0.15f, y - r * 0.15f, r * 0.3f, r * 0.3f);
    }

    private const int Rate = 22050;

    /// <summary>
    /// WIN の効果音: 明るい音で ド・ミ・ソ・ド と駆け上がり、最後の和音を少し伸ばす(約 1.3 秒)。
    /// </summary>
    public static short[] WinSound()
    {
        var buf = new float[(int)(Rate * 1.35)];
        double[] notes = [523.25, 659.25, 783.99];   // C5 E5 G5
        for (int i = 0; i < notes.Length; i++) AddNote(buf, notes[i], i * 0.09, 0.22, 0.45, bright: true);
        // 最後は C6 の和音(C6・E6・G6)をきらっと伸ばす
        foreach (double f in new[] { 1046.5, 1318.5, 1568.0 }) AddNote(buf, f, 0.30, 1.0, 0.28, bright: true);
        return ToPcm(buf);
    }

    /// <summary>
    /// LOSE の効果音: 少しこもった音で ソ・ファ#・ファ と下がり、最後のミを揺らしながら伸ばす(残念な「ワ・ワ・ワ・ワーン」。約 1.6 秒)。
    /// </summary>
    public static short[] LoseSound()
    {
        var buf = new float[(int)(Rate * 1.7)];
        double[] notes = [392.0, 369.99, 349.23];   // G4 F#4 F4
        for (int i = 0; i < notes.Length; i++) AddNote(buf, notes[i], i * 0.28, 0.26, 0.5, bright: false);
        AddNote(buf, 329.63, 0.84, 0.8, 0.5, bright: false, vibrato: true);   // E4 を揺らして伸ばす
        return ToPcm(buf);
    }

    /// <summary>
    /// スコアシートの合計を 1 人ずつ発表するときの音: 明るい「ジャン!」(ソとドの和音を短く。約 0.6 秒。1 秒ごとに鳴らすので短くする)。
    /// </summary>
    public static short[] SheetRevealSound()
    {
        var buf = new float[(int)(Rate * 0.6)];
        AddNote(buf, 392.0, 0, 0.05, 0.35, bright: true);   // 頭に短い前打ち(G4)
        foreach (double f in new[] { 523.25, 783.99, 1046.5 }) AddNote(buf, f, 0.05, 0.5, 0.35, bright: true);   // C5・G5・C6
        return ToPcm(buf);
    }

    /// <summary>
    /// 「現在総合1位は〇〇です!」を出すときのファンファーレ: ソ・ソ・ソ・ド〜と上がり、最後の和音を伸ばす(約 1.8 秒)。
    /// </summary>
    public static short[] SheetTopSound()
    {
        var buf = new float[(int)(Rate * 2.4)];
        double[] lead = [392.0, 392.0, 392.0];   // G4 G4 G4
        for (int i = 0; i < lead.Length; i++) AddNote(buf, lead[i], i * 0.13, 0.11, 0.4, bright: true);
        foreach (double f in new[] { 523.25, 659.25, 783.99, 1046.5 }) AddNote(buf, f, 0.42, 1.9, 0.3, bright: true);   // C メジャーの和音を伸ばす
        AddNote(buf, 130.81, 0.42, 1.2, 0.35, bright: false);   // 低い C で厚みを出す
        AddCymbal(buf, 0.42, 1.8, 0.35, seed: 3);
        return ToPcm(buf);
    }

    /// <summary>
    /// スコアシートの合計を発表する前のドラムロール(ペンが書き終わってから 1 人目の発表までの約 1 秒。だんだん速く大きくなる)。
    /// </summary>
    public static short[] SheetDrumSound()
    {
        var buf = new float[(int)(Rate * 1.0)];
        var rnd = new Random(7);
        double t = 0, gap = 0.07;
        while (t < 0.92)
        {
            AddSnare(buf, t, 0.08, 0.25 + 0.6 * t, rnd);
            t += gap;
            gap = Math.Max(0.028, gap * 0.9);
        }
        return ToPcm(buf);
    }

    /// <summary>
    /// 総合 1 位の人の合計を出すときの音: シンバルと大きな和音の「ジャーン!」(約 1 秒)。
    /// </summary>
    public static short[] SheetRevealTopSound()
    {
        var buf = new float[(int)(Rate * 1.0)];
        AddSnare(buf, 0, 0.1, 0.8, new Random(11));
        foreach (double f in new[] { 392.0, 523.25, 783.99, 1046.5, 1318.5 }) AddNote(buf, f, 0.02, 0.95, 0.3, bright: true);
        AddNote(buf, 98.0, 0.02, 0.8, 0.4, bright: false);
        AddCymbal(buf, 0.02, 0.95, 0.4, seed: 5);
        return ToPcm(buf);
    }

    /// <summary>小太鼓の 1 打(雑音を短く。少し胴の音を混ぜる)。</summary>
    private static void AddSnare(float[] buf, double start, double length, double volume, Random rnd)
    {
        int s0 = (int)(start * Rate), n = (int)(length * Rate);
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            double t = (double)i / Rate;
            double v = (rnd.NextDouble() * 2 - 1) * 0.8 + Math.Sin(2 * Math.PI * 190 * t) * 0.4;
            buf[s0 + i] += (float)(v * Math.Exp(-t * 35) * volume * 0.5);
        }
    }

    /// <summary>シンバル(高い雑音をゆっくり消す)。</summary>
    private static void AddCymbal(float[] buf, double start, double length, double volume, int seed)
    {
        var rnd = new Random(seed);
        int s0 = (int)(start * Rate), n = (int)(length * Rate);
        double prev = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            double t = (double)i / Rate;
            double noise = rnd.NextDouble() * 2 - 1;
            double high = noise - prev;   // 低い音を削って、シャーンという高い音にする
            prev = noise;
            double env = Math.Min(1, t / 0.004) * Math.Exp(-t * 3.2) * Math.Min(1, (length - t) / 0.08);
            buf[s0 + i] += (float)(high * env * volume * 0.5);
        }
    }

    /// <summary>音を 1 つ足す。bright は倍音の多い明るい音(WIN)、そうでなければ丸い音(LOSE)。</summary>
    private static void AddNote(float[] buf, double freq, double start, double length, double volume, bool bright, bool vibrato = false)
    {
        int s0 = (int)(start * Rate), n = (int)(length * Rate);
        double phase = 0;
        for (int i = 0; i < n && s0 + i < buf.Length; i++)
        {
            double t = (double)i / Rate;
            double f = vibrato ? freq * (1 + 0.012 * Math.Sin(2 * Math.PI * 6 * t)) : freq;
            phase += 2 * Math.PI * f / Rate;
            double v = bright
                ? Math.Sin(phase) + 0.5 * Math.Sin(2 * phase) + 0.25 * Math.Sin(3 * phase) + 0.12 * Math.Sin(4 * phase)
                : Math.Sin(phase) + 0.35 * Math.Sin(2 * phase) + 0.2 * Math.Sin(3 * phase);
            // 立ち上がり 8ms、そのあと少しずつ小さく、最後の 60ms で消す(プツッという音を出さない)
            double env = Math.Min(1, t / 0.008) * Math.Exp(-t * (bright ? 2.2 : 1.4)) * Math.Min(1, (length - t) / 0.06);
            buf[s0 + i] += (float)(v * env * volume * 0.5);
        }
    }

    private static short[] ToPcm(float[] buf)
    {
        float peak = buf.Max(x => Math.Abs(x));
        float k = peak > 0 ? 0.85f / peak : 1;
        return buf.Select(x => (short)(x * k * short.MaxValue)).ToArray();
    }

    /// <summary>16 ビット・モノラルの WAV に書く(ほかの効果音と同じ 22050Hz)。</summary>
    public static void WriteWav(string path, short[] samples)
    {
        using var w = new BinaryWriter(File.Create(path));
        int dataBytes = samples.Length * 2;
        w.Write("RIFF"u8); w.Write(36 + dataBytes); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(dataBytes);
        foreach (var s in samples) w.Write(s);
    }
}
