// 麻雀 対戦モードのサーバー。SignalR で部屋の作成・参加・対局の操作を受け付け、
// 対局はサーバー上のエンジン(Mahjong.Online の BattleRoom)で進める。
//
// 手元で動かす: dotnet run --project src/Mahjong.Server (http://localhost:5080)
// Render では環境変数 PORT の番号で待ち受ける(Dockerfile を参照)。

using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Core.Yakus;
using Mahjong.Online;
using Mahjong.Server;

var builder = WebApplication.CreateBuilder(args);

// Render は待ち受ける番号を環境変数 PORT で渡す。無ければ手元用の 5080
string? port = Environment.GetEnvironmentVariable("PORT");
builder.WebHost.UseUrls(port is null ? "http://localhost:5080" : $"http://0.0.0.0:{port}");

builder.Services.AddSignalR();
builder.Services.AddSingleton<AgentFactory>();
builder.Services.AddSingleton(_ => new ScoreCalculator(StandardYaku.Create()));
builder.Services.AddSingleton(new BattleTiming());   // 打牌の間・演出の時間など(テストでは短くする)
// 管理者の合言葉(Render の環境変数 MAHJONG_OWNER_KEY。無ければ誰も管理者にならない)
builder.Services.AddSingleton(new OwnerKey(Environment.GetEnvironmentVariable(OwnerKey.EnvironmentName) ?? builder.Configuration["OwnerKey"]));
builder.Services.AddSingleton<RoomRegistry>();
builder.Services.AddHostedService<RoomCleaner>();

// ブラウザ版(GitHub Pages)から接続できるようにする
string[] origins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

var app = builder.Build();
// 合言葉が読み込めたかを、起動のログに出す(合言葉そのものは出さない)
app.Logger.LogInformation("管理者の合言葉: {State}", app.Services.GetRequiredService<OwnerKey>().IsConfigured ? "設定あり" : "設定なし");
app.UseCors();

app.MapGet("/", (RoomRegistry rooms) => $"麻雀 対戦サーバー(部屋 {rooms.Count} 個)");
app.MapGet("/healthz", () => "ok");
app.MapHub<BattleHub>(BattleHubNames.Path);
// 合言葉を確かめるだけ(通常モード・ヒロインモードの対局中に入れたとき。合言葉そのものは保存もログにも出さない)。
// 総当たりで試されにくいよう、返事を少し遅らせる
app.MapPost(BattleHubNames.OwnerVerifyPath, async (OwnerVerifyRequest request, OwnerKey ownerKey) =>
{
    await Task.Delay(300);
    return ownerKey.Matches(request.Key);
});

app.Run();

/// <summary>テスト(WebApplicationFactory)からサーバーを起動するために公開する。</summary>
public partial class Program;
