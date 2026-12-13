using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 時間を区切って重ねる減速の状態。
/// </summary>
internal sealed class WorldTimeLayer {

    /// <summary>
    /// 減速中の倍率を保持する。
    /// </summary>
    private readonly float _scale;
    // trueなら通常の倍率へ一定の割合で戻し、falseなら戻り始めと戻り際をなめらかにする
    private readonly bool _linear;

    /// <summary>
    /// 倍率を保つ秒数を保持する。
    /// </summary>
    public float HoldSeconds { get; }
    /// <summary>
    /// 保った後に1へ戻る秒数を保持する。
    /// </summary>
    public float EaseSeconds { get; }
    /// <summary>
    /// 減速しないGroup名を保持する。
    /// </summary>
    public HashSet<string> ExemptGroups { get; }
    /// <summary>
    /// 始まってからの経過秒数を取得または設定する。
    /// </summary>
    public float Elapsed { get; set; }
    /// <summary>
    /// 今の倍率を取得する。保持中は減速中の倍率、戻る間はSmoothstepで1へ近づく。
    /// </summary>
    public float CurrentScale {

        get {

            if (Elapsed <= HoldSeconds || EaseSeconds <= 0.0f) {

                return _scale;

            }

            float k = Math.Clamp((Elapsed - HoldSeconds) / EaseSeconds, 0.0f, 1.0f);
            return _scale + (1.0f - _scale) * (_linear ? k : GameMath.SmoothStep(k));

        }

    }

    /// <summary>
    /// 減速Layerの設定を固定する。値の検証は呼び出し側のSlowで済ませる。
    /// </summary>
    /// <param name="scale">減速中の倍率</param>
    /// <param name="holdSeconds">倍率を保つ実時間の秒数</param>
    /// <param name="easeSeconds">通常の倍率へ戻す実時間の秒数</param>
    /// <param name="exemptGroups">減速から除外する時間Groupの集合</param>
    /// <param name="linear">trueなら通常の倍率へ一定の割合で戻す</param>
    public WorldTimeLayer(float scale, float holdSeconds, float easeSeconds, HashSet<string> exemptGroups, bool linear) {

        _scale = scale;
        _linear = linear;
        HoldSeconds = holdSeconds;
        EaseSeconds = easeSeconds;
        ExemptGroups = exemptGroups;

    }

}
