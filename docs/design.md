# 麻雀ゲーム 設計書(C#)

Nov 11, 2026 · @がわとね

## 1. 概要と目的

本書は、C#で実装する日本式リーチ麻雀(四人打ち・東南戦)の設計をまとめたものである。ルールエンジンをUIから切り離した純粋なC#ライブラリとして作り、ブラウザ(Blazor WebAssembly)とコンソールのどちらからでも使え、将来はUnity・WPFにも載せ替えられる構成を目指す。

- **対象**: 四人打ち、東風戦/東南戦、1人+CPU3人でのオフライン対戦(ブラウザ上で動作)。対戦モードでは最大4人のオンライン対戦(足りない席は CPU)
- **スコープ外(初期版)**: 三麻、牌譜再生、成績保存
- **前提**: .NET 8以降、C# 12。ゲームロジックは外部ライブラリに依存しない。ブラウザ版は静的ファイルで、GitHub Pagesなど無料のホスティングに置く。対戦モードだけは対戦サーバー(Render の無料プラン)を使う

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
| 言語/ランタイム | C# 12 / .NET 8 | ブラウザ版・コンソール版で最新の構文を使える |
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
- 公開: `render.yaml`(Blueprint)と `src/Mahjong.Server/Dockerfile` で Render に置く。待ち受ける番号は環境変数 `PORT`。手元では `dotnet run --project src/Mahjong.Server` で http://localhost:5080。接続を許すブラウザの URL(CORS)は `appsettings.json` の `AllowedOrigins`(GitHub Pages と手元の開発サーバー)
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

**Lv2の打牌選択**: 各打牌候補について打牌後の向聴数と有効牌の残り枚数を求め、「向聴数が小さい→受け入れ枚数が多い→孤立した字牌・端牌を先に切る」の順で比較する。向聴数は面子手・七対子・国士の3つを別々に計算して最小値を取る。

**Lv3の危険度**: 現物(相手の河にある牌)を最も安全とし、次に筋、スジ・壁、字牌の枚数で段階づけする。初期版はこのルールベースで十分で、強化する場合は牌譜データからの学習へ置き換える。

**Lv3の実装(`DefensiveAgent`)**: Lv2 を継承し、他家のリーチがあるときだけ次のように打つ。

- 打牌後も聴牌なら押す(Lv2 と同じ)
- 一向聴なら、向聴数を落とさない牌のうち最も安全な牌を切る。ただしその危険度が `DefaultPushLimit`(9。字牌・端の牌まで)を超えるならオリる
- 二向聴以上ならオリる(最も安全な牌を切る)。聴牌していなければ鳴かない
- 危険度(`Danger`、0 が安全): 現物 0 / 字牌は見えていない枚数で 1〜8 / 筋 3〜4 / 端の牌 9 / 片筋 10 / 無筋 11〜14。リーチ者が複数なら合計する
- 現物には、リーチの後に誰かが捨てて見逃された牌も含める(リーチ後の見逃しはフリテンになるため)。河には全員共通の時刻が無いので、親から順に打つものとして河の位置から見積もる(`SafeKinds`)
- Lv2 3 人と 800 半荘打たせた結果: 放銃率 17.2% → 11.0%、和了率 24.9% → 22.6%、平均順位 2.475 → 2.386、平均点 25,341 → 26,734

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
| Blazor WebAssembly | 製品版(ブラウザ) | コアをプロジェクト参照し、`IGameObserver` を実装したコンポーネントで描画。牌はSVG画像で表示し、リーチ・鳴き・和了・流局に演出と掛け声を付ける。通常モード・ヒロインモード・対戦モードがあり、管理者画面でモードごとの URL を発行する |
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
- 画像は `wwwroot/images/effects/{battle_start,riichi,chi,pon,kan,ron,tsumo,ryukyoku}.png`(1024×576・透過。`battle_start` 以外は支給素材)、音声は `wwwroot/sounds/` の同名の `.wav`
- 流れ: `GameSession.OnEvent` が出来事を受けて `Effect`(`EffectInfo`: 連番Id・名前・席・大きい演出か)を設定する → `EffectView` コンポーネントが Id ごとに要素を作り直し、CSS アニメーションと `<audio autoplay>` で再生する。JavaScript は使わない
- 鳴き・リーチは宣言した席の側(自分=下、下家=右、対面=上、上家=左)に約1.2秒。和了・流局は卓の中央に大きく出し、`ResultDelayMs`(1.5秒)待ってから結果ダイアログを出す(`IsResultReady`)
- 卓の右上の「音 ON/OFF」ボタンで掛け声を止められる。ブラウザはページを一度操作した後でないと自動再生を許さないが、対局開始ボタンを押しているので鳴る(iPhone の Safari では鳴らないことがある)
- 掛け声は開発用ツール `tools/VoiceGen`(C#、Windows 専用)で作る。Windows の日本語音声合成で読み上げ、短い効果音と重ねて WAV に書き出す。作り直すときは `dotnet run --project tools/VoiceGen`。ツールはソリューションに含めない(GitHub Actions の Linux ビルドに影響させないため)
- バトルスタートの画像は開発用ツール `tools/EffectGen`(C#、Windows 専用)で描く。ほかの演出と同じ「黒い筆の帯+縁取りした太い文字」の調子で、Windows のフォント(HG創英角ゴシックUB)を PNG に焼き込むため、スマホのフォントに左右されない。作り直すときは `dotnet run --project tools/EffectGen`(これもソリューション外)
- 点数計算の演出: 局の結果ダイアログでは、成立した役を 1 つずつ順に出す(`ResultReveal`)。役ごとに画面中央へ役の演出画像を大きく出して掛け声を流し、「+2翻」を添えて、役の一覧に 1 行ずつ足しながら合計翻数を数え上げる(1 役 1.15 秒、役満は 1.7 秒)。役をすべて出したら、満貫・跳満・倍満・三倍満・数え役満・ダブル役満などの区切りの演出を出し、点数を 0 から数え上げる。ダブロンは 1 人ずつ順に見せ、流し満貫は演出を 1 回出す。演出が終わるまで、ヒロインの反応・点数の表・「次へ」は出さない。「スキップ」で全部をすぐ表示できる
- 役の演出画像と掛け声: 役の名前・ファイル名・読み方・格は `YakuEffects`(`Game/YakuEffects.cs`)にまとめ、`tools/EffectGen`・`tools/VoiceGen` もこのファイルをリンクして読む(二重管理しない)。対象は標準役の全部(役牌は白・發・中の 3 つ)、ドラ・赤ドラ・裏ドラ、点数の区切り(満貫〜トリプル役満)、流し満貫の 54 種類。画像はバトルスタートと同じ「黒い筆の帯+縁取りした太い文字」で、帯の下に読み方を小さく書く。文字の色は格で変える(1〜2 翻とドラ: 金とオレンジ、3 翻以上: ピンクと紫、役満: 虹色、区切り: 白から金と赤)。1024×576 の透過 PNG を素材フォルダ `mahjong_yaku_effects/` と `wwwroot/images/yaku/` に同じものを書き出す(縮小すると PNG の圧縮が効きにくく、かえって大きくなるため)。掛け声は読み方を Haruka で読み上げ、格に合わせた効果音(1〜2 翻: 明るい 2 音、3 翻以上: きらめき、役満: 銅鑼、区切り: 和了の音)と重ねて `wwwroot/sounds/yaku/{ID}.wav` に書き出す。一覧に無い役の名前が来たときは、文字だけの演出にする

**ブラウザ版のモードと管理者画面**

- モードは URL の `?mode=` で決める(`GameMode`・`GameModes`)。指定なし・`normal` は通常モード、`heroine` はヒロインモード、`battle` は対戦モード。開始画面ではモードを切り替えられず、管理者が発行した URL でモードが決まる
- 管理者画面は `/admin`(画面上のどこにもリンクを置かない隠し URL。パスワードなし)。モードごとの URL を表示し、コピー・別タブで開くことができる。GitHub Pages では `404.html` を `index.html` と同じにしているため、`/admin` を直接開いても動く
- CPU の強さ: 管理者画面でモードごとに CPU1〜CPU3 の強さを Lv1〜Lv3 から選ぶと、URL の `cpu=` に 3 桁で入る(例: `cpu=321` は CPU1 が Lv3、CPU2 が Lv2、CPU3 が Lv1。`CpuSettings`)。指定なし・不正な値は全員 Lv2 で、全員 Lv2 のときは URL に付けない。遊ぶ人は開始画面で強さを変えられず、表示だけされる(対局中も他家の名前の横に「Lv3」のように出す)
- 雀卓: 管理者画面でモードごとに卓の画像を選ぶと、URL の `table=` に入る(`TableSettings`。緑の羅紗 `green`・紺の羅紗 `blue`・ワインレッド `wine`・さくら色 `pink`・漆黒 `black`・夕暮れのデッキ `sunset`)。指定なし・知らない値は緑の羅紗で、そのときは URL に付けない。画像は `wwwroot/images/tables/`(1280×720 の JPEG)で、羅紗は `tools/EffectGen` がグラデーションと細かいノイズで描き、夕暮れのデッキはヒロインモードの背景(`deck.jpg`)をぼかして暗くしたもの。`Home` が卓(`.stage`)の `background-image` に指定する
- 好感度の調整: 管理者画面で、その端末の各ヒロインのハートを −/+ で 0〜5 に変えられる。告白済みかどうかも表示し、「告白を戻す」で未告白に戻せる(告白の場面を確かめるときは、ハートを5個・未告白にして和了する)
- 通常モード: これまでと同じ
- ヒロインモード:
  - 牌は `wwwroot/images/heroine/tiles/`(ファイル名は通常の牌と同じ)。`Home` が `CascadingValue`(名前 `TileFolder`)で牌のフォルダを渡し、`TileImage` が受け取る。表の画像は通常の牌をピンク系に色替えした仮のもの。裏面(`back.svg`)はピンク地の真ん中にハートを置いた専用の絵で、`tools/EffectGen` が通常の裏面と同じ形・模様で描く(素材として `mahjong_tiles/svg/back_heroine.svg`・`mahjong_tiles/png/back_heroine.png` にも書き出す。通常の `back.*` は上書きしない)
  - 開始画面で攻略する女の子を選ぶ(選ぶまで対局開始できない)。女の子の名前・紹介文・口ぐせ・好きな役・絵・好感度ごとの一言・告白セリフは `HeroineCatalog`(`Game/Heroine.cs`)にまとめる。女の子は4人(月城 玲奈・白河 美月・天野 ひより・望月 美羽)。性格は `HerionImage/ヒロイン プロフィール.txt` に合わせ、ゲーム用に足した設定(口ぐせ・好きな役・打ち方・一言・告白セリフ)もその資料に書く。顔は丸いアイコンで表示し、選んだ子の口ぐせ(選んだ直後は選んだときのセリフ)と好きな役をカードの下に出す
  - キャラクター紹介画面: 選択画面でカードをタップすると、紹介画面(`HeroineProfileView`)が開く。タイプ・名前と読み・ハート・年齢・身長・誕生日・カラー・趣味・口ぐせ・好きな役・打ち方・照れたときの仕草・性格を載せ、開くと自己紹介の音声が流れる(吹き出しをタップするともう一度聞ける)。「この子と打つ!」で攻略する子に決まり、選んだときのセリフの音声が流れる。開始画面に「音 ON/OFF」ボタンを置く。音声は `sounds/heroine/{ID}_intro.wav`・`{ID}_select.wav` で、告白の音声と同じく `tools/VoiceGen` で作る
  - 自分が和了した局(ダブロンで他家と同時の場合も含む)ごとに、好感度(ハート)が1つ増える。最大5個。結果ダイアログに「好感度アップ!」とハート、女の子の一言を出す。対局中は卓の左に女の子とハートを表示する
  - 絵は `HerionImage/`(元画像。素材としてリポジトリで管理する)から開発用ツール `tools/ImagePrep`(C#、Windows 専用、ソリューション外)で切り抜き・縮小し、`wwwroot/images/heroine/` に JPEG で置く(元は 1 枚 2〜4MB、加工後は全部で約 1.6MB)。`girls/` は顔(アイコン画像を4分割したもので、分割した原寸の PNG は `HerionImage/icon/icon_{ID}.png` にも保存する)、`backgrounds/` は開始画面の背景、`pictures/` はご褒美の絵(夕暮れの絵 2 枚)、`specials/` は告白で手に入る特別な画像
  - 開始画面の背景は開くたびに `HeroinePictures.Backgrounds` からランダムに選ぶ。好感度が上がったときは、結果ダイアログに `HeroinePictures.Rewards` からランダムに選んだご褒美の絵を出す
  - 告白: 自分が和了した局でハートが5個になっていて、まだ告白されていなければ(`AffectionStore.ShouldConfess`)、結果ダイアログに「……の様子が、なんだかおかしい?」と出し、「次へ」で告白の場面(`ConfessionView`)を全画面で出す。呼び出された場面の地の文 → 告白セリフ(4 行。タップで 1 行ずつ進み、行ごとに音声を流す)→「特別な画像を手に入れた!」と画像を並べる。「対局に戻る」で告白済みを保存して次の局へ進む
  - 特別な画像: `HerionImage/Nichijou` の 3 枚のシート(四重奏・キャラクターシート・玲奈の表情シート)を `tools/ImagePrep` でヒロインごとに切り分け、`wwwroot/images/heroine/specials/{ID}_{番号}.jpg`(幅 700 以下)に置く。切り分けた原寸の PNG は `HerionImage/Nichijou/split_{ID}_{番号}.png` にも保存する。玲奈 7 枚、ほかの 3 人は 2 枚ずつ。1 枚目(四重奏から切り出した絵)を告白の場面に使う。四重奏の右上の子(シートでは「氷見 美桜」)は性格が同じ美月として扱う
  - アルバム: 開始画面の「📖 アルバム」で開く(`AlbumView`)。ヒロインごとのタブで切り替え、告白済みの子は特別な画像を一覧でき、告白をもう一度見られる。告白前の子は鍵付きで、見られる枚数と条件を出す。最初は選んでいる子(見られなければ見られる子)のタブを開く。画像をタップすると全画面で大きく表示し、左右にスワイプ(マウスはドラッグ、‹ › ボタンも可)で前後の画像へ進む。スワイプは Blazor のポインターイベントで指の移動量を追い、画像を並べた帯をずらして表示する(50px 以上動かしたら次へ。JavaScript は使わない)。告白済みの子はカードに 💌 が付く
  - 告白の音声: `tools/VoiceGen` が `Heroine.cs` をそのまま読み込み(ファイルをリンクしてコンパイルする。セリフを二重管理しない)、Windows の新しい音声合成(OneCore。`Windows.Media.SpeechSynthesis`)で `wwwroot/sounds/confession/{ID}_{行番号}.wav` に書き出す。System.Speech では声を 1 種類しか選べないため、OneCore の声(玲奈・ひよりは Haruka、美月・美羽は Ayumi)と高さ・速さの組み合わせでヒロインごとに声を変える(玲奈: 少し高く甘く、美月: 低めで落ち着いて、ひより: 高く早口、美羽: 高めでとてもゆっくり)。読み間違えやすい言葉(美羽→みう など)は読み方を置き換えてから読ませる。このため VoiceGen の対象は `net9.0-windows10.0.19041.0`
  - 好感度・告白済み・最後に選んだ子は、ブラウザの `localStorage` に保存する(`AffectionStore`。キーは `mahjong.affection.{ID}`・`mahjong.confessed.{ID}`・`mahjong.heroine.selected`)。サーバーが無いため端末(ブラウザ)ごとの保存で、別の端末には引き継がれない。管理者画面から、その端末の好感度と告白を変更・リセットできる
- 対戦モード(`?mode=battle`):
  - ほかの人と最大 4 人で対局する。足りない席は CPU が入る。牌は通常の牌だけ(ヒロインの要素は無い)。雀卓は管理者画面で選べるが、CPU の強さは URL に付けず、部屋を作った人が待機画面で選ぶ
  - 対局画面は通常モードと同じ `Home` を使う。`Home` は `IGameSession` を通して対局を見る。通常・ヒロインモードは `GameSession`(ブラウザの中のエンジン)、対戦モードは `BattleClient`(サーバーから届いた画面)
  - 最初の画面(`BattleLobby`): 名前を入れて「部屋を作る」か、4 けたの部屋番号で「部屋に入る」。招待 URL(`?mode=battle&room=1234`)で開くと番号が入っている。名前と端末の ID(つなぎ直したときに同じ席に戻るため)・入っている部屋は `localStorage`(`mahjong.battle.name`・`mahjong.battle.playerId`・`mahjong.battle.room`)に保存し、読み込み直したら同じ部屋に戻る
  - 待機画面: 部屋番号・招待 URL のコピー・4 つの席(入った順に東南西北。部屋主・切断中の印、空席は「CPU が入ります」)・設定。設定は部屋主だけが変えられ、ほかの人には表示だけされる。長さ(東風戦・東南戦)、持ち時間(10・15・20・30 秒・なし。既定は 15 秒)、CPU の強さ(Lv1〜Lv3)。部屋主の「対局開始」で始まり、全画面・横向きにする(ほかの人は「全画面」ボタンで)
  - 持ち時間: 打牌・鳴き・ロン・ツモ・槓など、自分が選ぶ場面すべてに付く。鳴きのポップアップと右下のボタンの上に残り時間のバーと秒数を出し、5 秒を切ると赤くする。過ぎるとサーバーが代わりに打つ(打牌はツモ切り、鳴き・ロンはパス)。通信の遅れの分、サーバーは 0.5 秒の猶予を足して待つ。リーチ中のツモ切りは自動
  - 局の結果: 全員が「次へ」を押したら次の局へ進む。押した人には「ほかの人が「次へ」を押すのを待っています…」と出す。90 秒たったら押していない人がいても進む
  - 切断・退出: 対局中に接続が切れた人・「退出」した人の席は CPU(Lv2)が代わりに打つ。切れた人はつなぎ直すと同じ席に戻れる(ブラウザは自動でつなぎ直す)。部屋主がいなくなったら、席が一番前の人が部屋主になる。対局中は新しい人は入れない
  - 終局: 順位を出し、「待機画面へ」で同じ部屋の待機画面に戻る(続けて対局できる)。誰もいなくなった部屋は 10 分、使われていない部屋は 3 時間で片付ける

## 9. テスト・ディレクトリ構成・マイルストーン

**テスト戦略**

- **単体テスト(xUnit)**: 役判定・符計算・向聴数は、既知の手牌と正解点数の組を表にして `[Theory]` で網羅する。役1つにつき成立/不成立の例を最低2件
- **プロパティテスト(FsCheck)**: ランダム手牌で「和了形なら向聴数が -1」「牌の総数は常に136」などの不変条件を検証
- **シミュレーションテスト**: シード固定でAI4人を数千半荘まわし、点数の合計が常に10万点・例外なしで終了することを確認

**ソリューション構成**

```text
Mahjong.sln
├─ src/
│   ├─ Mahjong.Core/        # 牌・手牌・牌山・ルール・役・点数・IPlayerAgent(依存なし)
│   ├─ Mahjong.Engine/      # 局の進行、ステートマシン、イベント発行
│   ├─ Mahjong.AI/          # IPlayerAgent の実装(Random, Efficiency, Defensive)
│   ├─ Mahjong.Console/     # コンソールUI
│   ├─ Mahjong.Web/         # Blazor WebAssembly(ブラウザ版)
│   ├─ Mahjong.Online/      # 対戦モードの部屋・席の回転・制限時間付きのエージェント(ASP.NET に依存しない)
│   └─ Mahjong.Server/      # 対戦サーバー(ASP.NET Core + SignalR。Dockerfile も)
├─ tools/
│   ├─ VoiceGen/            # 掛け声(役も)・ヒロインのセリフの WAV を作る開発用ツール(ソリューション外)
│   ├─ EffectGen/           # 演出画像(バトルスタート・すべての役)・ヒロイン用の牌の裏面・雀卓の画像を作る開発用ツール(ソリューション外)
│   └─ ImagePrep/           # ヒロインの絵・特別な画像を HerionImage から切り抜き・縮小する開発用ツール(ソリューション外)
├─ mahjong_tiles/           # 素材: 牌の画像(png/・svg/。ヒロイン用の裏面 back_heroine.* も)
├─ mahjong_effects/         # 素材: 演出画像(リーチ・ロンなど。バトルスタートも)
├─ mahjong_yaku_effects/    # 素材: すべての役・ドラ・満貫などの演出画像(tools/EffectGen で作る)
├─ HerionImage/             # 素材: ヒロインモードの元画像(アイコン・シート・背景。4 分割したアイコン、Nichijou の切り分けた画像、プロフィール資料も)
├─ render.yaml             # 対戦サーバーを Render に置く設定
└─ tests/
    ├─ Mahjong.Core.Tests/
    ├─ Mahjong.Engine.Tests/
    ├─ Mahjong.AI.Tests/
    ├─ Mahjong.Web.Tests/
    ├─ Mahjong.Online.Tests/   # 部屋の動き(席・部屋主・持ち時間・切断・席の回転・JSON)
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
