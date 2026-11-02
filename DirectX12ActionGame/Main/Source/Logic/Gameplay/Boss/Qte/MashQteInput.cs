namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 連打の入力。攻撃ボタンを押すたびにゲージがPlayerの側へ増え、押さない間はボスの側へ毎秒減る。
/// 押し戻しの速さは、負けた回数が多いほど弱まり、下限より下へは下がらない。制限時間はなく、ゲージが片方へ振り切れた時に決まる。
/// </summary>
internal sealed class MashQteInput : QteInput {

    /// <summary>
    /// 開始時のゲージを保持する。
    /// </summary>
    private readonly float _startGauge;
    /// <summary>
    /// 負けた回数が0の時の、押さない間に毎秒減るゲージの量を保持する。
    /// </summary>
    private readonly float _drainPerSecond;
    /// <summary>
    /// 負けるたびに押し戻しの速さへ掛ける倍率を保持する。
    /// </summary>
    private readonly float _drainScalePerFailure;
    /// <summary>
    /// 押し戻しの速さの下限（毎秒）を保持する。
    /// </summary>
    private readonly float _drainMinimumPerSecond;
    /// <summary>
    /// 1回の押下で増えるゲージの量を保持する。
    /// </summary>
    private readonly float _pressGain;

    /// <summary>
    /// 連打の設定から、開始時のゲージと増減の量を受け取る。
    /// </summary>
    /// <param name="qte">せめぎあいの設定</param>
    internal MashQteInput(IQteInputSettings qte) {

        _startGauge = qte.StartGauge;
        _drainPerSecond = qte.DrainPerSecond;
        _drainScalePerFailure = qte.DrainScalePerFailure;
        _drainMinimumPerSecond = qte.DrainMinimumPerSecond;
        _pressGain = qte.PressGain;

    }
    /// <summary>
    /// 押し合いの開始時のゲージを設定する。
    /// </summary>
    /// <param name="model">せめぎあいの状態</param>
    internal override void Prepare(ClashModel model) => model.Begin(_startGauge);
    /// <summary>
    /// 時間に応じてゲージをボスへ押し戻し、攻撃ボタンが押されていればPlayerの側へ押し返す。
    /// </summary>
    /// <param name="model">せめぎあいの状態</param>
    /// <param name="input">このFrameに押されたボタン</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Update(ClashModel model, ClashInput input, float deltaSeconds) {

        // 負けた回数が多いほど押し戻しを弱める。下限より下へは下げない。
        float drainPerSecond = Math.Max(_drainPerSecond * MathF.Pow(_drainScalePerFailure, model.FailureCount), _drainMinimumPerSecond);
        // 押さない間の押し戻し。ゲージは時間が進む分だけ減る。
        model.Drain(drainPerSecond * deltaSeconds);
        // 攻撃ボタンの押下は、押した回数だけPlayerの側へ押し返す。
        if (input.AttackPressed) {

            model.RecordPress(_pressGain);

        }

    }

}
