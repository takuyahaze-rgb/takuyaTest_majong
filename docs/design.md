# 麻雀ゲーム 設計書(C#)

Nov 11, 2026 · @がわとね

## 1. 概要と目的

本書は、C#で実装する日本式リーチ麻雀(四人打ち・東南戦)の設計をまとめたものである。ルールエンジンをUIから切り離した純粋なC#ライブラリとして作り、ブラウザ(Blazor WebAssembly)とコンソールのどちらからでも使え、将来はUnity・WPFにも載せ替えられる構成を目指す。

- **対象**: 四人打ち、東風戦/東南戦、1人+CPU3人でのオフライン対戦(ブラウザ上で動作)。対戦モードでは最大4人のオンライン対戦(足りない席は CPU)
- **スコープ外(初期版)**: 三麻、牌譜再生、成績保存
- **前提**: .NET 9、C# 13。ゲームロジックは外部ライブラリに依存しない。ブラウザ版は静的ファイルで、GitHub Pagesなど無料のホスティングに置く。対戦モードだけは対戦サーバー(Render の無料プラン)を使う

| 用語 | 意味 |
| --- | --- |
| 局 | 東1局、東2局のような1回の配牌から和了/流局まで |
| 副露 | チー・ポン・カン(明槓)で他家の牌をもらい公開すること |
| 面子 | 順子(連続3枚)または刻子(同種3枚) |
| 向聴数 | 聴牌(テンパイ)まであと何枚必要かを表す数。0が聴牌 |

## 2. 要件とルール設定

初期版は「標準的なリーチ麻雀を最後まで遊べること」を要件とし、細かいルールは `RuleSet` クラスの設定値で切り替える。

**機能要件**

- 配牌、ツモ、打牌、鳴き(チー・ポン・大明槓)、暗槓・加槓、リーチ
- ロン・ツモ和了、流局(荒牌平局、四風連打、九種九牌など)、連荘
- 役判定、符計算、点数計算(ドラ・裏ドラ・赤ドラ含む)
- CPU 3人の自動打牌、局・半荘の進行と結果表示

**非機能要件**

- 和了判定は1回あたり1ms未満(AIが毎打牌で数百回呼ぶため)
- 乱数シードを固定すれば同じ牌山を再現できる(テスト・牌譜用)
- ロジック部は `Console` や `UnityEngine` を一切参照しない

**ルール設定(RuleSet)**

| 項目 | 既定値 | 備考 |
| --- | --- | --- |
| 持ち点/返し点 | 25000 / 30000 |  |
| 赤ドラ | 各色1枚(計3枚) | 0枚にも設定可 |
| 喰いタン | あり |  |
| 後付け | あり |  |
| 西入・サドンデス | なし | 南4局終了で打ち切り |
| 流し満貫 | あり |  |
| ダブロン・トリプルロン | ダブロンのみ | 頭ハネも選択可 |

## 3. 技術スタックと全体アーキテクチャ

プロジェクトは層ごとに分け、依存は上から下の一方向にする。ルールを持つ Core はどのプロジェクトも参照しない。

| 項目 | 採用 | 理由 |
| --- | --- | --- |
| 言語/ランタイム | C# 13 / .NET 9 | ブラウザ版・コンソール版で最新の構文を使える |
| ブラウザ対応 | Blazor WebAssembly | C#のままブラウザで動かせ、Core/Engine/AIを無改造で再利用できる |
| 公開先 | GitHub Pages(無料) | サーバー処理が不要で、静的ファイルを置くだけで公開できる。Cloudflare Pagesでも可 |
| 対戦サーバー | ASP.NET Core + SignalR を Render(無料プラン・Docker)で動かす | 対戦モードだけが使う。通常モード・ヒロインモードはサーバーにつながず、今までどおりブラウザの中だけで動く。ブラウザ側も C# の SignalR クライアントで、JavaScript は書かない |
| 将来のUnity対応 | Core/Engine/AIを `netstandard2.1` でも出力 | 必要になった時点で追加。その場合 `record struct` は `readonly struct` に置き換える |
| DI | `Microsoft.Extensions.DependencyInjection` | 役(`IYaku`)とAIの差し替えに使う |
| テスト | xUnit + FsCheck | 4章以降の判定ロジックを表形式のテストで網羅する |

**プロジェクト構成(4層、依存は一方向)**

```text
UI層      Mahjong.Console / Mahjong.Web(Blazor)
            │ IGameObserver でイベント購読
            ▼
Engine層  Mahjong.Engine(局の進行・ステートマシン)
            │ IPlayerAgent 経由で問い合わせ
            ▼
AI層      Mahjong.AI(Random / Efficiency / Defensive)
            │
            ▼
Core層    Mahjong.Core(牌・手牌・ルール・役・点数。依存なし)
```

UIはEngineのイベントを購読し、EngineはAIを `IPlayerAgent` 経由で呼ぶ。Coreだけで和了判定やAI同士の自動対戦ができるので、UIなしでテストできる。

**対戦モードの構成**

```text
ブラウザ(Mahjong.Web の BattleClient)  ─SignalR─▶  Mahjong.Server(BattleHub・RoomRegistry)
                                                        │
                                                        ▼
                                     Mahjong.Online(BattleRoom: 部屋・席・制限時間・席の回転)
                                                        │ IPlayerAgent(RemotePlayerAgent・CPU)
                                                        ▼
                                                  Mahjong.Engine / AI / Core
```

- 対局はサーバーのエンジンで進める(ブラウザは画面を見せて操作を送るだけ。手牌はその人の分しか送らないので、他家の手牌は見えない)
- `Mahjong.Online` は ASP.NET に依存しない(送信は `IBattleSender` で抽象化)。部屋の動きは SignalR なしでテストできる
- サーバーは人ごとに、その人が席 0(手前)になるよう席の番号を回した画面(`BattleSnapshot`)を送る(`SeatRotation`)。これでブラウザはひとり用と同じ対局画面を使える
- 公開: `render.yaml`(Blueprint)と `src/Mahjong.Server/Dockerfile` で Render に置く。待ち受ける番号は環境変数 `PORT`。手元では `dotnet run --project src/Mahjong.Server` で http://localhost:5080。接続を許すブラウザの URL(CORS)は `appsettings.json` の `AllowedOrigins`(GitHub Pages と手元の開発サーバー)。`render.yaml` の `buildFilter` で、サーバーに関係するフォルダ(Core・Engine・AI・Online・Server)と `render.yaml` が変わったときだけ作り直す
- 無料プランは 15 分ほど使われないと眠り、起きるまで 1 分ほどかかる。ブラウザは 15 秒おきに何度かつなぎ直し、その間「サーバーにつないでいます…」と出す

## 4. ドメインモデル

牌は136枚を `0〜135` のIDで管理し、種類(34種)は `ID / 4` で求める。手牌の計算は34要素のカウント配列に落として行い、和了判定と向聴数計算を高速にする。値は不変(`record struct`)にして、副作用をGameStateに集約する。

| 型 | 役割 | 主なメンバー |
| --- | --- | --- |
| `Tile` | 牌1枚(不変) | `Id`, `Kind`, `Suit`, `Number`, `IsRed` |
| `TileKind` | 牌の種類34種 | 萬子/筒子/索子 各1〜9、風牌4、三元牌3 |
| `Wall` | 牌山・王牌・ドラ表示牌 | `Draw()`, `DrawFromDeadWall()`, `RevealDora()` |
| `Hand` | 手牌(閉じた牌+副露) | `Closed`, `Melds`, `Counts[34]`, `IsMenzen` |
| `Meld` | 副露・槓 | `Type`, `Tiles`, `From`(誰から) |
| `River` | 河(捨て牌の履歴) | `Discards`, `IsRiichiTile`, `IsTsumogiri` |
| `Player` | 席・持ち点・手牌 | `Seat`, `Score`, `Hand`, `River`, `IsRiichi` |
| `GameState` | 1局の全状態 | `Round`, `Dealer`, `Honba`, `Players`, `Wall` |

```csharp
public enum Suit { Man, Pin, Sou, Wind, Dragon }

public readonly record struct Tile(int Id, bool IsRed = false)
{
    public int Kind => Id / 4;                       // 0..33
    public Suit Suit => Kind switch
    {
        < 9 => Suit.Man, < 18 => Suit.Pin, < 27 => Suit.Sou,
        < 31 => Suit.Wind, _ => Suit.Dragon
    };
    public int Number => Suit <= Suit.Sou ? Kind % 9 + 1 : 0;
    public bool IsHonor => Kind >= 27;
    public bool IsTerminal => Suit <= Suit.Sou && Number is 1 or 9;
}

public enum MeldType { Chi, Pon, Daiminkan, Ankan, Kakan }

public sealed record Meld(MeldType Type, IReadOnlyList<Tile> Tiles, int FromSeat);

public sealed class Hand
{
    public List<Tile> Closed { get; } = new();
    public List<Meld> Melds { get; } = new();
    public bool IsMenzen => Melds.All(m => m.Type == MeldType.Ankan);

    public int[] ToCounts()                          // 34要素の枚数配列
    {
        var c = new int[34];
        foreach (var t in Closed) c[t.Kind]++;
        return c;
    }
}
```

> 実装メモ: `IsTerminal` の `Number is 1 or 9` は `&&` より優先されるパターンなので意図どおり動くが、読みやすさのため `(Number is 1 or 9)` と括弧を付けてもよい。

## 5. ゲーム進行設計

エンジンは1局を「状態と遷移」で表現するステートマシンとして実装する。状態ごとに「誰に何を問い合わせるか」が決まっているので、人間とAIを同じループで扱える。

**1局の状態遷移(5状態)**

```text
配牌 → ツモ → 打牌選択 → **応答判定** → (全員パス)次の席のツモ
          ▲        │              │
          │        ├ ツモ和了 ─────┼→ 局終了
          │        └ 暗槓・加槓 → 嶺上ツモ(ツモへ戻る)
          │                       ├ ロン → 局終了
          └──── ポン・チー・大明槓 → 打牌選択(大明槓は嶺上ツモ)
                牌山が尽きる → 局終了(荒牌平局)
```

強調した「応答判定」は、打牌の直後に複数人の選択が競合する、最も複雑な状態である。暗槓・加槓のあとは嶺上牌をツモして「ツモ」状態に戻る。

**応答判定の処理順**

1. 打牌された牌に対し、他の3家全員に「ロン・ポン・大明槓・チー・パス」の選択肢を求める(合法なものだけ提示)
2. 優先順位は **ロン > ポン・カン > チー** とする。ロンは複数人が同時に宣言した場合、RuleSet に従いダブロンまたは頭ハネとする
3. 全員がパスなら次の席のツモへ。リーチ中のプレイヤーはツモ切りと暗槓しかできないよう、合法手の生成で制限する

**流局と連荘**

| 終了原因 | 親 | 本場 |
| --- | --- | --- |
| 親が和了 | 連荘 | +1 |
| 子が和了 | 親交代 | 0にリセット |
| 荒牌平局(親が聴牌) | 連荘 | +1 |
| 荒牌平局(親がノーテン) | 親交代 | +1 |
| 途中流局(九種九牌など) | 連荘 | +1 |

## 6. 和了判定・役・点数計算

和了判定は「牌種ごとの枚数配列に対する再帰的な面子分解」で行い、**分解結果をすべて列挙**する。同じ手牌でも分解が複数ある場合(三色同順と一盃口など)があり、点数が最大になる分解を採用するためである。

**処理の流れ**

1. 七対子・国士無双の特殊形を先に判定する
2. 雀頭候補(2枚以上ある牌種)を1つ決め、残りを刻子/順子で再帰分解する
3. 副露済みの面子を足して、4面子+1雀頭の分解結果を得る
4. 分解ごとに役・符・翻を計算し、点数が最大のものを採用する

```csharp
public interface IYaku
{
    string Name { get; }
    // 成立していれば翻数を返す(0なら不成立)。副露で下がる役は ctx.IsMenzen を見る
    int Evaluate(WinContext ctx, Decomposition d);
}

public sealed record WinContext(
    Hand Hand, Tile WinTile, bool IsTsumo, bool IsRiichi, bool IsIppatsu,
    TileKind RoundWind, TileKind SeatWind, IReadOnlyList<TileKind> Doras);

public sealed class ScoreCalculator
{
    private readonly IReadOnlyList<IYaku> _yakus;
    public ScoreCalculator(IEnumerable<IYaku> yakus) => _yakus = yakus.ToList();

    public ScoreResult Calculate(WinContext ctx)
    {
        ScoreResult? best = null;
        foreach (var d in HandDecomposer.Enumerate(ctx.Hand))
        {
            int han = _yakus.Sum(y => y.Evaluate(ctx, d)) + DoraCounter.Count(ctx);
            int fu = FuCalculator.Calculate(ctx, d);
            var r = ScoreTable.From(han, fu, ctx.IsTsumo);
            if (best is null || r.Payment > best.Payment) best = r;
        }
        return best ?? ScoreResult.None;
    }
}
```

> 実装メモ: 役が0翻(ドラのみ)の場合は和了不可として扱うこと。上の疑似コードではドラを足す前に役の翻数が1以上かを確認する必要がある。

役は1つ1つを `IYaku` 実装として独立させ、DIで登録する。ローカル役の追加や、ルール設定による有効/無効の切り替えを、既存コードを触らずに行うためである。

**点数計算式**(基本点から支払い額まで)

```latex
\text{基本点} = \text{符} \times 2^{\,\text{翻}+2} \quad (\text{満貫は2000で打ち切り})
```

ロンの支払いは、子の和了で基本点×4、親の和了で基本点×6。ツモの支払いは、子の和了で親が基本点×2・他の子が基本点×1、親の和了で3人とも基本点×2。いずれも100点単位に切り上げる。基本点が2000を超える手は満貫以上の固定点とする。

## 7. AI(CPUプレイヤー)設計

AIは `IPlayerAgent` インターフェースの実装として差し替え可能にする。ゲームエンジンはAIの中身を知らず、「この状況で何をするか」だけを問い合わせる。

```csharp
public interface IPlayerAgent
{
    Tile ChooseDiscard(PlayerView view);                  // 打牌(リーチ宣言フラグ付き)
    CallDecision ChooseCall(PlayerView view, CallOptions options); // 鳴き/ロン/パス
    bool ShouldTsumoAgari(PlayerView view);
}
```

`PlayerView` は、そのプレイヤーから見える情報(自分の手牌・全員の河・副露・ドラ表示牌)だけを含み、他家の手牌は渡さない。AIが不正に相手の手牌を読めないようにするためである。

| 段階 | 戦略 | 内容 |
| --- | --- | --- |
| Lv1 | ランダム | 和了できれば和了、それ以外は合法手からランダム |
| Lv2 | 牌効率 | 向聴数が最小になる打牌のうち、受け入れ枚数が最大のものを選ぶ |
| Lv3 | 押し引き | リーチ者がいる場合、危険度の高い牌を避け、手が遅ければオリる |
| Lv4 | 攻守バランス | Lv3 に、打点を残す打牌・安全な聴牌打牌・壁(ノーチャンス)・鳴いている相手への守りを足す |
| Lv5 | 最強 | Lv4 に、一向聴の 1 手先読みと、局の終わりの形式聴牌の鳴きを足す。AI サポートとオートもこれを使う |

**Lv2の打牌選択**: 各打牌候補について打牌後の向聴数と有効牌の残り枚数を求め、「向聴数が小さい→受け入れ枚数が多い→孤立した字牌・端牌を先に切る」の順で比較する。向聴数は面子手・七対子・国士の3つを別々に計算して最小値を取る。

**Lv3の危険度**: 現物(相手の河にある牌)を最も安全とし、次に筋、スジ・壁、字牌の枚数で段階づけする。初期版はこのルールベースで十分で、強化する場合は牌譜データからの学習へ置き換える。

**Lv3の実装(`DefensiveAgent`)**: Lv2 を継承し、他家のリーチがあるときだけ次のように打つ。

- 打牌後も聴牌なら押す(Lv2 と同じ)
- 一向聴なら、向聴数を落とさない牌のうち最も安全な牌を切る。ただしその危険度が `DefaultPushLimit`(9。字牌・端の牌まで)を超えるならオリる
- 二向聴以上ならオリる(最も安全な牌を切る)。聴牌していなければ鳴かない
- 危険度(`Danger`、0 が安全): 現物 0 / 字牌は見えていない枚数で 1〜8 / 筋 3〜4 / 端の牌 9 / 片筋 10 / 無筋 11〜14。リーチ者が複数なら合計する
- 現物には、リーチの後に誰かが捨てて見逃された牌も含める(リーチ後の見逃しはフリテンになるため)。河には全員共通の時刻が無いので、親から順に打つものとして河の位置から見積もる(`SafeKinds`)
- Lv2 3 人と 800 半荘打たせた結果: 放銃率 17.2% → 11.0%、和了率 24.9% → 22.6%、平均順位 2.475 → 2.386、平均点 25,341 → 26,734

**Lv4・Lv5 の実装(`StrongAgent`)**: 工夫ごとに ON/OFF できる `StrongAgent.Options` を持ち、何も ON にしないと Lv3 と同じに打つ。工夫を 1 つずつ足して、Lv3 2 人と東南戦を打たせて平均順位を比べ(同じ配牌で席を入れ替えた 2 回を 1 組にして運の差を減らす。1 つの設定につき 8000 人分)、良くなったものだけを残した。

- 打点(`ValueWeight` = 3): 打牌候補ごとの点数 = 受け入れ枚数 − 3 ×(ドラの数 + 赤ドラ + 役牌の対子を崩すか)。受け入れが 3 枚広くなる程度ならドラを残す。もう重ならない字牌(見えていない枚数 0)は少し先に切る
- 安全な聴牌打牌(`SaferTenpai`): リーチ者がいて聴牌を保てるとき、聴牌を保つ牌の中で最も安全な牌が片筋より安全で、待ちが半分以下に減らないならそれを切る
- 壁(`Kabe`): 隣の牌が 4 枚とも見えていて両面待ちがありえない牌(ノーチャンス)は、危険度を筋と同じくらい(端 3・それ以外 5)に下げる
- 鳴いている相手(`DefendOpenHands`): 3 つ鳴いている他家も攻撃とみなし、その人への危険度は半分に見て、同じ向聴数なら危ない牌(片筋・無筋)を控える
- 遠い手の鳴き(`FarCallLimit`): 三向聴以上からは役牌のポン以外は鳴かない
- Lv5 の先読み(`Lookahead`): 打牌後が一向聴になる候補のうち受け入れの広い 5 つだけ、引くと聴牌になる牌ごとに「残り枚数 × 聴牌したときの最も広い待ちの枚数」を足して比べる(良い形の聴牌になりやすい打牌を選ぶ)。数を絞るのはブラウザ(WebAssembly)でも重くならないようにするため
- Lv5 の形式聴牌(`LateTenpaiWall` = 12): 山の残りが 12 枚以下になったら、役が無くても聴牌になる鳴きをする(エンジンは流局時の聴牌を形だけで判定するので、聴牌料をもらえる)
- 試して弱くなったので使わないもの: 喰いタン・混一色の鳴き(平均順位 +0.02 前後悪化)、役牌の対子を持つときのほかの鳴き、一向聴で押す危険度の上限を上げる(12)、手が高いほど押す
- 結果(Lv3 2 人との平均順位。Lv3 同士なら 2.500): Lv4 2.480、Lv5 2.474。Lv5 2 人と Lv4 2 人を直接打たせると(1 万人分)Lv5 2.490・Lv4 2.510。Lv2〜Lv5 を 1 人ずつ 2000 半荘打たせると、平均順位は Lv5 2.45・Lv4 2.41・Lv3 2.49・Lv2 2.66(この卓では Lv4 と Lv5 の差は誤差の範囲)

> 実装メモ: 8章の方針(人間の入力待ちを `async Task` で表す)に合わせ、実装時は `IPlayerAgent` の各メソッドを `Task<T>` / `ValueTask<T>` を返す形にする。

## 8. UI・入出力設計

UIはコアライブラリを呼び出すだけの薄い層にする。コアは「状態の変化」をイベントとして発行し、UIはそれを購読して描画する。人間プレイヤーの入力待ちは `IPlayerAgent` の非同期実装(`async Task`)として表現し、UI側が操作を完了させるまでエンジンが待つ。

```csharp
public abstract record GameEvent;
public record TileDrawn(int Seat, Tile? Tile) : GameEvent;       // 他家のツモ牌は null
public record TileDiscarded(int Seat, Tile Tile, bool Riichi) : GameEvent;
public record MeldDeclared(int Seat, Meld Meld) : GameEvent;
public record RoundEnded(RoundResult Result) : GameEvent;

public interface IGameObserver
{
    void OnEvent(GameEvent e);
}
```

| UI | 用途 | 方針 |
| --- | --- | --- |
| コンソール | 開発初期の動作確認、AI同士の自動対戦 | 最初に作る。牌は `1m 2p 東 中` のような文字で表示 |
| Blazor WebAssembly | 製品版(ブラウザ) | コアをプロジェクト参照し、`IGameObserver` を実装したコンポーネントで描画。牌はSVG画像で表示し、リーチ・鳴き・和了・流局に演出と掛け声を付ける。通常モード・ヒロインモード・対戦モードがあり、管理者画面で遊べるモードを選んだ URL を発行し、2 つ以上ならモード選択画面から選ぶ |
| Unity / WPF | 将来の拡張 | コアをそのまま取り込み、`IGameObserver` で描画する |

コンソール版でAI4人の対戦を1万半荘まわせるようにしておくと、AIの強さ比較とバグ発見に使える。

**ブラウザ版(Blazor WebAssembly)の注意点**

- ブラウザはシングルスレッドで動く。AIの思考中に画面が固まらないよう、打牌ごとに `await Task.Yield()` を挟み、重い計算は小分けにする
- 人間の入力待ちは `TaskCompletionSource` で表し、牌のクリックで完了させる
- リーチ中は、ツモ和了・暗槓・加槓のどれもできなければ自動でツモ切りする(`WebHumanAgent.AutoTsumogiri`。ツモ牌を `AutoDiscardDelayMs` = 0.6秒見せてから捨てる)。どれかができるときは入力待ちにして、「ツモ」「暗槓」「ツモ切り」のボタンから選ばせる
- 全画面・横向き: 対局開始ボタンを押したときに、ブラウザの全画面表示(アドレスバー・タブ・Android の画面下のボタンを消す。`requestFullscreen`)と横向きの固定(`screen.orientation.lock`)を試す。向きの固定は全画面にできなくても試す(ホーム画面から開いた場合などに効く)。iPhone の Safari はどちらにも対応していないため、ゲーム画面全体を `.game-root` で囲み、縦向きのときは CSS で 90° 回して横画面で表示する(端末の向きに関係なく横画面になる)。結果ダイアログ・役の演出・告白もこの枠の中に置き、大きさは枠を基準にする単位(cqw・cqh)で決める。iPhone でバーを消すには「ホーム画面に追加」から開く(manifest は display: fullscreen・orientation: landscape)ので、開始画面に案内を出す。`viewport-fit=cover` で横向きの iPhone のノッチの横まで使い、卓と手牌はノッチ側(左右)の安全領域だけ避ける
- 自分の手牌は他の牌より大きく表示する。手牌は卓(16:9)の外、画面の枠(`.viewport`)に置き、横長のスマホでは卓の左右の余白まで使って、14枚+ツモ牌が画面の幅に収まる最大の大きさにする(幅 = (画面の幅 − 10cqh) ÷ 14、上限は画面の高さの 15%。19.5:9 のスマホで約 14.8cqh、16:9 で約 12cqh)。鳴いた牌(手牌の 55%)は手牌と同じ列の右に並べ、手牌と重ならないようにする。手牌が自分の河に重なりにくいよう、卓の中心は (50cqw, 42cqh) に置く
- チー・ポン・カン・ロンができるときは、手牌の上に大きなポップアップ(`call-popup`)を出す。捨てられた牌を大きく見せ、色分けした大きなボタン(チー: 緑、ポン: 青、カン: 紫、ロン: 赤、パス: 灰)を並べる。ボタンは下に厚みを付け、押すと沈むようにする。自分の番の暗槓・加槓・ツモ・九種九牌も同じポップアップで出すが、手牌は隠さないので、見送るときはそのまま牌を捨てればよい。リーチ・ツモ切りは右下のボタン(文字を大きくした)に残す
- 局が終わるとエンジンは次の局の配牌まで先に進む(止まるのは次の問い合わせの時点)。そのため `GameSession` は局が終わった時点の `PlayerView` を保存し、結果を表示している間(和了・流局の演出中を含む)はそれを見せる
- 初回は.NETランタイムごと読み込むため数MBかかる。読み込み中の表示を用意する
- 公開は `dotnet publish` の出力(静的ファイル)をGitHub Pagesなどに置くだけで、費用は0円
- 牌は画像(`wwwroot/images/tiles/*.svg`、300×420)で表示する。ファイル名は「数字+種類」(m=萬子、p=筒子、s=索子、z=字牌 1東 2南 3西 4北 5白 6發 7中)、赤5は `0m`/`0p`/`0s`、裏は `back`。`TileImage` コンポーネントが `Tile` からファイル名を決める。パスは GitHub Pages のサブパスでも動くよう `/` で始めない

**ブラウザ版の演出と音声**

- 対局開始(バトルスタート)・リーチ・チー・ポン・カン(暗槓・加槓を含む)・ロン・ツモ・流局(途中流局・流し満貫を含む)で、画像の演出と掛け声を出す
- バトルスタートは対局開始時に卓の中央に大きく出し、`StartEffectMs`(1.8秒)待ってから配牌する
- 局が変わったとき(2 局目から。本場が増えたときも)は、卓の中央で散らばった牌の裏が 2 段 × 8 枚の山にそろい(積み直し)、続けて「東2局」と「1本場 ・ 親: CPU1」を大きく出す(`Components/RoundIntro.razor`、1.8 秒)。最初の局はバトルスタートがあるので出さない。通常・ヒロインモードは、局の結果の「次へ」を押してからこの演出の間(`GameSession.RoundIntroMs`)だけ対局を止めておき、終わってから次の局が動き出す。対戦モードは演出を出すだけで、サーバーの対局は止めない(全員の「次へ」がそろった時点で次の局が動き出す)。「もう一度」や、対戦で部屋主が続けて次の対局を始めたとき(終局の結果を見ていた人は対局画面のまま)も、前の対局の最後の局を覚えたままにしないよう、対局ごとに演出を作り直す(`Home` の `gameNumber`・`BattleClient.GameCount` を `@key` にする)
- 画像は `wwwroot/images/effects/{battle_start,riichi,chi,pon,kan,ron,tsumo,ryukyoku}.png`(1024×576・透過。`battle_start` 以外は支給素材)、音声は `wwwroot/sounds/` の同名の `.wav`
- 流れ: `GameSession.OnEvent` が出来事を受けて `Effect`(`EffectInfo`: 連番Id・名前・席・大きい演出か)を設定する → `EffectView` コンポーネントが Id ごとに要素を作り直して CSS アニメーションを出し、音は `SoundBus.Play` に頼む。手書きの JavaScript は使わない
- 鳴き・リーチは宣言した席の側(自分=下、下家=右、対面=上、上家=左)に約1.2秒。和了・流局は卓の中央に大きく出し、`ResultDelayMs`(1.5秒)待ってから結果ダイアログを出す(`IsResultReady`)
- 卓の右上の「音 ON/OFF」ボタンで掛け声を止められる
- 音の鳴らし方(`Game/SoundBus.cs`・`Game/SoundPool.cs`・`Components/SoundPlayer.razor`): iPhone・iPad の Safari は、画面をタップしたときに一度鳴らした `<audio>` 要素でないと、あとから自動で鳴らすのを許さない。音ごとに `<audio autoplay>` を作り直すやり方では、1 試合目は鳴っても、そのうちリーチ・ポンなどの声が鳴らなくなっていた。そこで、`MainLayout` に音の `<audio>` を 6 つと BGM 用を 1 つだけずっと置いておき(`SoundPlayer`)、使っていない要素には無音の `sounds/silence.wav`(0.05 秒)を入れておく。画面をタップしたとき(`MainLayout` の `@onclick`・`@ontouchend` → `SoundBus.OnTap`。押したことを外に伝えないボタンがあるので指を離したときも)に、空いている要素で無音を鳴らして使えるようにする。1 回目に失敗しても(鳴らせたと分かるまで)タップのたびに試す
  - 鳴らし方: 掛け声・役の読み上げ・カウントダウン・ヒロインのハートの一言・告白のセリフは `SoundBus.Play(ファイル, 鳴り終わったとき)` で頼む(止めるための番号を返す。`SoundBus.Stop(番号)`)。`SoundPlayer` は空いている要素を選んで(`SoundPool`。全部使っていたら、いちばん前に鳴らし始めた要素)`src` を差し替え、ブラウザに元からある `HTMLMediaElement.prototype.load`・`play`・`pause` を JS 相互運用で呼んで鳴らす。鳴っている声は空きにならないので、次の音(持ち時間のカチカチなど)で途中で切れない。鳴り終わった(`ended`)・鳴らせなかった要素は空きに戻し、無音を入れ直す(タップしたときに前の音が鳴らないように)。前の音の「鳴り終わった」が、あとから入れた音を鳴らす前に届いても取り違えないよう、要素ごとに番号札を付けて今の札の知らせだけを受け付ける
  - 同時に頼んだ音は、待たずにいっしょに鳴らし始める(BGM の曲の読み込みや、ほかの音の始まりを待つと、ポン・リーチの声が遅れるため)
  - 前の音を止めるとき: 役の読み上げは結果の「スキップ」で、ヒロインのハートの一言は結果の「次へ」で止める(音の鳴らし方を変える前は、音の要素を消すと止まっていたので、それに合わせる。告白のセリフや次の局の声と重ならないように)
  - 同じ演出をもう一度出さない: 演出(`EffectInfo`)は最後のものを覚えたままなので、対局画面を作り直したとき(管理者画面から戻った・対戦で読み込み直した など)に前の「ロン」などが出てしまう。出してから 3 秒(`EffectInfo.FreshMs`)より前の演出は、画面を作り直しても絵も声も出さない。対戦で部屋に入り直したときの最初の画面に入っている前の演出も出さない(バトルスタートは出す)
  - 告白のセリフ: 「オート」ではタップせずに次のセリフへ進むので、`<audio autoplay>` では iPhone で鳴らないことがある。そのため `SoundBus` で鳴らし、鳴り終わりの知らせで次のセリフへ進む。タップで次へ進んだとき・場面を閉じたときは、前のセリフの声を止める
  - 自己紹介・選んだときのセリフ・管理者画面の試聴は、タップした処理の中で `<audio autoplay>` を作るので(Blazor はタップの処理の中で画面を書き換える)、いまもそのまま
  - 確かめられないこと: iPhone で BGM と声を同時に流せるか、電話などで音が止められたあとにまた鳴るかは、テストでは確かめられないので実機で確かめる
- BGM(`Game/BgmSettings.cs`・`Game/BgmDeck.cs`): 場面ごとに曲を流す。どの場面も、管理者画面で曲を選べ(「なし」もある。並べる曲は下の「管理者画面・URL 管理画面に並べる曲」)、既定はその場面のオリジナルの曲。曲の最後まで流れたら最初から繰り返す(`<audio loop>`)
  | 場面 | URL の設定 | 既定の曲(元のファイル) | 流すとき |
  | --- | --- | --- | --- |
  | 対局 | `bgm=` | 君だけの風景 `kimidake`(`BGM/Battle/`) | 対局画面を出している間(局の切り替わりの演出の間も) |
  | 計算画面 | `cbgm=` | Sunrise `sunrise`(`BGM/Calculation/`) | 局の結果(点数の計算)のダイアログと、終局の点数を出している間。和了・流局の演出の間は対局の曲のままで、結果のダイアログが出たら切り替える。次の局が始まると対局の曲に戻る |
  | モード選択 | `mbgm=` | マフラーとオリオン `orion`(`BGM/ModeChoice/`) | URL を開いたときのモード選択画面(遊べるモードが 2 つ以上のとき) |
  | 通常モード | `nbgm=` | Obtain `obtain`(`BGM/NomalMode_Main/`) | 通常モードのメイン画面(開始画面) |
  | ヒロイン | `hbgm=` | 夜が明けたら `yoake`(`BGM/HerionMode_Main/`) | ヒロインモードのメイン画面(女の子を選ぶ画面。紹介・アルバムを開いている間も) |
  | オンライン対戦 | `obgm=` | Come Again `come_again`(`BGM/OnLineBattleMode_Main/`) | オンライン対戦のメイン画面(部屋を作る・入る画面と待機画面) |
  | 告白(女の子ごと) | `lbgm=` | 月城玲奈は マーガレットを見つめて `margaret`(`BGM/LoveScene/Rena/`)、曲を用意していないほかの子はなし | その子の告白の場面(ハートが 5 個貯まったとき・アルバムからもう一度見るとき)。セリフの声と一緒に流す |
  - 既定の曲と同じなら URL に付けず、「なし」は `none` と付ける。指定なし・知らない値は既定の曲(`BgmSettings.Parse`)。モード選択の曲はモードが 2 つ以上、通常モード・ヒロイン・オンライン対戦の曲はそのモードがあるときだけ付ける(`BgmSceneUi.ScenesFor`。管理者画面・URL 管理画面にも、使う場面の行だけ出す)。対局の曲は、前は「なし」が既定だったので、`bgm=` の無い発行済みの URL も君だけの風景が流れる
  - ほかの画面(管理者画面など)に移ったときは止める。前は通常モードの開始画面・対戦の待機画面では流さず、告白の場面では声が聞こえるように止めていたが、それぞれの場面の曲を流すようにした
  - 管理者画面・URL 管理画面に並べる曲: どの場面(対局・計算画面・モード選択・通常モード・ヒロイン・オンライン対戦)も、「なし」と、素材フォルダ `BGM/` のその場面のフォルダの曲だけを並べる(`BgmTrack.Folder`・`BgmSceneInfo.Folder`・`BgmSettings.TracksFor`)。行の最後の「＋ 全曲から選ぶ」を押すと、ほかの場面の曲も並べて選べる(もう一度押すと戻る。フォルダの外の曲を選んでいる行は、いつもすべての曲を並べる)。女の子ごとの告白の曲も同じく、「なし」とその子のフォルダ `BGM/LoveScene/(ID の頭を大文字にした名前。玲奈は Rena)` の曲だけを並べ(`LoveBgm.Folder`・`LoveBgm.TracksFor`)、「＋ 全曲から選ぶ」ですべての曲から選べる。曲を用意していない子は、最初は「なし」だけ
  - 告白の曲(`LoveBgm`): 女の子ごとに選ぶ。管理者画面・URL 管理画面の女の子ごとの行(`HeroineUrlSettings`)の「告白BGM」で選ぶ(並べる曲は上のとおり。管理者画面では選ぶと試聴できる)。URL には `lbgm=rena:none,mitsuki:margaret` のように、既定と違う子だけを付ける(ヒロインモードがあるときだけ)。知らない子・曲は無視する。告白の場面の右上の「BGM」ボタン(その子に曲があるときだけ出す)でも、ほかの場面と同じく BGM をまとめて止める・流す
  - 切り替え: `Home` が描き直すたびに、今の画面の場面(`CurrentBgmScene`)の曲を `SoundBus.SetBgm` で頼む(同じ曲なら何もしない)。`SoundPlayer` は BGM 用の `<audio>` を 4 つ置き、場面ごとの曲を別の要素に入れておく(`BgmDeck`)。前の曲は止めるだけにして、同じ曲に戻ったら止めたところから続きを流す(対局 → 計算画面 → 対局 と切り替えても、対局の曲が最初からにならない)。要素が足りなければ、いちばん前に使った要素に新しい曲を入れる
  - BGM の ON/OFF: 対局画面の右上・モード選択画面の右上・通常モードの開始画面の右上・オンライン対戦の画面の右上・ヒロインのメイン画面(「音 ON/OFF」の隣)・告白の場面の右上の「BGM」ボタンで、すべての場面の BGM をまとめて止める・流す(その画面に曲があるときだけ出す)。止めたことは端末の `localStorage`(`mahjong.bgm.off`)に覚えておき、次に開いたときも止めたまま。「音 ON/OFF」(声)とは別
  - iPhone・iPad は、画面を一度押すまで音を流せない。URL を開いてすぐのモード選択画面では、どこかを押したときに曲が流れ始める(押す前に流せなかった曲は、押したときに流し直す)
  - 曲は `wwwroot/sounds/bgm/` に英数字の名前で写して置く(元のファイルは素材フォルダ `BGM/` の場面ごとのフォルダ)。曲を増やすときは `BgmSettings.All` に 1 行足す。掛け声が聞こえるよう音量を 0.35 にする(ブラウザに元からある `Reflect.set` で `volume` を変える。iPhone・iPad は音量を変えられないので、元の大きさで流れる)
- 掛け声は開発用ツール `tools/VoiceGen`(C#、Windows 専用)で作る。Windows の日本語音声合成で読み上げ、短い効果音と重ねて WAV に書き出す。作り直すときは `dotnet run --project tools/VoiceGen`。ツールはソリューションに含めない(GitHub Actions の Linux ビルドに影響させないため)
- バトルスタートの画像は開発用ツール `tools/EffectGen`(C#、Windows 専用)で描く。ほかの演出と同じ「黒い筆の帯+縁取りした太い文字」の調子で、Windows のフォント(HG創英角ゴシックUB)を PNG に焼き込むため、スマホのフォントに左右されない。作り直すときは `dotnet run --project tools/EffectGen`(これもソリューション外)
- 点数計算の演出: 局の結果ダイアログでは、成立した役を 1 つずつ順に出す(`ResultReveal`)。役ごとに画面中央へ役の演出画像を大きく出して掛け声を流し、「+2翻」を添えて、役の一覧に 1 行ずつ足しながら合計翻数を数え上げる(1 役 1.15 秒、役満は 1.7 秒)。役をすべて出したら、満貫・跳満・倍満・三倍満・数え役満・ダブル役満などの区切りの演出を出し、点数を 0 から数え上げる。ダブロンは 1 人ずつ順に見せ、流し満貫は演出を 1 回出す。演出が終わるまで、ヒロインの反応・点数の表・「次へ」は出さない。「スキップ」で全部をすぐ表示できる
- 役の演出画像と掛け声: 役の名前・ファイル名・読み方・格は `YakuEffects`(`Game/YakuEffects.cs`)にまとめ、`tools/EffectGen`・`tools/VoiceGen` もこのファイルをリンクして読む(二重管理しない)。対象は標準役の全部(役牌は白・發・中の 3 つ)、ドラ・赤ドラ・裏ドラ、点数の区切り(満貫〜トリプル役満)、流し満貫の 54 種類。画像はバトルスタートと同じ「黒い筆の帯+縁取りした太い文字」で、帯の下に読み方を小さく書く。文字の色は格で変える(1〜2 翻とドラ: 金とオレンジ、3 翻以上: ピンクと紫、役満: 虹色、区切り: 白から金と赤)。1024×576 の透過 PNG を素材フォルダ `mahjong_yaku_effects/` と `wwwroot/images/yaku/` に同じものを書き出す(縮小すると PNG の圧縮が効きにくく、かえって大きくなるため)。掛け声は読み方を Haruka で読み上げ、格に合わせた効果音(1〜2 翻: 明るい 2 音、3 翻以上: きらめき、役満: 銅鑼、区切り: 和了の音)と重ねて `wwwroot/sounds/yaku/{ID}.wav` に書き出す。一覧に無い役の名前が来たときは、文字だけの演出にする

**ブラウザ版のモードと管理者画面**

- モードは URL の `?mode=` で決める(`GameMode`・`GameModes`)。指定なし・`normal` は通常モード、`heroine` はヒロインモード、`battle` は対戦モード
- 遊べるモード: 管理者画面で、URL を送る人が遊べるモードを通常・ヒロイン・対戦から選ぶ(1 つ以上)。設定の形は、1 つだけなら `mode=…`(通常モードだけなら何も付けない)、2 つ以上なら `modes=normal,heroine,battle` のように並べる(`GameModes.ShareUrl`)。この設定は発行した URL の一覧(下の「URL 管理」)に入り、遊ぶ人に送る URL は `?t=ID` だけになる。遊べるモードが 1 つなら、開くとそのモードの開始画面が出る。2 つ以上なら、開くとモード選択画面が出る。モード選択画面には遊べるモードだけをカードで並べ、「遊ぶ」で選ぶ。選ぶと、読み込み直しても同じモードで開くよう URL に `&mode=…` を足す(`GameModes.WithMode`。履歴は増やさない)。開始画面・対戦の最初の画面(部屋に入る前)の左上の「‹ モード選択へ」でモード選択画面に戻る(遊べるモードが 1 つなら出さない)。遊べるモードに無いモードを `&mode=` で指定しても開かず、モード選択画面を出す(`GameModes.ParseAllowed`・`InitialMode`)。対戦の招待 URL は部屋主の URL の ID を付けた `?t=ID&mode=battle&room=…` で、招待された人は対戦モードだけを遊ぶ(部屋主の URL を無効にすると、招待 URL も使えなくなる)
- URL 管理: 発行した URL の一覧は `wwwroot/links.json`(`ShareLinkList`。ID・発行日時・有効か・設定)。遊ぶ人が `?t=ID` を開くと、ゲームと同じ GitHub Pages からこのファイルを読み(GitHub Pages は 10 分ほど覚えておくので、毎回読み直させる)、有効な ID なら一覧の設定で遊べる。一覧に無い・無効にした・ID の付いていない URL(前の形の `?mode=…` など)は「この URL は使えません」などと出して遊べない(`ShareLinks.Check`)。設定(モード・CPU の強さ・雀卓・掛け声と役の声・女の子の声・BGM・オート・シード・ヒロインの好感度と告白済み。下の「URL の設定の一覧」)は一覧の値を使い、開いた URL に書き足しても変えられない(部屋番号などは開いた URL の値を使う。`ShareLinks.Merge`)。サーバーを使わないので、通常・ヒロインモードは今までどおりサーバーなしで開ける。手元の開発サーバー(localhost)では、確かめやすいよう前の形の URL でも遊べる(`ShareLinks.RequiresLink`)
  - 管理者画面の「URL を発行する」で、メモ(誰に送るか)を書いて発行すると、ID(英小文字と数字 10 文字。暗号用の乱数)を作って一覧に足す。管理者画面の上の「URL 管理」から URL 管理画面(`/admin/links`)を開くと、発行した URL を新しい順に並べ、有効・無効・発行日時・メモ・遊べるモード・シード・URL のコピーを出す。「無効にする」「有効にする」で切り替える。発行したあとに管理者画面の設定(告白済みなど)を変えると、発行した URL の下に「変えた設定は、上の URL にはまだ入っていません」と出し、「今の設定をこの URL に反映する」で、その URL の設定を今の設定に置き換える(`ShareLinkList.SetQuery`。発行した URL が画面に出たままなので、入ったと取り違えないように)
  - 一覧の書き換え: ブラウザから GitHub の API(contents)で `links.json` を直接書き換えてコミットする(`GitHubLinkRepository`。ほかの端末の変更を消さないよう、毎回読み直してから書く)。コミットで GitHub Actions が GitHub Pages に公開し直すので、発行・無効化が遊ぶ人に効くまで数分かかる。リポジトリは `wwwroot/appsettings.json` の `GitHubRepo`・`GitHubBranch`。書き換えには GitHub の鍵(fine-grained personal access token。このリポジトリだけ・Contents の Read and write)が要り、URL 管理画面で一度入れると、その端末の `localStorage`(`mahjong.links.githubToken`)に保存する。入力欄はブラウザのパスワード保存に対応させ(ユーザー名「麻雀 URL 管理(GitHub の鍵)」と鍵)、ブラウザの設定で localStorage が消えても自動入力で戻せるようにする。保存できなかったとき(プライベートブラウズなど)は画面で知らせる。鍵が無い端末では公開中の一覧を見るだけ。`links.json` はリポジトリに必ずあるので、読もうとして見つからない(404)ときは、鍵でこのリポジトリを読めないとみなして「この鍵では書き換えられません」と出す(空の一覧として扱わない)。Render は `render.yaml` の `buildFilter` でサーバーに関係するファイルが変わったときだけ作り直すので、一覧を書き換えても対局中の部屋は止まらない
  - メモ: リポジトリは公開なので `links.json` には書かず、管理者の端末の `localStorage`(`mahjong.links.memo`。ID → メモ)にだけ保存する(`LinkMemoStore`)。ブラウザのデータを消すと消えるので、書き出し(コピー)・読み込み(貼り付け)で残したり別の端末に移したりできる
  - ヒロインの好感度・告白済み: 遊べるモードにヒロインモードがあるとき、管理者画面・URL 管理画面で女の子ごとに、その URL を開いた人のハートの数(変えない・0〜5 個)と告白済みを決められる(`HeroineUrlSettings`)。設定の `hearts=rena:3,miu:5`・`confessed=rena,miu` に入る(`GameModes.ToHeartsQuery`・`ToConfessedQuery`)。好感度・告白済みは端末ごとの保存なので、PC の管理者画面で変えてもスマホや URL を送った人には効かないが、URL の設定に入れればどの端末で開いても同じになる。管理者画面の下の「この PC だけの好感度(テスト用)」は、取り違えないよう、ふだんは閉じておく
    - 告白済み: 端末には保存せず、開いている間だけ告白済みとして扱う(`AffectionStore.SetGranted`。`IsConfessed` は端末で告白された子と URL で告白済みにした子のどちらも告白済み)。アルバムで特別な画像を見られ、告白の場面は出ない。URL から外すと告白前に戻る(その端末で実際に告白されていれば告白済みのまま)。管理者画面の「この端末の好感度」には端末で告白されたかだけを出す(`IsConfessedOnDevice`)
    - 好感度: ヒロインモードを開いたときに、URL の数をその端末のハートにする。毎回入れ直すと和了して増えた分が戻ってしまうので、入れた URL の ID と数を `localStorage`(`mahjong.affection.url.{ID}`)に覚えておき、管理者が数を変えたとき・別の URL で開いたときだけ入れ直す(`AffectionStore.ApplyUrlHeartsAsync`)。そのあとは遊んだ分だけ増える。管理者がその子を「変えない」に戻したら覚えた分を消すので、あとで同じ数に決め直しても、次に開いたときにもう一度入る。ハートが 5 個で告白前なら、次に和了したときに告白の場面が出る。「この端末の好感度と告白をすべてリセット」で覚えた分も消し、次に開いたときにもう一度入れる
    - 女の子の声: 標準の声(Windows の音声合成)の代わりに使える声を、管理者画面・URL 管理画面で女の子ごとに選べる(`HeroineVoices`。いまは月城玲奈の「四国めたん」だけ)。設定の `hvoice=` に入る(ヒロインモードがあるときだけ)。オリジナルの声がある子はその声が既定(`HeroineVoices.DefaultFor`。玲奈は四国めたん)で、既定と同じなら付けず、標準の声にした子は `rena:standard` と付ける(`hvoice=` の無い発行済みの URL も、玲奈は四国めたんになる)。選んだ声では、自己紹介・選んだときのセリフ・告白のセリフをその声で流し、標準の声には無い「ハートが増えたとき(和了したとき)の一言」も声で流す。ファイルは `sounds/voices/metan/rena/` の `intro`・`select`・`reaction_{1〜5}`・`confession_{1〜4}`.wav。元のファイルは `HerionImage/RenaVoice/`(VOICEVOX の四国めたん あまあま)で、`tools/VoiceGen -- --voicevox` が、VOICEVOX がファイル名に入れるセリフの書き出し(「001_四国めたん(あまあま)_「はじめまして、月….wav」)を `Heroine.cs` のセリフと照らし合わせ、書き出しがいちばん長く(5 文字以上)一致するセリフの声とみなして、前後の無音を削って写す(読み方をかなで入れ直した「はじめまして、つ…」も自己紹介になる。同じセリフが 2 つあれば番号の大きい方。声の無いセリフは、前に写した声がそのまま残る)。「VOICEVOX:四国めたん」の表記は、掛け声と同じクレジットの一覧に載せる
  - 開いた日時・開いた人の IP アドレスは記録しない(サーバーとデータベースが要るため)
  - 鍵の仕組みは画面の中で確かめるだけなので、作りを知っている人ならすり抜けられる(普通に使う人を止める程度のもの)
- 管理者画面は `/admin`(画面上のどこにもリンクを置かない隠し URL。パスワードなし。URL の発行・無効化には GitHub の鍵が要る)。遊べるモードと対局の設定(CPU の強さ・雀卓・掛け声の声・役の声・BGM・オートの強さ・シード・ヒロインの好感度と告白済みと声)を選び、URL を発行する。設定は遊べるモードすべてに共通。開いたときは、どの設定も既定の値(下の表)から始まる。GitHub Pages では `404.html` を `index.html` と同じにしているため、`/admin`・`/admin/links` を直接開いても動く
- URL の設定の一覧: 管理者画面で選んだ設定は、`links.json` の設定(`query`)に次の名前で入る。既定の値と同じ設定は付けない(URL を短くし、既定を変えたときに前の URL もついてくるため)。知らない値は既定の値として扱う

  | 名前 | 中身 | 既定(付けないとき) | 決めるところ |
  | --- | --- | --- | --- |
  | `mode` / `modes` | 遊べるモード(1 つなら `mode=heroine`、2 つ以上なら `modes=normal,heroine,battle`) | 通常モードだけ | `GameModes.ShareUrl`・`ParseAllowed` |
  | `cpu` | 通常・ヒロインモードの CPU 3 人の強さ(`cpu=521` のように 3 桁) | 全員 Lv2 | `CpuSettings` |
  | `table` | 雀卓(`green`・`blue`・`wine`・`pink`・`black`・`sunset`) | 夕暮れのデッキ `sunset`(オリジナル) | `TableSettings` |
  | `voice` | 掛け声の声(`zundamon`・`standard`) | ずんだもん(オリジナル) | `VoiceSettings.Parse` |
  | `yvoice` | 役の読み上げの声(掛け声と同じなら付けない) | 掛け声と同じ声 | `VoiceSettings.ParseYaku` |
  | `hvoice` | 女の子の声(`rena:metan`・`rena:standard`。ヒロインモードがあるときだけ) | オリジナルの声がある子はその声(玲奈は四国めたん)、ほかの子は標準 | `HeroineVoices` |
  | `bgm`・`cbgm`・`mbgm`・`nbgm`・`hbgm`・`obgm` | 場面ごとの BGM(対局・計算画面・モード選択・通常モード・ヒロイン・オンライン対戦。曲の名前か `none`) | その場面のオリジナルの曲 | `BgmSettings` |
  | `lbgm` | 女の子ごとの告白の場面の BGM(`rena:none`・`mitsuki:margaret`。ヒロインモードがあるときだけ) | その子のオリジナルの曲(玲奈はマーガレットを見つめて)、曲の無い子はなし | `LoveBgm` |
  | `autolv` | 「オート」の AI の強さ(1〜5) | Lv5 | `GameModes.ParseAutoLevel` |
  | `seed` | 牌山のシード | ランダム | `Home` |
  | `confessed` | 告白済みにする女の子(ヒロインモードがあるときだけ) | なし | `GameModes.ParseConfessed` |
  | `hearts` | 女の子ごとのハートの数(ヒロインモードがあるときだけ) | 変えない | `GameModes.ParseHearts` |

  - これとは別に、開いた URL の `t`(URL の ID)・`room`(対戦の部屋番号)・`server`・`heroine`・`start`・`auto`(画面確認用)は、一覧ではなく開いた URL の値を使う(`ShareLinks.PassThroughKeys`)
  - 2026 年 12 月に、声と雀卓の既定を標準・緑の羅紗からオリジナル(ずんだもん・四国めたん・夕暮れのデッキ)に変えた。それより前に発行し、`voice=`・`table=`・`hvoice=` を付けていない URL も、開くとオリジナルになる。標準や緑の羅紗に戻したいときは、URL 管理画面で選び直す(`voice=standard`・`table=green`・`hvoice=rena:standard` が付く)
- シード: 開始画面のシード欄は無くし、遊ぶ人は選べない(いつもランダム)。管理者画面でシードを入れると URL の設定の `seed=` に入り、その URL の対局はいつも同じ牌山になる(初期値は空欄=ランダムで、そのときは付けない)。対戦モードは部屋主が開いた URL の設定のシードを「対局開始」でサーバーに送る(`BattleHub.StartGame(seed)`)
- CPU の強さ: 管理者画面で CPU1〜CPU3 の強さを Lv1〜Lv5 から選ぶと、URL の `cpu=` に 3 桁で入る(例: `cpu=521` は CPU1 が Lv5、CPU2 が Lv2、CPU3 が Lv1。`CpuSettings`)。通常・ヒロインモードの分で、遊べるモードが対戦モードだけのときは付けない。指定なし・不正な値は全員 Lv2 で、全員 Lv2 のときは URL に付けない。遊ぶ人は開始画面で強さを変えられず、表示だけされる(対局中も他家の名前の横に「Lv3」のように出す)
- 雀卓: 管理者画面で卓の画像を選ぶと、URL の `table=` に入る(`TableSettings`。緑の羅紗 `green`・紺の羅紗 `blue`・ワインレッド `wine`・さくら色 `pink`・漆黒 `black`・夕暮れのデッキ `sunset`)。指定なし・知らない値は、オリジナルの絵から作った夕暮れのデッキ(`TableSettings.Default`)で、そのときは URL に付けない(緑の羅紗などは `table=green` などを付ける。前は緑の羅紗が既定だったので、`table=` の無い発行済みの URL も夕暮れのデッキになる)。画像は `wwwroot/images/tables/`(1280×720 の JPEG)で、羅紗は `tools/EffectGen` がグラデーションと細かいノイズで描き、夕暮れのデッキはヒロインモードの背景(`deck.jpg`)をぼかして暗くしたもの。`Home` が卓(`.stage`)の `background-image` に指定する
- 掛け声の声: 管理者画面で、バトルスタート・チー・ポン・カン・リーチ・ロン・ツモ・流局の掛け声の声を選ぶと、URL の設定の `voice=` に入る(`VoiceSettings`)。ずんだもん `zundamon`(`sounds/voices/zundamon/{名前}.wav`。オリジナルの声なので既定で、指定なし・知らない値もこれ。そのときは付けない)と、標準 `standard`(`sounds/{名前}.wav`。`VoiceSettings.Standard`。選ぶと `voice=standard` を付ける。前は標準が既定だったので、`voice=` の無い発行済みの URL もずんだもんになる)。ずんだもんの音声は VOICEVOX で作ったもので、元のファイルは `mahjong_effects/voice/`(`001_ずんだもん(ノーマル)_バトルスターート.wav` など)、アプリには演出の名前に合わせた名前で写して置く。VOICEVOX の利用規約により「VOICEVOX:ずんだもん」などの表記が要るので、開始画面・モード選択画面・対戦の待機画面の右下に小さく薄い「クレジット」ボタンを置き、押すとクレジットの一覧を開く(`CreditsButton`。対局中は出さない)。一覧は、選べる声すべてのクレジット(`VoiceStyle.Credit`・`HeroineVoice.Credit`)と、その声を使っているところ(掛け声・役の読み上げ、月城 玲奈の声)を、使っている声に関係なくいつも載せる。管理者画面で声を押すとバトルスタートの声で試聴でき、URL 管理画面で発行済みの URL の声も変えられる。声は遊ぶ人ごとの設定なので、対戦モードでは人によって違う声で聞こえる。和了したときの役の読み上げの声は、掛け声とは別に管理者画面の「役の声」で選び、URL の設定の `yvoice=` に入る(掛け声と同じ声なら付けない。`yvoice=` の無い URL(役の声を選べるようにする前に発行したものも)は、掛け声と同じ声で読む。`VoiceSettings.ParseYaku`・`YakuSoundOf`)。URL 管理画面でも「役の声」を変えられ、掛け声を変えても役の声は変わらない(`ShareLinks.WithVoice`・`WithYakuVoice`)。管理者画面で役の声を押すと「タンヤオ」の声で試聴できる。ずんだもんの役の声は `mahjong_yaku_effects/voice/`(ずんだもん あまあま。`001_ずんだもん(あまあま)_リーチ.wav` など)から、役の ID の名前で `sounds/voices/zundamon/yaku/{ID}.wav` に写して置く(効果音は重ねない)。ずんだもんの声は掛け声・役とも、`dotnet run --project tools/VoiceGen -- --voicevox`(`tools/VoiceGen/Voicevox.cs`) で前後の無音を削って写す(元のファイルは頭に 0.1〜0.4 秒の無音があり、画像より声が遅れ、役の声は次の役に切り替わるときに途中で切れるため。元のファイルは変えない)。ずんだもんの役の声は最長 1.3 秒ほどあるので、ずんだもんのときは役 1 つを 1.45 秒見せる(`VoiceStyle.YakuMs`。標準は 1.15 秒)。どの声も役を見せている間に言い終わることをテストで確かめる。役牌(白・發・中・自風牌・場風牌)は「ヤクハイ」1 つで読み。ドラ・赤ドラ・裏ドラと満貫〜トリプル役満の区切りは、元のずんだもんの声に無かったので、この PC で起動した VOICEVOX のエンジン(`http://127.0.0.1:50021`)に同じずんだもん(あまあま)で読ませて作り、VOICEVOX と同じ形の名前(`040_ずんだもん（あまあま）_ドラ.wav` など)で `mahjong_yaku_effects/voice/` に置いた(`dotnet run --project tools/VoiceGen -- --voicevox-make`。`tools/VoiceGen/VoicevoxMake.cs`。すでにある声は作り直さない)。`VoiceSettings` のずんだもんの役の一覧(`ZundamonYaku`)に無い役が来たときは、標準の掛け声(`sounds/yaku/`)で鳴らす
- 好感度の調整: 管理者画面で、その端末の各ヒロインのハートを −/+ で 0〜5 に変えられる。告白済みかどうかも表示し、「告白を戻す」で未告白に戻せ、「告白済みにする」で告白の場面を見なくても告白済み(特別な画像をアルバムで見られる)にできる(告白の場面を確かめるときは、ハートを5個・未告白にして和了する)
- 通常モード: これまでと同じ
- ヒロインモード:
  - 牌は `wwwroot/images/heroine/tiles/`(ファイル名は通常の牌と同じ)。`Home` が `CascadingValue`(名前 `TileFolder`)で牌のフォルダを渡し、`TileImage` が受け取る。表の画像は通常の牌をピンク系に色替えした仮のもの。裏面(`back.svg`)はピンク地の真ん中にハートを置いた専用の絵で、`tools/EffectGen` が通常の裏面と同じ形・模様で描く(素材として `mahjong_tiles/svg/back_heroine.svg`・`mahjong_tiles/png/back_heroine.png` にも書き出す。通常の `back.*` は上書きしない)
  - 開始画面で攻略する女の子を選ぶ(選ぶまで対局開始できない)。女の子の名前・紹介文・口ぐせ・好きな役・絵・好感度ごとの一言・告白セリフは `HeroineCatalog`(`Game/Heroine.cs`)にまとめる。女の子は4人(月城 玲奈・白河 美月・天野 ひより・望月 美羽)。性格は `HerionImage/ヒロイン プロフィール.txt` に合わせ、ゲーム用に足した設定(口ぐせ・好きな役・打ち方・一言・告白セリフ)もその資料に書く。顔は丸いアイコンで表示し、選んだ子の口ぐせ(選んだ直後は選んだときのセリフ)と好きな役をカードの下に出す
  - キャラクター紹介画面: 選択画面でカードをタップすると、紹介画面(`HeroineProfileView`)が開く。タイプ・名前と読み・ハート・年齢・身長・誕生日・カラー・趣味・口ぐせ・好きな役・打ち方・照れたときの仕草・性格を載せ、開くと自己紹介の音声が流れる(吹き出しをタップするともう一度聞ける)。「この子と打つ!」で攻略する子に決まり、選んだときのセリフの音声が流れる。開始画面に「音 ON/OFF」ボタンを置く。音声は `sounds/heroine/{ID}_intro.wav`・`{ID}_select.wav` で、告白の音声と同じく `tools/VoiceGen` で作る
  - 自分が和了した局(ダブロンで他家と同時の場合も含む)ごとに、好感度(ハート)が1つ増える。最大5個。結果ダイアログに「好感度アップ!」とハート、女の子の一言を出す。対局中は卓の左に女の子とハートを表示する
  - 絵は `HerionImage/`(元画像。素材としてリポジトリで管理する)から開発用ツール `tools/ImagePrep`(C#、Windows 専用、ソリューション外)で切り抜き・縮小し、`wwwroot/images/heroine/` に JPEG で置く(元は 1 枚 2〜4MB、加工後は全部で約 1.6MB)。`girls/` は顔(アイコン画像を4分割したもので、分割した原寸の PNG は `HerionImage/icon/icon_{ID}.png` にも保存する)、`backgrounds/` は開始画面の背景、`pictures/` はご褒美の絵(「桜灯りの四人、夕暮れの思い出」の 6 コマを 1 コマずつに分けた `memories_1〜6` と、夕映えのデッキの絵。分けた原寸の PNG は `HerionImage/Hatsuhinode/split_memories_{番号}.png` にも保存する)、`specials/` は告白で手に入る特別な画像
  - 開始画面の背景は開くたびに `HeroinePictures.Backgrounds` からランダムに選ぶ。好感度が上がったときは、結果ダイアログに `HeroinePictures.Rewards` からランダムに選んだご褒美の絵を出す(前に出した絵は続けて出さない)
  - 告白: 自分が和了した局でハートが5個になっていて、まだ告白されていなければ(`AffectionStore.ShouldConfess`)、結果ダイアログに「……の様子が、なんだかおかしい?」と出し、「次へ」で告白の場面(`ConfessionView`)を全画面で出す。呼び出された場面の地の文 → 告白セリフ(4 行。タップで 1 行ずつ進み、行ごとに音声を流す。セリフの枠の右上の「オート」を押すと、音声が終わったら(`SoundBus` の鳴り終わりの知らせ)0.7 秒おいて次のセリフへ自動で進む。音が OFF のとき・地の文・音声が鳴り終わってから押したときは、文字の長さから読み終わるころを見積もって進む)→「特別な画像を手に入れた!」と画像を並べる。「対局に戻る」で告白済みを保存して次の局へ進む
  - 特別な画像: `HerionImage/Nichijou` の 3 枚のシート(四重奏・キャラクターシート・玲奈の表情シート)を `tools/ImagePrep` でヒロインごとに切り分け、`wwwroot/images/heroine/specials/{ID}_{番号}.jpg`(幅 700 以下)に置く。切り分けた原寸の PNG は `HerionImage/Nichijou/split_{ID}_{番号}.png` にも保存する。使う画像は `Heroine.SpecialNumbers` で番号を指定し、並びの 1 枚目を告白の場面に使う。玲奈 7 枚(1〜7)・美羽 2 枚(1・2)・美月 1 枚(2)・ひより 1 枚(2)。四重奏から切り出した美月の 1 番(シートでは「氷見 美桜」)とひよりの 1 番(「宮下 ひより」と書かれた別の子)は、見た目も名前も別の子なので使わない(ファイルは残してある)
  - アルバム: 開始画面の「📖 アルバム」で開く(`AlbumView`)。ヒロインごとのタブで切り替え、告白済みの子は特別な画像を一覧でき、告白をもう一度見られる。告白前の子は鍵付きで、見られる枚数と条件を出す。最初は選んでいる子(見られなければ見られる子)のタブを開く。画像をタップすると全画面で大きく表示し、左右にスワイプ(マウスはドラッグ、‹ › ボタンも可)で前後の画像へ進む。スワイプは Blazor のポインターイベントで指の移動量を追い、画像を並べた帯をずらして表示する(50px 以上動かしたら次へ。JavaScript は使わない)。告白済みの子はカードに 💌 が付く
  - 告白の音声: `tools/VoiceGen` が `Heroine.cs` をそのまま読み込み(ファイルをリンクしてコンパイルする。セリフを二重管理しない)、Windows の新しい音声合成(OneCore。`Windows.Media.SpeechSynthesis`)で `wwwroot/sounds/confession/{ID}_{行番号}.wav` に書き出す。System.Speech では声を 1 種類しか選べないため、OneCore の声(玲奈・ひよりは Haruka、美月・美羽は Ayumi)と高さ・速さの組み合わせでヒロインごとに声を変える(玲奈: 少し高く甘く、美月: 低めで落ち着いて、ひより: 高く早口、美羽: 高めでとてもゆっくり)。読み間違えやすい言葉(美羽→みう など)は読み方を置き換えてから読ませる。このため VoiceGen の対象は `net9.0-windows10.0.19041.0`
  - 好感度・告白済み・最後に選んだ子は、ブラウザの `localStorage` に保存する(`AffectionStore`。キーは `mahjong.affection.{ID}`・`mahjong.confessed.{ID}`・`mahjong.heroine.selected`)。サーバーが無いため端末(ブラウザ)ごとの保存で、別の端末には引き継がれない。管理者画面から、その端末の好感度と告白を変更・リセットできる
- 対戦モード(`?mode=battle`):
  - ほかの人と最大 4 人で対局する。足りない席は CPU が入る。牌は通常の牌だけ(ヒロインの要素は無い)。雀卓は管理者画面で選べるが、CPU の強さは URL に付けず、部屋を作った人が待機画面で CPU(空席)ごとに選ぶ
  - 対局画面は通常モードと同じ `Home` を使う。`Home` は `IGameSession` を通して対局を見る。通常・ヒロインモードは `GameSession`(ブラウザの中のエンジン)、対戦モードは `BattleClient`(サーバーから届いた画面)
  - 最初の画面(`BattleLobby`): 名前を入れて「部屋を作る」か、4 けたの部屋番号で「部屋に入る」。招待 URL(`?mode=battle&room=1234`)で開くと番号が入っている。名前と端末の ID(つなぎ直したときに同じ席に戻るため)・入っている部屋は `localStorage`(`mahjong.battle.name`・`mahjong.battle.playerId`・`mahjong.battle.room`)に保存し、読み込み直したら同じ部屋に戻る
  - 待機画面: 部屋番号・招待 URL のコピー・4 つの席(入った順に東南西北。部屋主・切断中の印、空席は「CPU が入ります」)・設定。設定は部屋主だけが変えられ、ほかの人には表示だけされる。長さ(東風戦・東南戦)、制限時間(1 手ごと。10・15・20・30 秒・なし。既定は 15 秒)、持ち時間(1 人ごと。なし・30・60・90・120・180 秒。既定は 60 秒。制限時間なしのときは選べない)、CPU の強さ(空席ごとに Lv1〜Lv5。席の行に並べる。`BattleSettings.CpuLevels` は席 0〜3 の順で、人が座った席の分は使わない)。AI サポートを使うか(使う・使わない)は部屋主でなくても人ごとに選べ、この端末に保存する(`mahjong.battle.aiSupport`)。使う人の席には「AI サポート」と出て、ほかの人にも分かる。部屋主の「対局開始」で始まり、全画面・横向きにする(ほかの人は「全画面」ボタンで)
  - 制限時間と持ち時間: 打牌・鳴き・ロン・ツモ・槓など、自分が選ぶ場面すべてに付く。鳴きのポップアップと右下のボタンの上に残り時間のバーと秒数(持ち時間があれば「+ 持ち時間 N」)を出し、5 秒を切ると赤くする。1 手の制限時間を過ぎると、自分の持ち時間を減らしていく(バーは橙で「持ち時間 N」。対局ごとに設定の秒数に戻る)。持ち時間を使い始めたときに警告音(`sounds/time_alert.wav`)を 1 回、持ち時間が残り 10 秒を切ったら 1 秒ごとに秒読みの音(`sounds/time_tick.wav`)を鳴らす(音 OFF なら鳴らさない。音は `tools/VoiceGen --alerts` で作る)。持ち時間もなくなるとサーバーが代わりに打つ(打牌はツモ切り、鳴き・ロンはパス)。サーバーは考えた時間から制限時間を引いた分を持ち時間から減らし、残りを `BattleSnapshot.BankMs` で送る。制限時間を過ぎてから画面を送り直すときは、`RemainingMs` を負の値(過ぎた分)にして、持ち時間の表示が戻らないようにする。警告音は 1 手につき 1 回だけ鳴らす。通信の遅れの分、サーバーは 0.5 秒の猶予を足して待つ。リーチ中のツモ切りは自動
  - 局の結果: 全員が「次へ」を押したら次の局へ進む。押した人には「ほかの人が「次へ」を押すのを待っています…」と出す。90 秒たったら押していない人がいても進む
  - 切断・退出: 対局中に接続が切れた人・「退出」した人の席は CPU(Lv2)が代わりに打つ。切れた人はつなぎ直すと同じ席に戻れる(ブラウザは自動でつなぎ直す)。部屋主がいなくなったら、席が一番前の人が部屋主になる。対局中は新しい人は入れない
  - 終局: 順位を出し、「待機画面へ」で同じ部屋の待機画面に戻る(続けて対局できる)。誰もいなくなった部屋は 10 分、使われていない部屋は 3 時間で片付ける
- すべてのモード共通の対局画面の機能:
  - AI サポート: 右下(ツモ切りボタンの上)の「AI サポート」ボタンで ON/OFF する。ON のあいだ、最強の AI(Lv5)がこの場面ならどうするかを考え、切るとよい手牌の牌・押すとよいボタン(リーチ・ツモ切り・ツモ・槓・チー・ポン・ロン・パス)を水色の四角い枠で囲み、右下に「AI: 5萬 を切る(リーチ)」のように言葉でも出す。問い合わせ(`TurnOptions`・`CallOptions`)が変わるたびに 1 回だけ計算する。対戦モードでは、待機画面で「使う」を選んだ人だけボタンが出て、最初から ON
  - オート: 卓の右上の「オート」ボタンで、AI が代わりに打つ(打牌・鳴き・ロン・ツモ。問い合わせから 0.45 秒おいて送る)。局の結果は点数計算の演出が終わってから 2.5 秒で自動で「次へ」を押す(告白の場面が出るときは止まる)。強さは管理者画面で Lv1〜Lv5 から選び、URL の `autolv=`(1〜5)に入る。既定は Lv5 で、そのときは URL に付けない(`GameModes.ParseAutoLevel`)。オート中は AI サポートの枠は出さない
  - 同じ牌を目立たせる: 手牌の牌を選んで(1 回タップして持ち上げて)いる間、同じ種類の牌が河・副露・ドラ表示牌にあれば、黄色い枠で点滅させる(`TileMarks.FocusKind`。赤ドラも同じ種類として扱う)
  - ドラのキラキラ: ドラ表示牌と、手牌・副露・河にあるドラ(ドラ表示牌の次の牌と赤ドラ)を金色に光らせ、角に星を瞬かせる。`TileImage` の `Sparkle` で、画像を `span.tile-wrap` で包み、`::before`・`::after` に星を描く(画像には疑似要素を付けられないため)

## 9. テスト・ディレクトリ構成・マイルストーン

**テスト戦略**

- **単体テスト(xUnit)**: 役判定・符計算・向聴数は、既知の手牌と正解点数の組を表にして `[Theory]` で網羅する。役1つにつき成立/不成立の例を最低2件
- **プロパティテスト(FsCheck)**: ランダム手牌で「和了形なら向聴数が -1」「牌の総数は常に136」などの不変条件を検証
- **シミュレーションテスト**: シード固定でAI4人を数千半荘まわし、点数の合計が常に10万点・例外なしで終了することを確認
- **ブラウザ版のテスト(`tests/Mahjong.Web.Tests`)**: 画面(Razor)そのものは動かさず、画面の裏の C# を確かめる
  - 音の部品の使い回し: 鳴っている音の部品を次の音で使わないこと、前の音の知らせであとの音を取り違えないこと(`SoundPoolTests`)
  - URL の設定: 書き出し(`GameModes.ShareUrl`)と読み戻し(`Parse` 系)が合うこと、既定の値なら付けないこと、URL 管理画面で 1 つの設定だけを変えてもほかの設定が変わらないこと(`ShareLinksTests`・`VoiceSettingsTests`・`HeroineVoicesTests`・`BgmSettingsTests`・`TableSettingsTests`・`CpuSettingsTests`・`ModeSelectTests`)
  - 素材の入れ忘れ: 設定に書いた画像・音声・BGM のファイルが `wwwroot` にすべてあること(`HeroineAssetsTests` など)。声ごとに、役の読み上げが役を見せている時間のうちに言い終わること(WAV の長さを読む)
  - 対局の進み方: `GameSession` の待ち(結果の演出・局が変わるときの演出)、オート、ヒロインモードの好感度と告白、URL の好感度・告白済みを入れてから告白の場面まで(`GameSessionTests`・`AutoTsumogiriTests`・`HeroineModeTests`・`UrlAffectionTests`)
- **ブラウザでしか確かめられないもの**: 演出の見た目・音が鳴るか(特に iPhone・iPad の Safari の自動再生の制限)・全画面は、テストでは確かめられない。変えたときは実機で確かめる

**自動テストと公開**

- `main` に push すると、GitHub Actions(`.github/workflows/deploy-pages.yml`「GitHub Pages に公開」)がテストをすべて流し、通ればブラウザ版を `dotnet publish` して GitHub Pages に公開する(リポジトリの Settings → Pages → Source は「GitHub Actions」)
- テストが止まったときに何時間も待たないよう、テストの手順は 10 分で打ち切り(`timeout-minutes: 10`)、1 つのテストが 3 分止まったら失敗にする(`--blame-hang-timeout 3m`)。ふだんは 2 分ほどで終わる
- 公開するときに `index.html` の `<base href>` をリポジトリ名に合わせ、`404.html` を `index.html` と同じにし(`/admin` などを直接開けるように)、`.nojekyll` を置く(`_framework` を無視させない)
- URL 管理画面での `links.json` の書き換えも `main` へのコミットなので、同じように公開し直す。手元から push するときは、先に `git pull --rebase` でその変更を取り込む
- 対戦サーバーは Render が `render.yaml` の `buildFilter` に合うファイルが変わったときだけ作り直す(ブラウザ版だけの変更では作り直さない)

**ソリューション構成**

```text
Mahjong.sln
├─ src/
│   ├─ Mahjong.Core/        # 牌・手牌・牌山・ルール・役・点数・IPlayerAgent(依存なし)
│   ├─ Mahjong.Engine/      # 局の進行、ステートマシン、イベント発行
│   ├─ Mahjong.AI/          # IPlayerAgent の実装(Random, Efficiency, Defensive)
│   ├─ Mahjong.Console/     # コンソールUI
│   ├─ Mahjong.Web/         # Blazor WebAssembly(ブラウザ版)
│   │   ├─ Game/            # 画面の裏の C#(対局の進行 GameSession・対戦 BattleClient・URL の設定 ShareLinks・
│   │   │                   #   声 VoiceSettings/HeroineVoices・BGM BgmSettings・雀卓 TableSettings・音の窓口 SoundBus と部品の帳簿 SoundPool・好感度 AffectionStore など)
│   │   ├─ Components/      # 部品(演出 EffectView・結果 ResultReveal・局が変わる演出 RoundIntro・音 SoundPlayer・クレジット CreditsButton・告白 ConfessionView など)
│   │   ├─ Pages/           # 画面(遊ぶ画面 Home・管理者画面 Admin・URL 管理画面 AdminLinks)
│   │   ├─ Layout/          # MainLayout(タップで音を鳴らせるようにし、SoundPlayer を置く)
│   │   └─ wwwroot/         # 公開するファイル(links.json・css・images/{tiles,effects,yaku,heroine,tables}・
│   │                       #   sounds/{掛け声,yaku,heroine,confession,voices/{zundamon,metan},bgm}・silence.wav)
│   ├─ Mahjong.Online/      # 対戦モードの部屋・席の回転・制限時間付きのエージェント(ASP.NET に依存しない)
│   └─ Mahjong.Server/      # 対戦サーバー(ASP.NET Core + SignalR。Dockerfile も)
├─ tools/
│   ├─ VoiceGen/            # 掛け声(役も)・ヒロインのセリフの WAV を作る開発用ツール(ソリューション外)。
│   │                       #   -- --voicevox で VOICEVOX の声(ずんだもん・四国めたん)の前後の無音を削って wwwroot に写す。
│   │                       #   -- --voicevox-make で、起動している VOICEVOX に足りない役の声(ドラ・満貫など)を作らせる
│   ├─ EffectGen/           # 演出画像(バトルスタート・すべての役)・ヒロイン用の牌の裏面・雀卓の画像を作る開発用ツール(ソリューション外)
│   └─ ImagePrep/           # ヒロインの絵・特別な画像を HerionImage から切り抜き・縮小する開発用ツール(ソリューション外)
├─ mahjong_tiles/           # 素材: 牌の画像(png/・svg/。ヒロイン用の裏面 back_heroine.* も)
├─ mahjong_effects/         # 素材: 演出画像(リーチ・ロンなど。バトルスタートも)。voice/ にずんだもんの掛け声(VOICEVOX)
├─ mahjong_yaku_effects/    # 素材: すべての役・ドラ・満貫などの演出画像(tools/EffectGen で作る)。voice/ にずんだもんの役の声(VOICEVOX)
├─ HerionImage/             # 素材: ヒロインモードの元画像(アイコン・シート・背景。4 分割したアイコン、Nichijou の切り分けた画像、プロフィール資料も)。
│                           #   RenaVoice/ に月城玲奈の声(VOICEVOX の四国めたん)
├─ BGM/                     # 素材: BGM の元の曲(Battle・Calculation・ModeChoice・NomalMode_Main・HerionMode_Main・OnLineBattleMode_Main の場面ごと、告白の曲は LoveScene/(女の子)。アプリには wwwroot/sounds/bgm/ に英数字の名前で写す。
│                           #   同じ曲が 2 つ入らないよう、いまはリポジトリに入れていない)
├─ docs/design.md          # この設計書
├─ .github/workflows/      # deploy-pages.yml(テストして GitHub Pages に公開する)
├─ render.yaml             # 対戦サーバーを Render に置く設定
└─ tests/
    ├─ Mahjong.Core.Tests/
    ├─ Mahjong.Engine.Tests/
    ├─ Mahjong.AI.Tests/
    ├─ Mahjong.Web.Tests/      # ブラウザ版の画面の裏の C#(URL の設定・素材の入れ忘れ・声の長さ・対局の進み方・好感度と告白)
    ├─ Mahjong.Online.Tests/   # 部屋の動き(席・部屋主・制限時間・持ち時間・AI サポート・切断・席の回転・JSON)
    └─ Mahjong.Server.Tests/   # 本物の SignalR でサーバーとブラウザ側をつないで最後まで対局する
```

**マイルストーン**

| 順 | 内容 | 完了条件 |
| --- | --- | --- |
| M1 | Core: 牌・手牌・和了判定・向聴数 | 七対子/国士を含む判定テストが通る |
| M2 | Core: 役・符・点数計算 | 全役の成立/不成立テストが通る |
| M3 | Engine: 1局の進行と鳴き・流局 | AIなしで牌譜どおりの局を再現できる |
| M4 | AI Lv1/Lv2 + コンソールUI | 人間1人+CPU3人で半荘を最後まで遊べる |
| M5 | AI Lv3、ブラウザ版(Blazor) | 押し引きが働き、ブラウザで半荘を遊べる(GitHub Pagesで公開) |

**今後の拡張**: Unity/WPF版、三人麻雀、牌譜保存・再生、成績統計。
