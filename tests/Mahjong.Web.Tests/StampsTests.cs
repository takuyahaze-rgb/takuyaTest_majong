using Mahjong.Online;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

public class StampsTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");

    [Fact]
    public void IDは対戦サーバーに送れる形で重ならず_画像があり_キャラクタースタンプには声もある()
    {
        Assert.Equal(8, Stamps.TextStamps.Count);
        Assert.Equal(16, Stamps.CharacterStamps.Count);
        Assert.Equal(Stamps.All.Count, Stamps.All.Select(s => s.Id).Distinct().Count());
        foreach (var s in Stamps.All)
        {
            Assert.True(SeatStamp.IsValidId(s.Id), s.Id);
            Assert.True(File.Exists(Path.Combine(Root, s.Image)), $"{s.Image} が無い");
            Assert.Same(s, Stamps.Find(s.Id));
            if (s.IsCharacter)
            {
                Assert.Contains(Stamps.Characters, c => c.Id == s.Character);
                Assert.True(File.Exists(Path.Combine(Root, s.Voice!)), $"{s.Voice} が無い");
            }
            else
            {
                Assert.Null(s.Voice);
            }
        }
        Assert.Null(Stamps.Find("nothing"));
    }

    [Fact]
    public void キャラクタースタンプの声はスタンプを出している間に言い終わる()
    {
        foreach (var s in Stamps.CharacterStamps)
        {
            byte[] wav = File.ReadAllBytes(Path.Combine(Root, s.Voice!));
            double ms = (wav.Length - 44) * 1000.0 / BitConverter.ToInt32(wav, 28);
            Assert.True(ms <= Stamps.ShowMs, $"{s.Id} の声は {ms:0} ms");
        }
    }

    [Fact]
    public void 使えるキャラクタースタンプはURLの値で決まり_付いていなければ文字のスタンプだけ()
    {
        Assert.Empty(Stamps.ParseAllowed(null));
        Assert.Equal(Stamps.TextStamps, Stamps.Palette(Stamps.ParseAllowed(null)));
        var allowed = Stamps.ParseAllowed("zundamon_2, rena_1,hello,nothing");   // 文字のスタンプ・知らない ID は捨てる
        Assert.Equal(["rena_1", "zundamon_2"], allowed.Order());
        Assert.Equal("zundamon_2,rena_1", Stamps.ToQuery(allowed));
        Assert.Equal(["zundamon_2", "rena_1", .. Stamps.TextStamps.Select(s => s.Id)], Stamps.Palette(allowed).Select(s => s.Id));
        Assert.Equal("", Stamps.ToQuery([]));
    }

    [Fact]
    public void 管理者画面で発行するURLに使えるキャラクタースタンプが入る()
    {
        Assert.Equal("https://x/?stamps=zundamon_1,rena_2", GameModes.ShareUrl("https://x/", [GameMode.Normal], stamps: ["zundamon_1", "rena_2"]));
        Assert.Equal("https://x/", GameModes.ShareUrl("https://x/", [GameMode.Normal], stamps: []));
    }

    [Fact]
    public void 吹き出しのスタンプはふだん使えて_使えなくしたときだけURLにtstamp0が付く()
    {
        Assert.True(Stamps.ParseTextOn(null));
        Assert.True(Stamps.ParseTextOn("1"));
        Assert.False(Stamps.ParseTextOn("0"));
        Assert.Equal("https://x/", GameModes.ShareUrl("https://x/", [GameMode.Normal], textStamps: true));
        Assert.Equal("https://x/?stamps=rena_1&tstamp=0", GameModes.ShareUrl("https://x/", [GameMode.Normal], stamps: ["rena_1"], textStamps: false));
    }

    [Fact]
    public void 使えるキャラクタースタンプの声のクレジットを載せる()
    {
        var credits = Credits.For(GameMode.Normal, VoiceSettings.Standard, VoiceSettings.Standard, null, stamps: Stamps.ParseAllowed("rena_1"));
        var e = Assert.Single(credits);
        Assert.Equal("VOICEVOX:四国めたん", e.Credit);
        Assert.Contains("スタンプ", e.Usage);
        Assert.Empty(Credits.For(GameMode.Normal, VoiceSettings.Standard, VoiceSettings.Standard, null, stamps: Stamps.ParseAllowed(null)));
    }

    [Fact]
    public void 時間は対戦サーバーと同じ()
    {
        var timing = new BattleTiming();
        Assert.Equal(Stamps.ShowMs, timing.StampShowMs);
        Assert.Equal(Stamps.CooldownMs, timing.StampCooldownMs);
    }
}
