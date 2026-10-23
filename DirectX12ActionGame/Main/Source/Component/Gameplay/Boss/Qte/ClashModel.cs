namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// このFrameに押されたせめぎあいのボタン。
/// </summary>
/// <param name="AttackPressed">Xに対応する通常攻撃を押したか</param>
/// <param name="HeavyPressed">Yに対応する強攻撃を押したか</param>
/// <param name="Gamepad">表示する入力機器がGamepadか</param>
internal readonly record struct ClashInput(bool AttackPressed, bool HeavyPressed, bool Gamepad = false);

/// <summary>
/// 入力の結果の種類。連打では押すたびに正解として扱う。
/// </summary>
internal enum ClashJudge {

    /// <summary>
    /// ボタンを押して、せめぎあいのゲージをPlayerの側へ押し返した。
    /// </summary>
    Correct

}

/// <summary>
/// このFrameに出た入力の結果。
/// </summary>
/// <param name="Judge">入力の結果の種類</param>
internal readonly record struct ClashJudgeEvent(ClashJudge Judge);

/// <summary>
/// せめぎあいのゲージ、押し込みの演出量、開始前の猶予と、このFrameの入力結果を共有する。
/// </summary>
internal sealed class ClashModel {

    /// <summary>
    /// このせめぎあいより前に負けた回数を取得する。押し戻しの速さに使う。
    /// </summary>
    internal int FailureCount { get; }
    /// <summary>
    /// 負けた回数を受け取り、せめぎあいの状態を作る。
    /// </summary>
    /// <param name="failureCount">このせめぎあいより前に負けた回数</param>
    internal ClashModel(int failureCount) => FailureCount = failureCount;
    /// <summary>
    /// せめぎあいのゲージ（0でボスの勝ち、1でPlayerの勝ち）を取得する。
    /// </summary>
    internal float Gauge { get; private set; }
    /// <summary>
    /// 押し合いの見た目へ渡す、ゲージのPlayer側の割合（0から1）を取得する。
    /// </summary>
    internal float Progress => Math.Clamp(Gauge, 0.0f, 1.0f);
    /// <summary>
    /// 表示するボタン名をGamepad（X）にするかを取得または設定する。
    /// </summary>
    internal bool Gamepad { get; set; }
    /// <summary>
    /// 開始前の猶予中かを取得する。
    /// </summary>
    internal bool IntroActive { get; private set; }
    /// <summary>
    /// 開始前の猶予の残り時間を取得する。
    /// </summary>
    internal float IntroRemaining { get; private set; }
    /// <summary>
    /// 正解時に1となり時間で減衰する演出の強さを取得する。
    /// </summary>
    internal float PressPulse { get; private set; }
    /// <summary>
    /// 衝撃波の拍を打った回数を取得する。拍ごとに接点の火花と白い輪を出すため、表示側がこの数の増えた分を読む。
    /// </summary>
    internal int ShockBeats { get; private set; }
    /// <summary>
    /// このFrameの入力結果を取得する。
    /// </summary>
    internal List<ClashJudgeEvent> JudgeEvents { get; } = [];
    /// <summary>
    /// 押し合いを始めてから押した回数（連続正解数）を取得する。
    /// </summary>
    internal int Streak { get; private set; }
    /// <summary>
    /// ゲージがPlayerの勝ちに達したかを取得する。
    /// </summary>
    internal bool Succeeded => Gauge >= 1.0f;
    /// <summary>
    /// ゲージがボスの勝ちに達したかを取得する。
    /// </summary>
    internal bool Failed => Gauge <= 0.0f;

    /// <summary>
    /// 押し合いの開始時のゲージを設定する。
    /// </summary>
    /// <param name="startGauge">開始時のゲージ（0より大きく1より小さい）</param>
    internal void Begin(float startGauge) {

        Gauge = startGauge;
        Streak = 0;
        PressPulse = 0;
        ShockBeats = 0;
        JudgeEvents.Clear();

    }
    /// <summary>
    /// 攻撃ボタンの1回の押下で、ゲージをPlayerの側へ押し返し、正解の入力結果を1つ出す。
    /// </summary>
    /// <param name="gain">1回の押下で増えるゲージ</param>
    internal void RecordPress(float gain) {

        Gauge += gain;
        ++Streak;
        PressPulse = 1;
        JudgeEvents.Add(new ClashJudgeEvent(ClashJudge.Correct));

    }
    /// <summary>
    /// 押さなかった間にゲージがボスへ押し戻される量を引く。
    /// </summary>
    /// <param name="amount">このFrameに押し戻される量</param>
    internal void Drain(float amount) => Gauge -= amount;
    /// <summary>
    /// 衝撃波の拍を1回打ったことを数える。
    /// </summary>
    internal void RecordShockBeat() => ++ShockBeats;
    /// <summary>
    /// 入力を見せる開始前の猶予を始める。
    /// </summary>
    /// <param name="seconds">猶予の秒数</param>
    internal void BeginIntro(float seconds) {

        IntroActive = true;
        IntroRemaining = seconds;

    }
    /// <summary>
    /// 開始前の猶予だけを進める。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal void TickIntro(float deltaSeconds) {

        IntroRemaining = Math.Max(0, IntroRemaining - deltaSeconds);
        IntroActive = IntroRemaining > 0;

    }
    /// <summary>
    /// 押し込みの演出量を減衰させ、Frameごとの判定を消す。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    /// <param name="pulseDecayPerSecond">押下演出の減衰速度</param>
    internal void Advance(float deltaSeconds, float pulseDecayPerSecond) {

        PressPulse = Math.Max(0.0f, PressPulse - pulseDecayPerSecond * deltaSeconds);
        JudgeEvents.Clear();

    }

}
