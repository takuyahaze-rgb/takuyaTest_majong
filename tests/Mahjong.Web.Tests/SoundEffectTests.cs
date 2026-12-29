namespace Mahjong.Web.Tests;

/// <summary>牌を捨てる効果音(パチッ)が、アプリと素材フォルダ SoundEffect/ の両方にあるか。</summary>
public class SoundEffectTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Mahjong.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Fact]
    public void 牌を捨てる音がアプリと素材フォルダにあり_短い音になっている()
    {
        string app = Path.Combine(Root(), "src", "Mahjong.Web", "wwwroot", Mahjong.Web.Pages.Home.DiscardSound);
        string source = Path.Combine(Root(), "SoundEffect", "discard.wav");
        Assert.True(File.Exists(app), $"見つかりません: {app}");
        Assert.True(File.Exists(source), $"見つかりません: {source}");
        Assert.Equal(File.ReadAllBytes(source), File.ReadAllBytes(app));
        // 何度も鳴るので短く(0.2 秒未満。22050Hz・16bit モノラル)
        Assert.InRange(new FileInfo(app).Length - 44, 1, 22050 * 2 / 5);
    }

    [Fact]
    public void 北抜きでは抜きドラの画像と声を出し_ずんだもんなら用意してもらった声で鳴らす()
    {
        var zundamon = Mahjong.Web.Game.VoiceSettings.Parse("zundamon");
        Assert.Equal("sounds/voices/zundamon/yaku/nukidora.wav", Mahjong.Web.Components.EffectView.SoundOf(zundamon, "kita"));
        Assert.Equal("sounds/yaku/nukidora.wav", Mahjong.Web.Components.EffectView.SoundOf(Mahjong.Web.Game.VoiceSettings.Standard, "kita"));
        Assert.Equal("sounds/voices/zundamon/pon.wav", Mahjong.Web.Components.EffectView.SoundOf(zundamon, "pon"));
        string wwwroot = Path.Combine(Root(), "src", "Mahjong.Web", "wwwroot");
        Assert.True(File.Exists(Path.Combine(wwwroot, Mahjong.Web.Components.EffectView.ImageOf("kita"))));
        Assert.True(File.Exists(Path.Combine(wwwroot, Mahjong.Web.Components.EffectView.SoundOf(zundamon, "kita"))));
    }
}
