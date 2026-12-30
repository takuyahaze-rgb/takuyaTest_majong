using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Online;

namespace Mahjong.Online.Tests;

/// <summary>対戦の部屋を、北抜き・時間切れ・切断と再接続をまぜて何度も最後まで打たせ、止まらないことを確かめる。</summary>
public class BattleStressTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task 人が北を抜きながら何局も最後まで打てる(int players)
    {
        var timing = new BattleTiming { CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 60_000, TimeLimitGraceMs = 0 };
        for (int seed = 1; seed <= 25; seed++)
        {
            var sender = new FakeSender();
            var room = new BattleRoom("1", sender, new AgentFactory(), timing: timing);
            sender.Room = room;
            foreach (var id in new[] { "a", "b" }) { sender.AutoPlay.Add(id); sender.KitaPlayers.Add(id); room.Join(id, id); }
            room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0) with { PlayerCount = players });
            Assert.True(room.Start("a", seed));
            var limit = DateTime.UtcNow.AddSeconds(60);
            while (room.IsPlaying) { Assert.True(DateTime.UtcNow < limit, $"seed {seed} が終わらない"); await Task.Delay(10); }
            Assert.Null(sender.Snapshots["a"].Error);
            Assert.Equal(players == 3 ? 105000 : 100000, sender.Snapshots["a"].FinalResult!.FinalScores.Sum());
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task 何もしない人が時間切れになり続けても最後まで進む(int players)
    {
        var timing = new BattleTiming { CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 50, TimeLimitGraceMs = 0, TimeLimitMsOverride = 5, BankMsOverride = 20 };
        for (int seed = 1; seed <= 4; seed++)
        {
            var sender = new FakeSender();
            var room = new BattleRoom("1", sender, new AgentFactory(), timing: timing);
            sender.Room = room;
            room.Join("a", "a");   // 何も押さない
            room.Join("b", "b");
            sender.AutoPlay.Add("b");
            room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 15) with { PlayerCount = players });
            Assert.True(room.Start("a", seed));
            var limit = DateTime.UtcNow.AddSeconds(120);
            while (room.IsPlaying) { Assert.True(DateTime.UtcNow < limit, $"seed {seed} が終わらない"); await Task.Delay(10); }
            Assert.Null(sender.Snapshots["a"].Error);
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task でたらめな操作をでたらめな時に送り続けても最後まで進む(int players)
    {
        var timing = new BattleTiming { CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 60_000, TimeLimitGraceMs = 0 };
        for (int seed = 1; seed <= 8; seed++)
        {
            var sender = new FakeSender();
            var room = new BattleRoom("1", sender, new AgentFactory(), timing: timing);
            sender.Room = room;
            foreach (var id in new[] { "a", "b" }) { sender.AutoPlay.Add(id); sender.KitaPlayers.Add(id); room.Join(id, id); }
            room.Join("c", "c");   // c は自動では打たず、でたらめに押すだけ
            room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0) with { PlayerCount = players });
            Assert.True(room.Start("a", seed));
            var rnd = new Random(seed);
            var limit = DateTime.UtcNow.AddSeconds(120);
            while (room.IsPlaying)
            {
                Assert.True(DateTime.UtcNow < limit, $"seed {seed} が終わらない");
                string who = new[] { "a", "b", "c" }[rnd.Next(3)];
                var s = sender.Snapshots.GetValueOrDefault(who);
                var tiles = s?.View?.Closed.ToList() ?? [];
                Tile? anyTile = tiles.Count > 0 ? tiles[rnd.Next(tiles.Count)] : null;
                switch (rnd.Next(10))
                {
                    case 0: room.SubmitTurn(who, TurnAction.Tsumo()); break;
                    case 1: room.SubmitTurn(who, TurnAction.Kita()); break;
                    case 2 when anyTile is { } t: room.SubmitTurn(who, TurnAction.Discard(t, riichi: rnd.Next(2) == 0)); break;
                    case 3: room.SubmitCall(who, rnd.Next(2) == 0 ? CallDecision.Pass : CallDecision.Ron); break;
                    case 4: room.Ready(who); break;
                    case 5: room.SetAiSupport(who, rnd.Next(2) == 0); break;
                    case 6 when who == "c": room.Disconnect("c"); break;
                    case 7 when who == "c": room.Join("c", "c"); break;
                    case 8 when who == "c" && s?.Turn is { } turn:
                        // c は自分の番なら、ときどきちゃんと打つ(制限時間なしなので、打たないと切断している間しか進まない)
                        room.SubmitTurn("c", TurnAction.Discard(turn.DrawnTile is Tile d && turn.Discards.Any(x => x.Id == d.Id) ? d : turn.Discards[^1]));
                        break;
                    case 9 when who == "c" && s?.Call is not null: room.SubmitCall("c", CallDecision.Pass); break;
                    case 9 when who == "c" && s?.RoundResult is not null: room.Ready("c"); break;
                }
                await Task.Delay(rnd.Next(0, 3));
            }
            Assert.Null(sender.Snapshots["a"].Error);
            Assert.Equal(players == 3 ? 105000 : 100000, sender.Snapshots["a"].FinalResult!.FinalScores.Sum());
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task 切断と再接続をくり返しても最後まで進む(int players)
    {
        var timing = new BattleTiming { CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 60_000, TimeLimitGraceMs = 0 };
        for (int seed = 1; seed <= 6; seed++)
        {
            var sender = new FakeSender();
            var room = new BattleRoom("1", sender, new AgentFactory(), timing: timing);
            sender.Room = room;
            foreach (var id in new[] { "a", "b" }) { sender.AutoPlay.Add(id); sender.KitaPlayers.Add(id); room.Join(id, id); }
            room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0) with { PlayerCount = players });
            Assert.True(room.Start("a", seed));
            var rnd = new Random(seed);
            var limit = DateTime.UtcNow.AddSeconds(90);
            while (room.IsPlaying)
            {
                Assert.True(DateTime.UtcNow < limit, $"seed {seed} が終わらない");
                if (rnd.Next(3) == 0) room.Disconnect("b"); else room.Join("b", "b");
                await Task.Delay(rnd.Next(1, 15));
            }
            Assert.Null(sender.Snapshots["a"].Error);
            Assert.Equal(players == 3 ? 105000 : 100000, sender.Snapshots["a"].FinalResult!.FinalScores.Sum());
        }
    }
}
