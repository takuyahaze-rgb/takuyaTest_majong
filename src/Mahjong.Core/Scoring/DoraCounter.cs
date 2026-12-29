namespace Mahjong.Core;

/// <summary>ドラ・赤ドラ・裏ドラ・抜きドラの枚数を数える。</summary>
public static class DoraCounter
{
    /// <param name="Kita">抜きドラ(抜いた北 1 枚につき 1 翻。北がドラ・裏ドラならその分も足す)。</param>
    public sealed record Result(int Dora, int Red, int Ura, int Kita = 0)
    {
        public int Total => Dora + Red + Ura + Kita;
    }

    public static Result CountDetail(WinContext ctx)
    {
        var tiles = ctx.AllTiles.ToList();
        int dora = ctx.Doras.Sum(k => tiles.Count(t => t.Kind == (int)k));
        int red = tiles.Count(t => t.IsRed);
        int ura = ctx.IsRiichi ? ctx.UraDoras.Sum(k => tiles.Count(t => t.Kind == (int)k)) : 0;
        int northDora = ctx.Doras.Count(k => k == TileKind.North) + (ctx.IsRiichi ? ctx.UraDoras.Count(k => k == TileKind.North) : 0);
        int kita = ctx.KitaCount * (1 + northDora);
        return new Result(dora, red, ura, kita);
    }

    public static int Count(WinContext ctx) => CountDetail(ctx).Total;
}
