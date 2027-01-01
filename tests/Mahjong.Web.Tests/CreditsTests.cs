using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>クレジットは、いまのモードで使う声のものだけを出す。</summary>
public class CreditsTests
{
    private static readonly IReadOnlyDictionary<string, HeroineVoice> DefaultHeroineVoices = HeroineVoices.Parse(null);   // 玲奈は四国めたん、ひよりは春日部つむぎ

    [Fact]
    public void 通常モードではずんだもんだけで四国めたんは出さない()
    {
        var credits = Credits.For(GameMode.Normal, VoiceSettings.Default, VoiceSettings.Default, DefaultHeroineVoices);
        var e = Assert.Single(credits);
        Assert.Equal("VOICEVOX:ずんだもん", e.Credit);
        Assert.Equal("掛け声・役の読み上げ", e.Usage);
    }

    [Fact]
    public void 対戦モードでも四国めたんは出さない() =>
        Assert.DoesNotContain(Credits.For(GameMode.Battle, VoiceSettings.Default, VoiceSettings.Default, DefaultHeroineVoices),
            e => e.Credit.Contains("四国めたん"));

    [Fact]
    public void ヒロインモードでは月城玲奈の声の四国めたんも出す()
    {
        var credits = Credits.For(GameMode.Heroine, VoiceSettings.Default, VoiceSettings.Default, DefaultHeroineVoices);
        Assert.Equal(["VOICEVOX:ずんだもん", "VOICEVOX:四国めたん", "VOICEVOX:春日部つむぎ"], credits.Select(e => e.Credit));
        Assert.Equal("月城 玲奈の声".Replace(" ", ""), credits[1].Usage.Replace(" ", ""));
        Assert.Equal("天野 ひよりの声", credits[2].Usage);
    }

    [Fact]
    public void 標準の声だけならクレジットは無い()
    {
        Assert.Empty(Credits.For(GameMode.Normal, VoiceSettings.Standard, VoiceSettings.Standard, DefaultHeroineVoices));
        Assert.Empty(Credits.For(GameMode.Heroine, VoiceSettings.Standard, VoiceSettings.Standard, HeroineVoices.Parse("rena:standard,hiyori:standard,zundamon:standard")));
    }

    [Fact]
    public void 役の声だけずんだもんなら役の読み上げだけ()
    {
        var e = Assert.Single(Credits.For(GameMode.Normal, VoiceSettings.Standard, VoiceSettings.Default, null));
        Assert.Equal("役の読み上げ", e.Usage);
    }

    [Fact]
    public void 玲奈を解放していなければ四国めたんは出さない()
    {
        var others = HeroineCatalog.All.Where(h => h.Id != "rena").ToArray();
        Assert.DoesNotContain(Credits.For(GameMode.Heroine, VoiceSettings.Default, VoiceSettings.Default, DefaultHeroineVoices, others),
            e => e.Credit.Contains("四国めたん"));
        // 玲奈を解放していれば出す
        Assert.Contains(Credits.For(GameMode.Heroine, VoiceSettings.Default, VoiceSettings.Default, DefaultHeroineVoices, [HeroineCatalog.Find("rena")!]),
            e => e.Credit.Contains("四国めたん"));
    }
}
