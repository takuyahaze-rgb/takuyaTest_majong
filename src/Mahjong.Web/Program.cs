using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Core.Yakus;
using Mahjong.Web;
using Mahjong.Web.Game;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// 役と AI は DI で登録する(差し替え・追加はここだけで行える)
foreach (var yaku in StandardYaku.Create()) builder.Services.AddSingleton(yaku);
builder.Services.AddSingleton(sp => new ScoreCalculator(sp.GetServices<IYaku>()));
builder.Services.AddSingleton<AgentFactory>();
builder.Services.AddSingleton<GameSession>();

// 対戦モード(サーバーにつなぐのは対戦モードを開いたときだけ)
builder.Services.AddSingleton<BattleClient>();

// ヒロインモードの好感度(ブラウザの localStorage に保存)
builder.Services.AddSingleton<IKeyValueStorage, BrowserStorage>();
builder.Services.AddSingleton<AffectionStore>();
builder.Services.AddSingleton<SoundBus>();

// 管理者が発行した URL の一覧(公開している links.json を読む)と、管理者画面からの書き換え(GitHub の API)
builder.Services.AddSingleton(new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton<LinkMemoStore>();
builder.Services.AddSingleton<GitHubLinkRepository>();

await builder.Build().RunAsync();
